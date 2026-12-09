using System;
using System.IO;
using TuanTuanTown.Core;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.UIAudioPolish
{
    /// <summary>
    /// Pure Photo Mode (H key or top-bar camera button):
    /// * Hides ALL gameplay HUD cleanly so the player enjoys an unobstructed postcard view.
    /// * Shows a minimal unobtrusive bottom-center capture bar (which hides itself during the exact screenshot frame!).
    /// * Saves crisp PNGs to local Screenshots/ directory and publishes PhotoCapturedEvent.
    /// </summary>
    public sealed class PhotoModeController : MonoBehaviour
    {
        private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);

        private UnityEngine.Camera _targetCamera;
        private CozyUiIconSetSO _iconSet;
        private Action<bool> _setGameplayHudVisible;
        private Canvas _photoCanvas;
        private RectTransform _controlBar;
        private Image _flashOverlay;
        private RectTransform _toastCard;
        private Text _toastText;
        private float _flashAlpha;
        private float _toastTimer;
        private bool _built;
        private bool _isPhotoMode;
        private string _customOutputDir;

        public bool IsPhotoModeActive => _isPhotoMode;
        public string LastSavedPhotoPath { get; private set; }
        public RectTransform ControlBar => _controlBar;

        public void SetOutputDirectoryOverride(string dir)
        {
            _customOutputDir = dir;
        }

        public void Build(UnityEngine.Camera targetCamera, CozyUiIconSetSO iconSet, Action<bool> setGameplayHudVisible)
        {
            if (_built) return;
            _built = true;
            _targetCamera = targetCamera;
            _iconSet = iconSet;
            _setGameplayHudVisible = setGameplayHudVisible;

            var go = new GameObject("S10_PhotoModeCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            _photoCanvas = go.GetComponent<Canvas>();
            if (_targetCamera != null)
            {
                _photoCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                _photoCanvas.worldCamera = _targetCamera;
                _photoCanvas.planeDistance = 0.9f;
                _photoCanvas.overrideSorting = true;
            }
            else
            {
                _photoCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            }
            _photoCanvas.sortingOrder = 260;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            var root = (RectTransform)go.transform;

            // Gentle camera shutter flash overlay (non-raycast)
            RectTransform flashRect = CozyHudWidgets.CreateStretched(root, "ShutterFlash");
            _flashOverlay = flashRect.gameObject.AddComponent<Image>();
            _flashOverlay.color = new Color(1f, 0.99f, 0.95f, 0f);
            _flashOverlay.raycastTarget = false;

            // Minimal translucent floating bottom-center control bar
            Image bar = CozyHudWidgets.Panel(root, "PhotoControlBar", BottomCenter, BottomCenter,
                new Vector2(0f, 20f), new Vector2(364f, 44f), CozyUiTheme.FromHex("#FAF4E6", 0.88f), true, true);
            _controlBar = (RectTransform)bar.transform;

            Image snapPill = CozyHudWidgets.Pill(_controlBar, "SnapPhotoBtn", TopLeft, TopLeft,
                new Vector2(10f, -7f), new Vector2(216f, 30f), CozyUiTheme.HighlightHoney, false, true);
            CozyHudWidgets.AttachButton((RectTransform)snapPill.transform, () => CaptureCleanPhoto(out _), CozyUiTheme.HighlightHoney);
            CozyHudWidgets.Label((RectTransform)snapPill.transform, "Label", "拍摄高清留念 (Space)", TopLeft, TopLeft,
                Vector2.zero, new Vector2(216f, 30f), 13, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);

            Image exitPill = CozyHudWidgets.Pill(_controlBar, "ExitPhotoBtn", TopLeft, TopLeft,
                new Vector2(234f, -7f), new Vector2(120f, 30f), CozyUiTheme.CardCream, false, true);
            CozyHudWidgets.AttachButton((RectTransform)exitPill.transform, ExitPhotoMode, CozyUiTheme.CardCream);
            CozyHudWidgets.Label((RectTransform)exitPill.transform, "Label", "退出拍照 (H)", TopLeft, TopLeft,
                Vector2.zero, new Vector2(120f, 30f), 12, CozyUiTheme.InkText, TextAnchor.MiddleCenter, true, _iconSet);

            // Saved path toast (auto-fades)
            Image toast = CozyHudWidgets.Panel(root, "PhotoSavedToast", BottomCenter, BottomCenter,
                new Vector2(0f, 74f), new Vector2(520f, 34f), CozyUiTheme.FromHex("#FFF8E8", 0.95f), true, false);
            _toastCard = (RectTransform)toast.transform;
            _toastText = CozyHudWidgets.Label(_toastCard, "ToastText", "", TopLeft, TopLeft,
                new Vector2(12f, 0f), new Vector2(496f, 34f), 12, CozyUiTheme.HeaderCocoa, TextAnchor.MiddleCenter, true, _iconSet);
            _toastCard.gameObject.SetActive(false);

            _controlBar.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!_built) return;
            float dt = Time.unscaledDeltaTime;

            if (_flashAlpha > 0f && _flashOverlay != null)
            {
                _flashAlpha = Mathf.Max(0f, _flashAlpha - dt * 3.8f);
                _flashOverlay.color = new Color(1f, 0.99f, 0.95f, _flashAlpha * 0.65f);
            }

            if (_toastTimer > 0f)
            {
                _toastTimer -= dt;
                if (_toastTimer <= 0f && _toastCard != null)
                {
                    _toastCard.gameObject.SetActive(false);
                }
            }

            if (_isPhotoMode && Application.isPlaying)
            {
                if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.F12))
                {
                    CaptureCleanPhoto(out _);
                }
            }
        }

        public bool IsPointOverPhotoUi(Vector2 screenPoint)
        {
            if (!_built || !_isPhotoMode || _controlBar == null || !_controlBar.gameObject.activeInHierarchy) return false;
            UnityEngine.Camera uiCam = _photoCanvas != null && _photoCanvas.renderMode == RenderMode.ScreenSpaceCamera ? _photoCanvas.worldCamera : null;
            return RectTransformUtility.RectangleContainsScreenPoint(_controlBar, screenPoint, uiCam);
        }

        public void EnterPhotoMode()
        {
            if (!_built || _isPhotoMode) return;
            _isPhotoMode = true;
            _setGameplayHudVisible?.Invoke(false);
            if (_controlBar != null) _controlBar.gameObject.SetActive(true);
        }

        public void ExitPhotoMode()
        {
            if (!_built || !_isPhotoMode) return;
            _isPhotoMode = false;
            if (_controlBar != null) _controlBar.gameObject.SetActive(false);
            if (_toastCard != null) _toastCard.gameObject.SetActive(false);
            _setGameplayHudVisible?.Invoke(true);
        }

        public void TogglePhotoMode()
        {
            if (_isPhotoMode) ExitPhotoMode();
            else EnterPhotoMode();
        }

        public string ResolveScreenshotsDirectory()
        {
            if (!string.IsNullOrWhiteSpace(_customOutputDir)) return _customOutputDir;
            try
            {
                string parent = Directory.GetParent(Application.dataPath)?.FullName;
                if (!string.IsNullOrEmpty(parent))
                {
                    string localDir = Path.Combine(parent, "Screenshots");
                    Directory.CreateDirectory(localDir);
                    return localDir;
                }
            }
            catch
            {
                // Fallback to persistentDataPath if install folder is read-only
            }
            string fallback = Path.Combine(Application.persistentDataPath, "Screenshots");
            Directory.CreateDirectory(fallback);
            return fallback;
        }

        /// <summary>
        /// Renders a 100% pure 3D PNG screenshot (no HUD, no photo control bar) synchronously to disk.
        /// </summary>
        public bool CaptureCleanPhoto(out string savedPath, int width = 0, int height = 0)
        {
            savedPath = null;
            UnityEngine.Camera cam = _targetCamera != null ? _targetCamera : UnityEngine.Camera.main;
            if (cam == null) return false;

            int w = width > 0 ? width : Mathf.Clamp(Screen.width > 0 ? Screen.width : 1280, 640, 3840);
            int h = height > 0 ? height : Mathf.Clamp(Screen.height > 0 ? Screen.height : 720, 360, 2160);

            bool barWasActive = _controlBar != null && _controlBar.gameObject.activeSelf;
            bool toastWasActive = _toastCard != null && _toastCard.gameObject.activeSelf;
            if (_controlBar != null) _controlBar.gameObject.SetActive(false);
            if (_toastCard != null) _toastCard.gameObject.SetActive(false);
            if (_flashOverlay != null) _flashOverlay.color = new Color(1f, 0.99f, 0.95f, 0f);

            RenderTexture prevActive = RenderTexture.active;
            RenderTexture prevTarget = cam.targetTexture;
            RenderTexture rt = null;
            Texture2D tex = null;

            try
            {
                string dir = ResolveScreenshotsDirectory();
                Directory.CreateDirectory(dir);
                string fileName = $"TuanTuanTown_{DateTime.Now:yyyyMMdd_HHmmss_fff}.png";
                savedPath = Path.Combine(dir, fileName);

                rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
                rt.Create();
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;

                tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();

                File.WriteAllBytes(savedPath, tex.EncodeToPNG());
                LastSavedPhotoPath = savedPath;

                _flashAlpha = 1f;
                if (_toastCard != null && _toastText != null)
                {
                    _toastText.text = $"📸 已保存高清留念：{fileName}（目录：Screenshots/）";
                    _toastCard.gameObject.SetActive(true);
                    _toastTimer = 4.2f;
                }

                EventBus.Publish(new PhotoCapturedEvent(savedPath));
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[PhotoModeController] Screenshot failed: {ex.Message}");
                return false;
            }
            finally
            {
                cam.targetTexture = prevTarget;
                RenderTexture.active = prevActive;
                if (rt != null)
                {
                    rt.Release();
                    DestroyImmediate(rt);
                }
                if (tex != null) DestroyImmediate(tex);
                if (_controlBar != null) _controlBar.gameObject.SetActive(barWasActive);
                if (!string.IsNullOrEmpty(savedPath) == false && _toastCard != null) _toastCard.gameObject.SetActive(toastWasActive);
            }
        }
    }
}
