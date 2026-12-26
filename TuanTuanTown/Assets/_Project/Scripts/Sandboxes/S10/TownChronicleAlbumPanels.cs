using System;
using System.Collections.Generic;
using System.IO;
using TuanTuanTown.Core;
using TuanTuanTown.UIAudioPolish;
using UnityEngine;
using UnityEngine.UI;
using J = TuanTuanTown.UIAudioPolish.JournalUi;

namespace TuanTuanTown.Sandbox.S10
{
    /// <summary>
    /// Three cohesive Cream-Journal scrapbook modals for Pillars 1, 2 & 4:
    /// 1. TownDiaryPanel (小镇日记): dated chronological chronicle of social, rescue, festival & synergy moments.
    /// 2. TownQuestPanel (镇民委托): 12 lighthearted comedic quests with live progress & reward claim buttons.
    /// 3. TownAlbumPanel (小镇相册): browsable First-Person postcard album with thumbnails, tags & folder button.
    /// </summary>
    public sealed class TownChronicleAlbumPanels : MonoBehaviour
    {
        private TownProgressionTracker _tracker;
        private CozyUiIconSetSO _icons;
        private Action<string> _toast;

        // Diary
        private RectTransform _diaryScrim, _diaryRoot;
        private CozyScrollRect _diaryScroll;
        private Scrollbar _diaryBar;
        private Text _diaryCount;
        private readonly List<GameObject> _diaryRows = new List<GameObject>();

        // Quests
        private RectTransform _questScrim, _questRoot;
        private CozyScrollRect _questScroll;
        private Scrollbar _questBar;
        private Text _questCount;
        private readonly List<GameObject> _questRows = new List<GameObject>();

        // Album (default multi-photo grid + click-to-inspect single photo detail)
        private RectTransform _albumScrim, _albumRoot, _albumGridView, _albumDetailView;
        private CozyScrollRect _albumGridScroll;
        private Scrollbar _albumGridBar;
        private Text _albumCountText, _albumCaption, _albumPageText, _albumEmpty;
        private Image _albumPhoto;
        private Button _albumPrev, _albumNext;
        private int _albumIndex;
        private bool _albumDetailMode;
        private readonly List<TownPostcardEntry> _albumDisplayItems = new List<TownPostcardEntry>();
        private readonly List<GameObject> _albumGridCards = new List<GameObject>();
        private readonly Dictionary<string, (Texture2D tex, Sprite sprite)> _albumTextureCache =
            new Dictionary<string, (Texture2D, Sprite)>(StringComparer.OrdinalIgnoreCase);
        private bool _built;

        public RectTransform DiaryRoot => _diaryRoot;
        public RectTransform QuestRoot => _questRoot;
        public RectTransform AlbumRoot => _albumRoot;
        public bool IsDiaryOpen => _diaryScrim != null && _diaryScrim.gameObject.activeSelf;
        public bool IsQuestOpen => _questScrim != null && _questScrim.gameObject.activeSelf;
        public bool IsAlbumOpen => _albumScrim != null && _albumScrim.gameObject.activeSelf;
        public bool IsAlbumDetailOpen => IsAlbumOpen && _albumDetailMode;
        public int DisplayedAlbumPhotoCount => _albumDisplayItems.Count;
        public bool AnyOpen => IsDiaryOpen || IsQuestOpen || IsAlbumOpen;

        public void Build(RectTransform canvasRoot, TownProgressionTracker tracker, CozyUiIconSetSO icons,
            Action<RectTransform> registerBlocker, Action<string> onToast)
        {
            if (_built || canvasRoot == null || tracker == null) return;
            _built = true;
            _tracker = tracker;
            _icons = icons;
            _toast = onToast;

            BuildDiary(canvasRoot, registerBlocker);
            BuildQuests(canvasRoot, registerBlocker);
            BuildAlbum(canvasRoot, registerBlocker);

            _tracker.DepthService.Changed += OnDepthChanged;
            EventBus.Subscribe<TownDiaryOpenRequestEvent>(e => SetDiaryOpen(e.Open));
            EventBus.Subscribe<TownQuestOpenRequestEvent>(e => SetQuestOpen(e.Open));
            EventBus.Subscribe<TownAlbumOpenRequestEvent>(e => SetAlbumOpen(e.Open));
        }

