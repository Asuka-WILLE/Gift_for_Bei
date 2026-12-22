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

        // Album
        private RectTransform _albumScrim, _albumRoot;
        private Image _albumPhoto;
        private Text _albumCaption, _albumPageText, _albumEmpty;
        private Button _albumPrev, _albumNext;
        private int _albumIndex;
        private Texture2D _loadedTex;
        private Sprite _loadedSprite;
        private string _loadedPath;
        private bool _built;

        public RectTransform DiaryRoot => _diaryRoot;
        public RectTransform QuestRoot => _questRoot;
        public RectTransform AlbumRoot => _albumRoot;
        public bool IsDiaryOpen => _diaryScrim != null && _diaryScrim.gameObject.activeSelf;
        public bool IsQuestOpen => _questScrim != null && _questScrim.gameObject.activeSelf;
        public bool IsAlbumOpen => _albumScrim != null && _albumScrim.gameObject.activeSelf;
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
            ReleaseAlbumTexture();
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
            var sub = J.Heading(_diaryRoot, _icons, "art_book", "小镇日记手账", () => SetDiaryOpen(false));
            sub.text = "自动记录团子们的搞笑日常、空中救援与节日回忆";
            _diaryCount = J.Text(_diaryRoot, _icons, "", 480, 12, 180, 26, 14, J.Mint, TextAnchor.MiddleRight);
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
                var pill = J.Tile(r, "Tag", 12, 10, 64, 22, entry.category == "救援" || entry.category == "委托" ? J.Honey : J.Leaf);
                J.Text(pill.transform, _icons, entry.category, 0, 0, 64, 22, 12, J.Ink);
                J.Text(r, _icons, entry.title, 86, 8, 430, 24, 15, J.Ink, TextAnchor.MiddleLeft);
                J.Text(r, _icons, $"第{entry.dayIndex}天 · {entry.seasonName}", 520, 8, 146, 24, 12, J.Muted, TextAnchor.MiddleRight, false);
                var body = J.Text(r, _icons, entry.content, 14, 36, 652, 26, 13, J.Muted, TextAnchor.MiddleLeft, false);
                body.supportRichText = false;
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
            var sub = J.Heading(_questRoot, _icons, "art_orders", "镇民趣事委托板", () => SetQuestOpen(false));
            sub.text = "轻松好玩的短剧情目标，伴随小镇 1★→5★ 成长领奖";
            _questCount = J.Text(_questRoot, _icons, "", 480, 12, 200, 26, 14, J.Mint, TextAnchor.MiddleRight);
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
                J.Text(r, _icons, q.Description, 14, 40, 450, 28, 12, J.Muted, TextAnchor.MiddleLeft, false);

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
        // 3. Town Postcard Album (小镇相册)
        // -------------------------------------------------------------------

        private void BuildAlbum(RectTransform canvasRoot, Action<RectTransform> registerBlocker)
        {
            _albumScrim = CozyHudWidgets.ModalScrim(canvasRoot, "S10_AlbumScrim", () => SetAlbumOpen(false));
            _albumRoot = J.Box(_albumScrim, "S10_TownAlbumPanel", "paper", 0, 0, 760, 536, true, CozyHudWidgets.Center).rectTransform;
            registerBlocker?.Invoke(_albumScrim);
            var sub = J.Heading(_albumRoot, _icons, "art_album", "小镇相册 · 团团明信片", () => SetAlbumOpen(false));
            sub.text = "浏览第一视角打卡拍下的可爱风景明信片";

            var frame = J.Tile(_albumRoot, "PhotoFrame", 50, 78, 660, 356, J.Sand);
            _albumPhoto = J.Box(frame.transform, "PhotoImg", "flat", 8, 8, 644, 340, false);
            _albumPhoto.preserveAspect = true;
            _albumPhoto.color = Color.white;
            _albumEmpty = J.Text(frame.transform, _icons, "相册还是空的~ 进入「团团视角」点「打卡拍照」留下第一张明信片吧！",
                20, 140, 620, 72, 15, J.Muted, TextAnchor.MiddleCenter, false);
            _albumEmpty.horizontalOverflow = HorizontalWrapMode.Wrap;

            _albumCaption = J.Text(_albumRoot, _icons, "", 50, 444, 660, 30, 14, J.Ink, TextAnchor.MiddleCenter);
            _albumPrev = J.ActionButton(_albumRoot, _icons, "‹ 上一张", () => StepAlbum(-1), 50, 482, 120, 36, false, 13);
            _albumPageText = J.Text(_albumRoot, _icons, "0 / 0", 180, 482, 180, 36, 14, J.Muted, TextAnchor.MiddleCenter);
            _albumNext = J.ActionButton(_albumRoot, _icons, "下一张 ›", () => StepAlbum(1), 370, 482, 120, 36, false, 13);
            J.ActionButton(_albumRoot, _icons, "打开相册目录", OpenAlbumDirectory, 550, 482, 160, 36, true, 13);

            _albumScrim.gameObject.SetActive(false);
        }

        public void SetAlbumOpen(bool open)
        {
            if (!_built) return;
            if (open) CloseAll();
            _albumScrim.gameObject.SetActive(open);
            _albumRoot.gameObject.SetActive(open);
            if (open)
            {
                _albumScrim.SetAsLastSibling();
                FitToViewport(_albumRoot, _albumScrim);
                _albumIndex = Mathf.Clamp(_albumIndex, 0, Mathf.Max(0, _tracker.DepthService.Album.Count - 1));
                RefreshAlbum();
            }
        }

        private void StepAlbum(int delta)
        {
            int count = _tracker.DepthService.Album.Count;
            if (count == 0) return;
            _albumIndex = (_albumIndex + delta + count) % count;
            RefreshAlbum();
        }

        public void RefreshAlbum()
        {
            if (!_built || !IsAlbumOpen) return;
            var album = _tracker.DepthService.Album;
            bool has = album.Count > 0;
            _albumEmpty.gameObject.SetActive(!has);
            _albumPhoto.gameObject.SetActive(has);
            _albumPrev.interactable = album.Count > 1;
            _albumNext.interactable = album.Count > 1;

            if (!has)
            {
                _albumCaption.text = "还没有明信片记录";
                _albumPageText.text = "0 / 0";
                return;
            }

            _albumIndex = Mathf.Clamp(_albumIndex, 0, album.Count - 1);
            var item = album[_albumIndex];
            _albumCaption.text = $"{item.tuanziName} · {item.locationName}  |  第{item.dayIndex}天（{item.seasonName}） · {item.capturedDateText}";
            _albumPageText.text = $"{_albumIndex + 1} / {album.Count}";
            LoadPhotoTexture(item.filePath);
        }

        private void LoadPhotoTexture(string path)
        {
            if (_loadedPath == path && _loadedSprite != null)
            {
                _albumPhoto.sprite = _loadedSprite;
                return;
            }
            ReleaseAlbumTexture();
            _loadedPath = path;
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                try
                {
                    byte[] bytes = File.ReadAllBytes(path);
                    _loadedTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (_loadedTex.LoadImage(bytes))
                    {
                        _loadedSprite = Sprite.Create(_loadedTex, new Rect(0, 0, _loadedTex.width, _loadedTex.height), Vector2.one * 0.5f);
                        _albumPhoto.sprite = _loadedSprite;
                        _albumPhoto.color = Color.white;
                        return;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[TownAlbum] Failed to load photo {path}: {ex.Message}");
                }
            }
            _albumPhoto.sprite = null;
            _albumPhoto.color = new Color(0.92f, 0.87f, 0.78f, 1f);
        }

        private void ReleaseAlbumTexture()
        {
            if (_loadedSprite != null) { Destroy(_loadedSprite); _loadedSprite = null; }
            if (_loadedTex != null) { Destroy(_loadedTex); _loadedTex = null; }
            _loadedPath = null;
        }

        private void OpenAlbumDirectory()
        {
            string dir = Path.Combine(TownReleasePaths.GetReleaseSaveDirectory(), "..", "Screenshots");
            try
            {
                dir = Path.GetFullPath(dir);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                Application.OpenURL("file://" + dir.Replace('\\', '/'));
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
            for (int i = 0; i < rows.Count; i++)
                if (rows[i] != null) Destroy(rows[i]);
            rows.Clear();
        }
    }
}
