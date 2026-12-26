using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.UIAudioPolish
{
    /// <summary>
    /// Golden honey toast popup at top-center whenever a healing achievement unlocks.
    /// </summary>
    public sealed class AchievementToastBanner : MonoBehaviour
    {
        private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private const float DisplayDuration = 4.2f;
        private const float EntranceDuration = 0.26f;

        private readonly Queue<AchievementUnlockedEvent> _queue = new Queue<AchievementUnlockedEvent>();
        private CozyUiIconSetSO _iconSet;
        private RectTransform _banner;
        private CanvasGroup _bannerOpacity;
        private Text _titleText;
        private Text _descText;
        private float _timer;
        private bool _built;
        private bool _bound;

        public RectTransform BannerRoot => _banner;
        public bool IsShowing => _banner != null && _banner.gameObject.activeSelf;

        public void Build(RectTransform canvasRoot, CozyUiIconSetSO iconSet)
        {
            if (_built || canvasRoot == null) return;
            _built = true;
            _iconSet = iconSet;

            Image card = CozyHudWidgets.Panel(canvasRoot, "S10_AchievementToast", TopCenter, TopCenter,
                new Vector2(0f, -72f), new Vector2(416f, 61f), CozyUiTheme.PanelCream, true, false);
            _banner = card.rectTransform;
            _bannerOpacity = _banner.gameObject.AddComponent<CanvasGroup>();
            _bannerOpacity.blocksRaycasts = false;
            _bannerOpacity.interactable = false;

            Image badge = CozyHudWidgets.Circle(_banner, "StarBadge", TopLeft, TopLeft,
                new Vector2(11f, -10f), 38f, JournalUi.Leaf);
            CozyHudWidgets.Icon(badge.rectTransform, "StarIcon", JournalUi.Art("art_cup"),
                CozyHudWidgets.Center, CozyHudWidgets.Center, Vector2.zero, 31f);

            _titleText = CozyHudWidgets.Label(_banner, "AchTitle", "", TopLeft, TopLeft,
                new Vector2(60f, -6f), new Vector2(344f, 24f), 15, CozyUiTheme.HeaderCocoa, bold: true, iconSet: _iconSet);
            _titleText.resizeTextForBestFit = true;
            _titleText.resizeTextMinSize = 11;
            _titleText.resizeTextMaxSize = 15;
            _descText = CozyHudWidgets.Label(_banner, "AchDesc", "", TopLeft, TopLeft,
                new Vector2(60f, -30f), new Vector2(344f, 22f), 12, CozyUiTheme.InkText, iconSet: _iconSet);
            _descText.resizeTextForBestFit = true;
            _descText.resizeTextMinSize = 10;
            _descText.resizeTextMaxSize = 12;

            _banner.gameObject.SetActive(false);
            Bind();
        }

        private void OnEnable() => Bind();
        private void OnDisable() => Unbind();
        private void OnDestroy() => Unbind();

        private void Update()
        {
            if (!_built) return;
            if (_timer > 0f)
            {
                _timer -= Time.unscaledDeltaTime;
                if (_timer <= 0f)
                {
                    if (_queue.Count > 0) ShowNext();
                    else if (_banner != null) _banner.gameObject.SetActive(false);
                }
                else if (_banner != null && _bannerOpacity.alpha < 1f)
                {
                    ApplyEntrance(Mathf.Clamp01((DisplayDuration - _timer) / EntranceDuration));
                }
            }
            else if (_queue.Count > 0)
            {
                ShowNext();
            }
        }

        private void Bind()
        {
            if (_bound) return;
            _bound = true;
            EventBus.Subscribe<AchievementUnlockedEvent>(OnAchievementUnlocked);
            EventBus.Subscribe<GameWillRestoreEvent>(OnGameWillRestore);
        }

        private void Unbind()
        {
            if (!_bound) return;
            _bound = false;
            EventBus.Unsubscribe<AchievementUnlockedEvent>(OnAchievementUnlocked);
            EventBus.Unsubscribe<GameWillRestoreEvent>(OnGameWillRestore);
        }

        private void OnGameWillRestore(GameWillRestoreEvent _)
        {
            _queue.Clear();
            _timer = 0f;
            if (_banner != null) _banner.gameObject.SetActive(false);
        }

        private void OnAchievementUnlocked(AchievementUnlockedEvent evt)
        {
            _queue.Enqueue(evt);
            if (_timer <= 0f) ShowNext();
        }

        private void ShowNext()
        {
            if (!_built || _banner == null || _queue.Count == 0) return;
            var evt = _queue.Dequeue();
            _titleText.text = $"成就解锁 · {evt.Title}";
            _descText.text = evt.Description;
            ApplyEntrance(Application.isPlaying ? 0f : 1f);
            _banner.gameObject.SetActive(true);
            _banner.SetAsLastSibling();
            _timer = DisplayDuration;
        }

        private void ApplyEntrance(float progress)
        {
            float scale = Mathf.SmoothStep(0.94f, 1f, progress) + Mathf.Sin(Mathf.PI * progress) * 0.035f;
            _banner.localScale = new Vector3(scale, scale, 1f);
            _bannerOpacity.alpha = Mathf.SmoothStep(0.55f, 1f, progress);
        }
    }
}