        private void OnDestroy()
        {
            if (_tracker != null) _tracker.DepthService.Changed -= OnDepthChanged;
            ReleaseAllAlbumTextures();
        }

        private void OnDepthChanged()
        {
            if (IsDiaryOpen) RefreshDiary();
            if (IsQuestOpen) RefreshQuests();
            if (IsAlbumOpen) RefreshAlbum();
        }

        public void CloseAll()
        {
            SetDiaryOpen(false);
            SetQuestOpen(false);
            SetAlbumOpen(false);
        }

        // -------------------------------------------------------------------
        // 1. Town Chronicle Diary (小镇日记)
        // -------------------------------------------------------------------

        private void BuildDiary(RectTransform canvasRoot, Action<RectTransform> registerBlocker)
        {
            _diaryScrim = CozyHudWidgets.ModalScrim(canvasRoot, "S10_DiaryScrim", () => SetDiaryOpen(false));
            _diaryRoot = J.Box(_diaryScrim, "S10_TownDiaryPanel", "paper", 0, 0, 740, 510, true, CozyHudWidgets.Center).rectTransform;
            registerBlocker?.Invoke(_diaryScrim);
            J.Heading(_diaryRoot, _icons, "art_book", "小镇日记手账", () => SetDiaryOpen(false), hasSubtitle: false);
            _diaryCount = J.Text(_diaryRoot, _icons, "", 480, 17, 196, 34, 14, J.Mint, TextAnchor.MiddleRight);
            _diaryScroll = J.List(_diaryRoot, "DiaryScroll", 24, 78, 686, 408, 76, out _diaryBar);
            _diaryScrim.gameObject.SetActive(false);
        }

        public void SetDiaryOpen(bool open)
        {
            if (!_built) return;
            if (open) CloseAll();
            _diaryScrim.gameObject.SetActive(open);
            _diaryRoot.gameObject.SetActive(open);
            if (open)
            {
                _diaryScrim.SetAsLastSibling();
                FitToViewport(_diaryRoot, _diaryScrim);
                RefreshDiary();
            }
        }

        public void RefreshDiary()
        {
            if (!_built || !IsDiaryOpen) return;
            ClearChildren(_diaryRows);
            var list = _tracker.DepthService.Diary;
            _diaryCount.text = $"共 {list.Count} 则日记";

            for (int i = 0; i < list.Count; i++)
            {
                var entry = list[i];
                var card = J.Box(_diaryScroll.content, "DiaryRow_" + i, "card", 0, i * 76, 680, 68, false);
                var r = card.rectTransform;
                var pill = J.Tile(r, "Tag", 12, 9, 64, 22, entry.category == "救援" || entry.category == "委托" ? J.Honey : J.Leaf);
                J.Text(pill.transform, _icons, entry.category, 0, 0, 64, 22, 12, J.Ink);
                J.Text(r, _icons, entry.title, 86, 8, 430, 24, 15, J.Ink, TextAnchor.MiddleLeft);
                J.Text(r, _icons, $"第{entry.dayIndex}天 · {entry.seasonName}", 520, 8, 146, 24, 12, J.Muted, TextAnchor.MiddleRight, false);
                var body = J.Text(r, _icons, entry.content, 14, 36, 652, 26, 13, J.Muted, TextAnchor.MiddleLeft, false);
                body.supportRichText = false;
                body.resizeTextForBestFit = true;
                body.resizeTextMinSize = 10;
                body.resizeTextMaxSize = 13;
                _diaryRows.Add(card.gameObject);
            }

            float h = Mathf.Max(408f, list.Count * 76f);
            _diaryScroll.content.sizeDelta = new Vector2(686f, h);
            _diaryBar.gameObject.SetActive(h > 408f);
        }

