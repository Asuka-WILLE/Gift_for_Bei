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

        private readonly Queue<AchievementUnlockedEvent> _queue = new Queue<AchievementUnlockedEvent>();
        private CozyUiIconSetSO _iconSet;
        private RectTransform _banner;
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
                new Vector2(0f, -118f), new Vector2(396f, 58f), CozyUiTheme.FromHex("#FFF4D2", 0.98f), true, false);
            _banner = (RectTransform)card.transform;

            Image badge = CozyHudWidgets.Circle(_banner, "StarBadge", TopLeft, TopLeft,
                new Vector2(10f, -11f), 36f, CozyUiTheme.HighlightHoney, false, false);
            CozyHudWidgets.Icon((RectTransform)badge.transform, "StarIcon", CozyUiTheme.GetUiIcon(_iconSet, CozyUiIconId.Star),
                CozyHudWidgets.Center, CozyHudWidgets.Center, Vector2.zero, 20f);

            _titleText = CozyHudWidgets.Label(_banner, "AchTitle", "", TopLeft, TopLeft,
                new Vector2(56f, -6f), new Vector2(328f, 24f), 14, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleLeft, true, _iconSet);
            _descText = CozyHudWidgets.Label(_banner, "AchDesc", "", TopLeft, TopLeft,
                new Vector2(56f, -30f), new Vector2(328f, 22f), 11, CozyUiTheme.InkText, TextAnchor.MiddleLeft, false, _iconSet);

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
            _titleText.text = $"★ 成就解锁：{evt.Title}";
            _descText.text = evt.Description;
            _banner.gameObject.SetActive(true);
            _banner.SetAsLastSibling();
            _timer = 4.2f;
        }
    }
}