        // -------------------------------------------------------------------
        // 2. Town Quests Board (镇民委托)
        // -------------------------------------------------------------------

        private void BuildQuests(RectTransform canvasRoot, Action<RectTransform> registerBlocker)
        {
            _questScrim = CozyHudWidgets.ModalScrim(canvasRoot, "S10_QuestScrim", () => SetQuestOpen(false));
            _questRoot = J.Box(_questScrim, "S10_TownQuestPanel", "paper", 0, 0, 760, 520, true, CozyHudWidgets.Center).rectTransform;
            registerBlocker?.Invoke(_questScrim);
            J.Heading(_questRoot, _icons, "art_orders", "镇民趣事委托板", () => SetQuestOpen(false), hasSubtitle: false);
            _questCount = J.Text(_questRoot, _icons, "", 480, 17, 216, 34, 14, J.Mint, TextAnchor.MiddleRight);
            _questScroll = J.List(_questRoot, "QuestScroll", 24, 78, 706, 418, 86, out _questBar);
            _questScrim.gameObject.SetActive(false);
        }

        public void SetQuestOpen(bool open)
        {
            if (!_built) return;
            if (open) CloseAll();
            _questScrim.gameObject.SetActive(open);
            _questRoot.gameObject.SetActive(open);
            if (open)
            {
                _questScrim.SetAsLastSibling();
                FitToViewport(_questRoot, _questScrim);
                RefreshQuests();
            }
        }

        public void RefreshQuests()
        {
            if (!_built || !IsQuestOpen) return;
            ClearChildren(_questRows);
            int done = 0;
            var ordered = new List<TownQuestDef>(TownQuestDiaryService.Quests);
            ordered.Sort((a, b) =>
            {
                var ra = _tracker.DepthService.GetQuestRecord(a.Id);
                var rb = _tracker.DepthService.GetQuestRecord(b.Id);
                int pa = (ra.completed && !ra.claimed) ? 0 : (!ra.completed ? 1 : 2);
                int pb = (rb.completed && !rb.claimed) ? 0 : (!rb.completed ? 1 : 2);
                return pa.CompareTo(pb);
            });
            for (int i = 0; i < ordered.Count; i++)
            {
                var q = ordered[i];
                var rec = _tracker.DepthService.GetQuestRecord(q.Id);
                if (rec.completed) done++;

                var card = J.Box(_questScroll.content, "QuestRow_" + i, "card", 0, i * 86, 700, 78, true);
                var r = card.rectTransform;
                var badge = J.Tile(r, "Star", 12, 12, 46, 22, rec.claimed ? J.Sand : (rec.completed ? J.Honey : J.Leaf));
                J.Text(badge.transform, _icons, q.StarHint, 0, 0, 46, 22, 12, J.Ink);
                J.Text(r, _icons, q.Title, 68, 9, 320, 26, 16, J.Ink, TextAnchor.MiddleLeft);
                var qDesc = J.Text(r, _icons, q.Description, 14, 40, 448, 28, 12, J.Muted, TextAnchor.MiddleLeft, false);
                qDesc.resizeTextForBestFit = true;
                qDesc.resizeTextMinSize = 10;
                qDesc.resizeTextMaxSize = 12;

                float ratio = Mathf.Clamp01(rec.progress / (float)q.TargetCount);
                var track = J.Tile(r, "ProgBg", 472, 48, 102, 8, J.Sand);
                J.Tile(track.transform, "ProgFill", 0, 0, 102f * ratio, 8, rec.completed ? J.Mint : J.Honey);
                J.Text(r, _icons, $"{rec.progress}/{q.TargetCount}", 472, 18, 102, 22, 13, J.Ink, TextAnchor.MiddleCenter);

                string qId = q.Id;
                string btnLabel = rec.claimed ? "已领取" : (rec.completed ? "领取奖励" : $"+{q.GoldReward}金");
                var btn = J.ActionButton(r, _icons, btnLabel, () =>
                {
                    if (_tracker.DepthService.ClaimQuestReward(qId, out string msg))
                    {
                        _toast?.Invoke(msg);
                        RefreshQuests();
                    }
                }, 584, 18, 104, 40, rec.completed && !rec.claimed, 13);
                btn.interactable = rec.completed && !rec.claimed;
                _questRows.Add(card.gameObject);
            }
            _questCount.text = $"达成 {done} / {ordered.Count}";
            float h = Mathf.Max(418f, ordered.Count * 86f);
            _questScroll.content.sizeDelta = new Vector2(706f, h);
            _questBar.gameObject.SetActive(h > 418f);
        }

        // -------------------------------------------------------------------
        // 3. Town Photo Album (小镇相册: default multi-photo grid + single detail view)
        // -------------------------------------------------------------------

        private void BuildAlbum(RectTransform canvasRoot, Action<RectTransform> registerBlocker)
        {
            _albumScrim = CozyHudWidgets.ModalScrim(canvasRoot, "S10_AlbumScrim", () => SetAlbumOpen(false));
            _albumRoot = J.Box(_albumScrim, "S10_TownAlbumPanel", "paper", 0, 0, 780, 544, true, CozyHudWidgets.Center).rectTransform;
            registerBlocker?.Invoke(_albumScrim);
            J.Heading(_albumRoot, _icons, "art_album", "小镇相册", () => SetAlbumOpen(false), hasSubtitle: false);
            _albumCountText = J.Text(_albumRoot, _icons, "", 500, 17, 216, 34, 14, J.Mint, TextAnchor.MiddleRight);

            // Default View: Multi-photo scrollable thumbnail grid (3 columns)
            _albumGridView = CozyHudWidgets.CreateStretched(_albumRoot, "AlbumGridView");
            _albumGridScroll = J.List(_albumGridView, "AlbumGridScroll", 24, 74, 726, 396, 182, out _albumGridBar);
            _albumEmpty = J.Text(_albumGridView, _icons, "暂无照片",
                24, 232, 726, 40, 16, J.Muted, TextAnchor.MiddleCenter, false);
            J.ActionButton(_albumGridView, _icons, "打开相册目录", OpenAlbumDirectory, 590, 486, 160, 38, true, 13);

            // Detail View: Single photo large preview (shown after clicking any thumbnail)
            _albumDetailView = CozyHudWidgets.CreateStretched(_albumRoot, "AlbumDetailView");
            var frame = J.Tile(_albumDetailView, "PhotoFrame", 46, 74, 688, 360, J.Sand);
            _albumPhoto = J.Box(frame.transform, "PhotoImg", "flat", 8, 8, 672, 344, false);
            _albumPhoto.preserveAspect = true;
            _albumPhoto.color = Color.white;

            _albumCaption = J.Text(_albumDetailView, _icons, "", 46, 440, 688, 30, 14, J.Ink, TextAnchor.MiddleCenter);
            _albumCaption.supportRichText = false;
            _albumCaption.resizeTextForBestFit = true;
            _albumCaption.resizeTextMinSize = 11;
            _albumCaption.resizeTextMaxSize = 14;

            J.ActionButton(_albumDetailView, _icons, "‹ 返回相册", CloseAlbumDetail, 46, 484, 124, 38, false, 13);
            _albumPrev = J.ActionButton(_albumDetailView, _icons, "‹ 上一张", () => StepAlbum(-1), 220, 484, 104, 38, false, 13);
            _albumPageText = J.Text(_albumDetailView, _icons, "0 / 0", 330, 484, 116, 38, 14, J.Muted, TextAnchor.MiddleCenter);
            _albumNext = J.ActionButton(_albumDetailView, _icons, "下一张 ›", () => StepAlbum(1), 452, 484, 104, 38, false, 13);
            J.ActionButton(_albumDetailView, _icons, "打开相册目录", OpenAlbumDirectory, 586, 484, 148, 38, true, 13);

            _albumDetailView.gameObject.SetActive(false);
            _albumScrim.gameObject.SetActive(false);
        }

        public void SetAlbumOpen(bool open)
        {
            if (!_built) return;
            if (open) CloseAll();
            _albumDetailMode = false;
            _albumScrim.gameObject.SetActive(open);
            _albumRoot.gameObject.SetActive(open);
            if (open)
            {
                _albumScrim.SetAsLastSibling();
                FitToViewport(_albumRoot, _albumScrim);
                _albumGridScroll?.ResetScrollImmediate();
                RefreshAlbum();
            }
        }

        public void OpenAlbumDetail(int index)
        {
            if (!_built || !IsAlbumOpen || _albumDisplayItems.Count == 0) return;
            _albumIndex = Mathf.Clamp(index, 0, _albumDisplayItems.Count - 1);
            _albumDetailMode = true;
            RefreshAlbumDetailOnly();
        }

        public void CloseAlbumDetail()
        {
            if (!_built) return;
            _albumDetailMode = false;
            if (IsAlbumOpen) RefreshAlbum();
        }

        private void StepAlbum(int delta)
        {
            int count = _albumDisplayItems.Count;
            if (count == 0) return;
            _albumIndex = (_albumIndex + delta + count) % count;
            RefreshAlbumDetailOnly();
        }

        public void RefreshAlbum()
        {
            if (!_built || !IsAlbumOpen) return;
            RebuildAlbumDisplayItems();
            PruneUnusedAlbumTextures();

            int count = _albumDisplayItems.Count;
            if (count == 0) _albumDetailMode = false;

            _albumGridView.gameObject.SetActive(!_albumDetailMode);
            _albumDetailView.gameObject.SetActive(_albumDetailMode);

            if (_albumDetailMode)
            {
                RefreshAlbumDetailOnly();
                return;
            }

            _albumCountText.text = count > 0 ? $"共 {count} 张" : string.Empty;
            _albumEmpty.gameObject.SetActive(count == 0);
            ClearChildren(_albumGridCards);

            const int cols = 3;
            const float cardW = 234f;
            const float cardH = 170f;
            const float gapX = 12f;
            const float gapY = 12f;

            for (int i = 0; i < count; i++)
            {
                var item = _albumDisplayItems[i];
                int col = i % cols;
                int row = i / cols;
                var card = J.Box(_albumGridScroll.content, "PhotoCard_" + i, "card",
                    col * (cardW + gapX), row * (cardH + gapY), cardW, cardH, true);
                var r = card.rectTransform;
                int capturedIndex = i;
                CozyHudWidgets.AttachButton(r, () => OpenAlbumDetail(capturedIndex), Color.white);

                var thumbFrame = J.Tile(r, "ThumbFrame", 8, 8, cardW - 16f, 124f, J.Sand);
                var thumbImg = J.Box(thumbFrame.transform, "ThumbImg", "flat", 3, 3, cardW - 22f, 118f, false);
                thumbImg.preserveAspect = true;
                Sprite sp = LoadCachedPhotoSprite(item.filePath);
                thumbImg.sprite = sp;
                thumbImg.color = sp != null ? Color.white : new Color(0.92f, 0.87f, 0.78f, 1f);

                string cardTitle = FormatPhotoCardTitle(item);
                var titleLbl = J.Text(r, _icons, cardTitle, 10, 136, 146, 26, 12, J.Ink, TextAnchor.MiddleLeft);
                titleLbl.supportRichText = false;
                titleLbl.resizeTextForBestFit = true;
                titleLbl.resizeTextMinSize = 10;
                titleLbl.resizeTextMaxSize = 12;

                string dateTag = FormatPhotoCardDate(item);
                var dateLbl = J.Text(r, _icons, dateTag, 158, 136, 66, 26, 11, J.Muted, TextAnchor.MiddleRight, false);
                dateLbl.supportRichText = false;
                dateLbl.resizeTextForBestFit = true;
                dateLbl.resizeTextMinSize = 9;
                dateLbl.resizeTextMaxSize = 11;

                SetLayerRecursively(r, _albumRoot.gameObject.layer);
                _albumGridCards.Add(card.gameObject);
            }

            int rows = Mathf.CeilToInt(count / (float)cols);
            float contentH = Mathf.Max(396f, rows > 0 ? rows * cardH + (rows - 1) * gapY : 396f);
            _albumGridScroll.content.sizeDelta = new Vector2(726f, contentH);
            bool scrollable = contentH > 397f;
            _albumGridScroll.vertical = scrollable;
            _albumGridBar.gameObject.SetActive(scrollable);
            if (!scrollable) _albumGridScroll.ResetScrollImmediate();
        }

        private void RefreshAlbumDetailOnly()
        {
            int count = _albumDisplayItems.Count;
            if (count == 0)
            {
                _albumDetailMode = false;
                RefreshAlbum();
                return;
            }

            _albumGridView.gameObject.SetActive(false);
            _albumDetailView.gameObject.SetActive(true);

            _albumIndex = Mathf.Clamp(_albumIndex, 0, count - 1);
            var item = _albumDisplayItems[_albumIndex];
            _albumPrev.interactable = count > 1;
            _albumNext.interactable = count > 1;
            _albumPageText.text = $"{_albumIndex + 1} / {count}";
            _albumCountText.text = string.Empty;
            _albumCaption.text = FormatPhotoCaption(item);

            Sprite sp = LoadCachedPhotoSprite(item.filePath);
            _albumPhoto.sprite = sp;
            _albumPhoto.color = sp != null ? Color.white : new Color(0.92f, 0.87f, 0.78f, 1f);
        }

        private void RebuildAlbumDisplayItems()
        {
            _albumDisplayItems.Clear();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var recorded = _tracker.DepthService.Album;
            for (int i = 0; i < recorded.Count; i++)
            {
                var entry = recorded[i];
                if (entry == null || string.IsNullOrEmpty(entry.filePath)) continue;
                string full;
                try { full = Path.GetFullPath(entry.filePath); }
                catch { continue; }
                if (!File.Exists(full)) continue;
                if (seen.Add(full)) _albumDisplayItems.Add(entry);
            }

            // Also discover any PNG screenshots in the unified album folder (and legacy Postcards subfolder)
            // so global photos and previously saved shots always appear in the in-game album.
            var diskFiles = new List<FileInfo>();
            string rootDir = TownReleasePaths.GetReleaseScreenshotsDirectory();
            CollectPngFiles(rootDir, diskFiles);
            CollectPngFiles(Path.Combine(rootDir, "Postcards"), diskFiles);
            diskFiles.Sort((a, b) => b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc));

            for (int i = 0; i < diskFiles.Count; i++)
            {
                var fi = diskFiles[i];
                string full = fi.FullName;
                if (!seen.Add(full)) continue;
                bool isPostcard = fi.Name.StartsWith("Postcard_", StringComparison.OrdinalIgnoreCase);
                _albumDisplayItems.Add(new TownPostcardEntry
                {
                    filePath = full,
                    tuanziName = isPostcard ? "打卡明信片" : "小镇全景",
                    locationName = "团团镇",
                    dayIndex = 0,
                    seasonName = string.Empty,
                    capturedDateText = fi.LastWriteTime.ToString("yyyy-MM-dd HH:mm")
                });
            }
        }

        private static void CollectPngFiles(string dir, List<FileInfo> dest)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
            try
            {
                var info = new DirectoryInfo(dir);
                var files = info.GetFiles("*.png", SearchOption.TopDirectoryOnly);
                for (int i = 0; i < files.Length; i++) dest.Add(files[i]);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TownAlbum] Failed to scan {dir}: {ex.Message}");
            }
        }

        private static string FormatPhotoCardTitle(TownPostcardEntry item)
        {
            if (item == null) return "小镇留念";
            if (string.IsNullOrEmpty(item.locationName) || item.locationName == "团团镇" || item.tuanziName == item.locationName)
                return string.IsNullOrEmpty(item.tuanziName) ? "小镇留念" : item.tuanziName;
            return $"{item.tuanziName} · {item.locationName}";
        }

        private static string FormatPhotoCardDate(TownPostcardEntry item)
        {
            if (item == null) return string.Empty;
            if (item.dayIndex > 0 && !string.IsNullOrEmpty(item.seasonName))
                return $"第{item.dayIndex}天·{item.seasonName}";
            if (!string.IsNullOrEmpty(item.capturedDateText) && item.capturedDateText.Length >= 10)
                return item.capturedDateText.Substring(5, 5);
            return item.capturedDateText ?? string.Empty;
        }

        private static string FormatPhotoCaption(TownPostcardEntry item)
        {
            if (item == null) return string.Empty;
            string title = FormatPhotoCardTitle(item);
            if (item.dayIndex > 0 && !string.IsNullOrEmpty(item.seasonName))
                return $"{title}  ·  第{item.dayIndex}天（{item.seasonName}） · {item.capturedDateText}";
            return string.IsNullOrEmpty(item.capturedDateText) ? title : $"{title}  ·  {item.capturedDateText}";
        }

        private Sprite LoadCachedPhotoSprite(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            if (_albumTextureCache.TryGetValue(path, out var cached) && cached.sprite != null)
                return cached.sprite;

            if (!File.Exists(path)) return null;
            try
            {
                byte[] bytes = File.ReadAllBytes(path);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (tex.LoadImage(bytes))
                {
                    var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * 0.5f);
                    _albumTextureCache[path] = (tex, sprite);
                    return sprite;
                }
                DestroySafe(tex);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[TownAlbum] Failed to load photo {path}: {ex.Message}");
            }
            return null;
        }

        private void PruneUnusedAlbumTextures()
        {
            if (_albumTextureCache.Count == 0) return;
            var active = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < _albumDisplayItems.Count; i++)
                if (!string.IsNullOrEmpty(_albumDisplayItems[i].filePath)) active.Add(_albumDisplayItems[i].filePath);

            var stale = new List<string>();
            foreach (var kv in _albumTextureCache)
                if (!active.Contains(kv.Key)) stale.Add(kv.Key);

            for (int i = 0; i < stale.Count; i++)
            {
                var entry = _albumTextureCache[stale[i]];
                DestroySafe(entry.sprite);
                DestroySafe(entry.tex);
                _albumTextureCache.Remove(stale[i]);
            }
        }

        private void ReleaseAllAlbumTextures()
        {
            foreach (var kv in _albumTextureCache)
            {
                DestroySafe(kv.Value.sprite);
                DestroySafe(kv.Value.tex);
            }
            _albumTextureCache.Clear();
        }

        private static void DestroySafe(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        private static void SetLayerRecursively(Transform node, int layer)
        {
            node.gameObject.layer = layer;
            foreach (Transform child in node) SetLayerRecursively(child, layer);
        }

        private void OpenAlbumDirectory()
        {
            string dir = TownReleasePaths.GetReleaseScreenshotsDirectory();
            try
            {
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
                System.Diagnostics.Process.Start("explorer.exe", "\"" + dir + "\"");
#else
                Application.OpenURL(new Uri(dir).AbsoluteUri);
#endif
                _toast?.Invoke("已打开小镇相册目录");
            }
            catch (Exception ex)
            {
                _toast?.Invoke("打开相册目录失败：" + ex.Message);
            }
        }

        private static void FitToViewport(RectTransform root, RectTransform scrim)
        {
            float w = scrim.rect.width;
            float h = scrim.rect.height;
            if (w <= 100f || h <= 100f) return;
            root.localScale = Vector3.one * Mathf.Min(1f, (w - 28f) / Mathf.Max(1f, root.sizeDelta.x), (h - 28f) / Mathf.Max(1f, root.sizeDelta.y));
        }

        private static void ClearChildren(List<GameObject> rows)
        {
            for (int i = 0; i < rows.Count; i++) DestroySafe(rows[i]);
            rows.Clear();
        }
    }
}
