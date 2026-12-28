using System;
using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace TuanTuanTown.TuanziAI
{
    /// <summary>4x2 procedural icon atlas indices for TuanziMoodBubble3D.</summary>
    public enum BubbleIcon
    {
        Sparkle = 0,
        Work = 1,
        Bread = 2,
        Sleep = 3,
        Pout = 4,
        Panic = 5,
        Dizzy = 6,
        RoadBoost = 7
    }

    /// <summary>Pastel speech bubble color tones corresponding to Tuanzi AI states.</summary>
    public enum BubbleTone
    {
        Neutral = 0,
        Happy = 1,
        Work = 2,
        Hungry = 3,
        Sleep = 4,
        Pout = 5,
        Panic = 6,
        Road = 7
    }

    /// <summary>
    /// Lightweight 3D billboard mood &amp; quip bubble attached above a Tuanzi's head.
    /// Zero per-instance material leaks (uses shared GPU-instanced materials + MaterialPropertyBlock),
    /// zero raycast blocking (colliders stripped), and zero draw calls when hidden.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(200)]
    public class TuanziMoodBubble3D : MonoBehaviour
    {
        private const string RootName = "MoodBubble_Root";
        private const string PillName = "PillBackground";
        private const string IconName = "IconBadge";
        private const string TextName = "QuipText";

        private const string SpeechBubbleShaderName = "TuanTuanTown/SpeechBubble";
        private const string MoodIconShaderName = "TuanTuanTown/MoodIcon";
        private const string DynamicTextShaderName = "TuanTuanTown/DynamicText";

        private const float BaseAnchorY = 1.92f;
        private const float PillWidth = 1.48f;
        private const float PillHeight = 0.42f;
        private const float PillVisualCenterY = 0.06f * PillHeight; // Matches uv.y = 0.56 body center in TuanTuan_SpeechBubble.shader
        private const float IconSize = 0.23f;
        private const float PillSidePad = 0.16f;
        private const float IconTextGap = 0.065f;
        private const float UsablePillWidthRatio = 0.90f; // Inside shader's 0.94 capsule width minus border & endcap inset
        private const float MinPillWidth = 1.02f;
        private const float MaxPillWidth = 3.95f;
        private const float PopInDuration = 0.22f;
        private const float BobAmplitude = 0.032f;
        private const float BobFrequencyRad = 3.4f;
        private const float MaxUsableContentWidth = MaxPillWidth * UsablePillWidthRatio - PillSidePad * 2f;
        private const float MaxQuipLocalWidth = MaxUsableContentWidth - IconSize - IconTextGap;

        private const int BubbleFontSize = 56;
        private const float TextCharacterSize = 0.0315f;
        private const float TextVerticalCenterBiasPx = 7.5f;

        private const int AtlasWidth = 512;
        private const int AtlasHeight = 256;
        private const int AtlasTileSize = 128;
        private const int AtlasCols = 4;
        private const int AtlasRows = 2;

        private static readonly Vector3 RootBaseLocalPos = new Vector3(0f, BaseAnchorY, 0f);
        private static readonly Vector3 PillLocalScale = new Vector3(PillWidth, PillHeight, 1f);
        private static readonly Vector3 IconLocalPos = new Vector3(-PillWidth * 0.5f + PillSidePad + IconSize * 0.5f, PillVisualCenterY, -0.012f);
        private static readonly Vector3 IconLocalScale = new Vector3(IconSize, IconSize, 1f);
        private static readonly Vector3 TextLocalPos = new Vector3(0.08f, PillVisualCenterY, -0.014f);
        private static readonly Color QuipTextColor = new Color(0.24f, 0.18f, 0.16f, 1f);

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int BorderColorId = Shader.PropertyToID("_BorderColor");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int BaseMapSTId = Shader.PropertyToID("_BaseMap_ST");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int AspectId = Shader.PropertyToID("_Aspect");

        private static readonly Camera[] CameraScratch = new Camera[4];
        private static readonly List<TuanziMoodBubble3D> ActiveInstances = new List<TuanziMoodBubble3D>(32);

        // -----------------------------------------------------------------
        // Global bubble coordination (dedup, phrase cooldown, ambient cap, camera-distance culling)
        // -----------------------------------------------------------------

        /// <summary>Ambient bubbles refuse to repeat the same phrase across the whole town within this window.</summary>
        public const float DefaultPhraseCooldownSeconds = 18f;

        /// <summary>Hard ceiling on how many ambient speech bubbles may stay visible at the same time.</summary>
        public const int MaxSimultaneousAmbientBubbles = 5;

        /// <summary>Ambient bubbles are culled when the Tuanzi is farther than this from the active camera.</summary>
        public const float MaxAmbientCameraDistance = 28f;

        private const int RecentPhrasePruneThreshold = 256;

        private static readonly Dictionary<string, float> s_recentPhraseTimestamps = new Dictionary<string, float>(64, StringComparer.Ordinal);

        private static float CurrentBubbleClock => Application.isPlaying ? Time.unscaledTime : Time.realtimeSinceStartup;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetBubbleCoordinationOnSubsystemRegistration() => ResetGlobalBubbleBudget();

        /// <summary>Clears every recorded phrase timestamp (used by domain reload hooks and automated tests).</summary>
        public static void ResetGlobalBubbleBudget()
        {
            s_recentPhraseTimestamps.Clear();
        }

        private static void RecordPhraseTimestamp(string text)
        {
            if (string.IsNullOrEmpty(text)) return;

            float now = CurrentBubbleClock;
            s_recentPhraseTimestamps[text] = now;

            if (s_recentPhraseTimestamps.Count > RecentPhrasePruneThreshold)
            {
                var pruneCutoff = now - DefaultPhraseCooldownSeconds * 2f;
                var staleKeys = new List<string>(32);
                foreach (var kvp in s_recentPhraseTimestamps)
                {
                    if (kvp.Value < pruneCutoff) staleKeys.Add(kvp.Key);
                }
                for (int i = 0; i < staleKeys.Count; i++)
                {
                    s_recentPhraseTimestamps.Remove(staleKeys[i]);
                }
            }
        }

        private static Font _sharedFont;
        private static Texture2D _sharedIconAtlas;
        private static Material _sharedBubbleMat;
        private static Material _sharedIconMat;
        private static Material _sharedRuntimeTextMat;

        [SerializeField, HideInInspector] private Transform bubbleRoot;
        [SerializeField, HideInInspector] private MeshRenderer pillRenderer;
        [SerializeField, HideInInspector] private MeshRenderer iconRenderer;
        [SerializeField, HideInInspector] private TextMesh quipTextMesh;
        [SerializeField, HideInInspector] private MeshRenderer textRenderer;

        [SerializeField] private Material bubbleMaterial;
        [SerializeField] private Material iconMaterial;
        [SerializeField] private Material textMaterial;
        [SerializeField] private Texture2D iconAtlasTexture;

        private MaterialPropertyBlock _pillMpb;
        private MaterialPropertyBlock _iconMpb;
        private MaterialPropertyBlock _textMpb;

        private bool _isVisible;
        private bool _hiddenForFirstPerson;
        private bool _firstPersonEventSubscribed;
        private string _currentText = string.Empty;
        private BubbleIcon _currentIcon = BubbleIcon.Sparkle;
        private BubbleTone _currentTone = BubbleTone.Neutral;

        private bool _hasAutoHideTimer;
        private float _remainingDuration;
        private float _popElapsed;
        private float _bobElapsed;
        private float _currentPillWidth = PillWidth;
        private Vector3 _popScale = Vector3.one;
        private int _lastSteppedFrame = -1;

        public bool IsVisible => _isVisible && !_hiddenForFirstPerson;
        public bool IsHiddenForFirstPerson => _hiddenForFirstPerson;
        public string CurrentText => _currentText;
        public BubbleIcon CurrentIcon => _currentIcon;

        /// <summary>Live bubble pill text (empty while hidden), used by duplicate-bubble detection.</summary>
        public string CurrentQuipText => _isVisible && quipTextMesh != null ? quipTextMesh.text : string.Empty;

        /// <summary>Number of currently visible bubble instances across the whole town.</summary>
        public static int CurrentVisibleBubbleCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < ActiveInstances.Count; i++)
                {
                    TuanziMoodBubble3D inst = ActiveInstances[i];
                    if (inst != null && inst.IsVisible) count++;
                }
                return count;
            }
        }

        /// <summary>True when any other visible bubble is currently showing exactly this text (strict zero duplicates).</summary>
        public static bool IsPhraseActiveOnAnyBubble(string text, TuanziMoodBubble3D excludeSelf = null)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < ActiveInstances.Count; i++)
            {
                TuanziMoodBubble3D inst = ActiveInstances[i];
                if (inst == null || ReferenceEquals(inst, excludeSelf)) continue;
                if (!inst.IsVisible) continue;
                if (string.Equals(inst.CurrentQuipText, text, StringComparison.Ordinal)) return true;
            }
            return false;
        }

        /// <summary>True when the phrase is visible right now or was displayed within <paramref name="cooldownSeconds"/>.</summary>
        public static bool IsPhraseRecentlyUsed(string text, float cooldownSeconds = DefaultPhraseCooldownSeconds)
        {
            if (string.IsNullOrEmpty(text)) return false;
            if (IsPhraseActiveOnAnyBubble(text)) return true;
            if (s_recentPhraseTimestamps.TryGetValue(text, out float lastShown)
                && CurrentBubbleClock - lastShown < cooldownSeconds)
            {
                return true;
            }
            return false;
        }

        /// <summary>True when two or more visible bubbles currently show identical non-empty text (automated-test helper).</summary>
        public static bool HasDuplicateVisibleBubbles()
        {
            for (int i = 0; i < ActiveInstances.Count; i++)
            {
                TuanziMoodBubble3D a = ActiveInstances[i];
                if (a == null || !a.IsVisible) continue;
                string textA = a.CurrentQuipText;
                if (string.IsNullOrEmpty(textA)) continue;
                for (int j = i + 1; j < ActiveInstances.Count; j++)
                {
                    TuanziMoodBubble3D b = ActiveInstances[j];
                    if (b == null || !b.IsVisible) continue;
                    if (string.Equals(a.CurrentQuipText, b.CurrentQuipText, StringComparison.Ordinal)) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Deduplicated ambient quip entry point: rejects empty text, duplicate visible phrases, cooldown-fresh
        /// phrases, over-cap ambient crowds, and bubbles too far from the camera. High-priority calls
        /// (panic/dizzy/grabbed reactions or explicit timed messages) bypass every budget check.
        /// </summary>
        public bool TryShowCoordinatedQuip(string text, BubbleIcon icon, BubbleTone tone = BubbleTone.Neutral, float duration = 3.2f, bool highPriority = false)
        {
            if (string.IsNullOrEmpty(text)) return false;
            if (IsPhraseActiveOnAnyBubble(text, this)) return false;

            if (!highPriority)
            {
                if (IsPhraseRecentlyUsed(text, DefaultPhraseCooldownSeconds)) return false;

                int visibleOthers = 0;
                for (int i = 0; i < ActiveInstances.Count; i++)
                {
                    TuanziMoodBubble3D inst = ActiveInstances[i];
                    if (inst != null && !ReferenceEquals(inst, this) && inst.IsVisible) visibleOthers++;
                }
                if (visibleOthers >= MaxSimultaneousAmbientBubbles) return false;

                Camera cam = ResolveCamera(null);
                if (cam != null)
                {
                    Vector3 toCam = transform.position - cam.transform.position;
                    if (toCam.sqrMagnitude > MaxAmbientCameraDistance * MaxAmbientCameraDistance) return false;
                }
            }

            ShowQuip(text, icon, tone, duration);
            return true;
        }

        private void Awake()
        {
            EnsureBuilt(bubbleMaterial, iconMaterial, textMaterial, iconAtlasTexture);
        }

        private void RegisterActiveInstance()
        {
            for (int i = 0; i < ActiveInstances.Count; i++)
            {
                if (ReferenceEquals(ActiveInstances[i], this)) return;
            }
            ActiveInstances.Add(this);
        }

        private void OnEnable()
        {
            if (!_firstPersonEventSubscribed)
            {
                EventBus.Subscribe<CameraFirstPersonChangedEvent>(OnCameraFirstPersonChanged);
                _firstPersonEventSubscribed = true;
            }
            RegisterActiveInstance();
        }

        private void OnDisable()
        {
            if (_firstPersonEventSubscribed)
            {
                EventBus.Unsubscribe<CameraFirstPersonChangedEvent>(OnCameraFirstPersonChanged);
                _firstPersonEventSubscribed = false;
            }
            if (_hiddenForFirstPerson)
            {
                SetFirstPersonHidden(false);
            }
            for (int i = ActiveInstances.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(ActiveInstances[i], this) || ActiveInstances[i] == null)
                {
                    ActiveInstances.RemoveAt(i);
                }
            }
        }

        private void OnDestroy()
        {
            if (_firstPersonEventSubscribed)
            {
                EventBus.Unsubscribe<CameraFirstPersonChangedEvent>(OnCameraFirstPersonChanged);
                _firstPersonEventSubscribed = false;
            }
            _hiddenForFirstPerson = false;
        }

        private void OnCameraFirstPersonChanged(CameraFirstPersonChangedEvent evt)
        {
            bool isTarget = evt.Active && evt.Target != null && evt.Target.FollowTransform == transform;
            SetFirstPersonHidden(isTarget);
        }

        /// <summary>Hides or restores this Tuanzi's 3D speech bubble while observed in First-Person View.</summary>
        public void SetFirstPersonHidden(bool hidden)
        {
            if (_hiddenForFirstPerson == hidden) return;
            _hiddenForFirstPerson = hidden;

            if (bubbleRoot != null)
            {
                bool shouldShow = _isVisible && !_hiddenForFirstPerson;
                if (bubbleRoot.gameObject.activeSelf != shouldShow)
                {
                    bubbleRoot.gameObject.SetActive(shouldShow);
                }
                if (shouldShow)
                {
                    FaceCamera(null);
                }
            }
        }

        private void LateUpdate()
        {
            if (!Application.isPlaying || !_isVisible || _hiddenForFirstPerson || bubbleRoot == null) return;

            if (_lastSteppedFrame != Time.frameCount)
            {
                StepVisual(Time.deltaTime);
            }
            else
            {
                FaceCamera(null);
            }
        }

        /// <summary>
        /// Ensures the MoodBubble_Root hierarchy, shared font/materials, and colliders-free quads are ready.
        /// Safe to call repeatedly in both EditMode and PlayMode.
        /// </summary>
        public void EnsureBuilt(Material bubbleMat = null, Material iconMat = null, Material textMat = null, Texture2D iconAtlas = null)
        {
            EnsureSharedFont();

            if (bubbleMat != null) bubbleMaterial = bubbleMat;
            if (iconMat != null) iconMaterial = iconMat;
            if (textMat != null) textMaterial = textMat;
            if (iconAtlas != null) iconAtlasTexture = iconAtlas;

            Material resolvedBubbleMat = ResolveBubbleMaterial();
            Material resolvedIconMat = ResolveIconMaterial(out Texture2D resolvedAtlas);
            Material resolvedTextMat = ResolveTextMaterial();

            EnsureHierarchy(resolvedBubbleMat, resolvedIconMat, resolvedTextMat, resolvedAtlas);

            if (!_isVisible && bubbleRoot != null && bubbleRoot.gameObject.activeSelf)
            {
                bubbleRoot.gameObject.SetActive(false);
            }
        }

        /// <summary>Displays a styled quip bubble above the Tuanzi with immediate dynamic font glyph population.</summary>
        public void ShowQuip(string text, BubbleIcon icon, BubbleTone tone = BubbleTone.Neutral, float duration = 3.2f)
        {
            RegisterActiveInstance();
            EnsureBuilt(bubbleMaterial, iconMaterial, textMaterial, iconAtlasTexture);
            if (bubbleRoot == null) return;

            string safeText = text ?? string.Empty;
            RecordPhraseTimestamp(safeText);
            _isVisible = true;
            _currentText = safeText;
            _currentIcon = icon;
            _currentTone = tone;
            _hasAutoHideTimer = duration > 0f;
            _remainingDuration = duration > 0f ? duration : 0f;
            _popElapsed = 0f;
            _bobElapsed = 0f;
            _popScale = Vector3.one;

            bubbleRoot.gameObject.SetActive(!_hiddenForFirstPerson);
            bubbleRoot.localPosition = RootBaseLocalPos;
            bubbleRoot.localScale = Vector3.one;

            if (_sharedFont != null)
            {
                if (_sharedFont.dynamic && !string.IsNullOrEmpty(safeText))
                {
                    _sharedFont.RequestCharactersInTexture(safeText, BubbleFontSize, FontStyle.Bold);
                }
                SyncFontTextureToAllActiveInstances();
            }

            if (quipTextMesh != null)
            {
                quipTextMesh.font = _sharedFont;
                quipTextMesh.fontSize = BubbleFontSize;
                quipTextMesh.characterSize = TextCharacterSize;
                quipTextMesh.text = safeText;
                ApplyDynamicBubbleLayout(safeText);
            }

            if (textRenderer != null && _sharedRuntimeTextMat != null)
            {
                textRenderer.sharedMaterial = _sharedRuntimeTextMat;
            }

            ApplyTonePropertyBlock(tone);
            ApplyIconPropertyBlock(icon);
            ApplyTextPropertyBlock();

            Camera cam = ResolveCamera(null);
            if (cam != null)
            {
                FaceCamera(cam);
            }
        }

        /// <summary>Hides the bubble immediately (sets MoodBubble_Root inactive for zero draw calls).</summary>
        public void HideBubble()
        {
            _isVisible = false;
            _hasAutoHideTimer = false;
            _remainingDuration = 0f;

            if (bubbleRoot != null)
            {
                bubbleRoot.localPosition = RootBaseLocalPos;
                bubbleRoot.localScale = Vector3.one;
                if (bubbleRoot.gameObject.activeSelf)
                {
                    bubbleRoot.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>
        /// Advances bubble pop-in, vertical bob, auto-hide timer, and camera billboarding.
        /// Driven automatically in PlayMode LateUpdate and callable deterministically in EditMode tests.
        /// </summary>
        public void StepVisual(float dt, Camera camOverride = null)
        {
            if (Application.isPlaying)
            {
                _lastSteppedFrame = Time.frameCount;
            }

            if (!_isVisible || bubbleRoot == null) return;

            float stepDt = Mathf.Max(0f, dt);

            if (_hasAutoHideTimer)
            {
                _remainingDuration -= stepDt;
                if (_remainingDuration <= 0f)
                {
                    HideBubble();
                    return;
                }
            }

            if (_hiddenForFirstPerson)
            {
                if (bubbleRoot.gameObject.activeSelf) bubbleRoot.gameObject.SetActive(false);
                return;
            }

            if (stepDt > 0f)
            {
                _popElapsed += stepDt;
                _bobElapsed += stepDt;
            }

            if (_popElapsed > 0f && _popElapsed < PopInDuration)
            {
                _popScale = EvaluatePopScale(Mathf.Clamp01(_popElapsed / PopInDuration));
            }
            else
            {
                _popScale = Vector3.one;
            }

            float bobY = Mathf.Sin(_bobElapsed * BobFrequencyRad) * BobAmplitude;
            bubbleRoot.localPosition = new Vector3(0f, BaseAnchorY + bobY, 0f);
            bubbleRoot.localScale = _popScale;

            Camera cam = ResolveCamera(camOverride);
            if (cam != null)
            {
                FaceCamera(cam);
            }
        }

        /// <summary>
        /// Aligns MoodBubble_Root to face the viewer, scales smoothly with camera distance so overview quips
        /// stay readable, and offsets along camera up/forward so the billboard never clips into the Tuanzi hat or plant.
        /// </summary>
        public void FaceCamera(Camera cam)
        {
            if (bubbleRoot == null) return;
            Camera targetCam = cam != null ? cam : ResolveCamera(null);
            if (targetCam == null) return;

            float bobY = Mathf.Sin(_bobElapsed * BobFrequencyRad) * BobAmplitude;
            Vector3 anchorWorld = transform.TransformPoint(new Vector3(0f, BaseAnchorY + bobY, 0f));
            float dist = Vector3.Distance(targetCam.transform.position, anchorWorld);
            float distScale = dist <= 8.5f ? 1f : Mathf.Clamp(1f + (dist - 8.5f) * 0.048f, 1f, 2.75f);

            float upClearance = 0.24f * distScale;
            float towardCam = 0.55f + 0.18f * distScale;
            bubbleRoot.position = anchorWorld + targetCam.transform.up * upClearance - targetCam.transform.forward * towardCam;
            bubbleRoot.rotation = targetCam.transform.rotation;
            bubbleRoot.localScale = _popScale * distScale;
        }

        /// <summary>
        /// Generates a crisp 512x256 RGBA32 4x2 icon atlas (128x128 tiles) using anti-aliased 2D SDF shapes:
        /// 0=Sparkle, 1=Work, 2=Bread, 3=Sleep, 4=Pout, 5=Panic, 6=Dizzy, 7=RoadBoost.
        /// </summary>
        public static Texture2D CreateProceduralIconAtlasTexture()
        {
            var tex = new Texture2D(AtlasWidth, AtlasHeight, TextureFormat.RGBA32, mipChain: false)
            {
                name = "T_MoodBubble_Icons",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color32[AtlasWidth * AtlasHeight];
            Vector2[] dizzyPts = BuildDizzySpiralPoints();

            for (int i = 0; i < 8; i++)
            {
                int col = i % AtlasCols;
                int row = i / AtlasCols;
                int originX = col * AtlasTileSize;
                int originY = (1 - row) * AtlasTileSize;

                DrawTile((BubbleIcon)i, pixels, originX, originY, dizzyPts);
            }

            tex.SetPixels32(pixels);
            tex.Apply(updateMipmaps: false, makeNoLongerReadable: false);
            return tex;
        }

        private void EnsureHierarchy(Material resolvedBubbleMat, Material resolvedIconMat, Material resolvedTextMat, Texture2D resolvedAtlas)
        {
            if (bubbleRoot == null)
            {
                Transform foundRoot = transform.Find(RootName);
                if (foundRoot != null)
                {
                    bubbleRoot = foundRoot;
                }
                else
                {
                    var rootGo = new GameObject(RootName);
                    bubbleRoot = rootGo.transform;
                    bubbleRoot.SetParent(transform, false);
                }
            }

            bubbleRoot.localPosition = RootBaseLocalPos;
            bubbleRoot.localRotation = Quaternion.identity;
            bubbleRoot.localScale = Vector3.one;

            SortingGroup sg = bubbleRoot.GetComponent<SortingGroup>();
            if (sg == null) sg = bubbleRoot.gameObject.AddComponent<SortingGroup>();
            sg.sortingOrder = 0;

            pillRenderer = EnsureQuadChild(PillName, Vector3.zero, PillLocalScale, resolvedBubbleMat, 0, pillRenderer);
            iconRenderer = EnsureQuadChild(IconName, IconLocalPos, IconLocalScale, resolvedIconMat, 1, iconRenderer);

            // Only override _BaseMap via MPB if the material itself does not carry the desired atlas
            if (iconRenderer != null && resolvedAtlas != null && resolvedIconMat != null)
            {
                Texture matTex = resolvedIconMat.HasProperty(BaseMapId) ? resolvedIconMat.GetTexture(BaseMapId) : null;
                if (matTex != resolvedAtlas)
                {
                    _iconMpb ??= new MaterialPropertyBlock();
                    iconRenderer.GetPropertyBlock(_iconMpb);
                    _iconMpb.SetTexture(BaseMapId, resolvedAtlas);
                    iconRenderer.SetPropertyBlock(_iconMpb);
                }
            }

            EnsureTextChild(resolvedTextMat);
            TuanziAIInternalUtil.DisableCollidersInHierarchy(bubbleRoot.gameObject, destroy: true);

            if (_isVisible)
            {
                ApplyTonePropertyBlock(_currentTone);
                ApplyIconPropertyBlock(_currentIcon);
                ApplyTextPropertyBlock();
            }
        }

        private MeshRenderer EnsureQuadChild(string childName, Vector3 localPos, Vector3 localScale, Material mat, int sortingOrder, MeshRenderer cachedRenderer)
        {
            Transform child = (cachedRenderer != null && cachedRenderer.transform.parent == bubbleRoot)
                ? cachedRenderer.transform
                : bubbleRoot.Find(childName);
            GameObject go;

            if (child != null)
            {
                go = child.gameObject;
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Quad);
                go.name = childName;
                go.transform.SetParent(bubbleRoot, false);
            }

            TuanziAIInternalUtil.DisableCollidersInHierarchy(go, destroy: true);

            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = localScale;

            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr == null) mr = go.AddComponent<MeshRenderer>();

            ConfigureRenderer(mr, mat, sortingOrder);
            return mr;
        }

        private void EnsureTextChild(Material resolvedTextMat)
        {
            Transform child = (quipTextMesh != null && quipTextMesh.transform.parent == bubbleRoot)
                ? quipTextMesh.transform
                : bubbleRoot.Find(TextName);
            GameObject go;

            if (child != null)
            {
                go = child.gameObject;
            }
            else
            {
                go = new GameObject(TextName);
                go.transform.SetParent(bubbleRoot, false);
            }

            go.transform.localPosition = TextLocalPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            if (quipTextMesh == null) quipTextMesh = go.GetComponent<TextMesh>();
            if (quipTextMesh == null) quipTextMesh = go.AddComponent<TextMesh>();

            quipTextMesh.font = _sharedFont;
            quipTextMesh.fontSize = BubbleFontSize;
            quipTextMesh.characterSize = TextCharacterSize;
            quipTextMesh.fontStyle = FontStyle.Bold;
            quipTextMesh.anchor = TextAnchor.MiddleCenter;
            quipTextMesh.alignment = TextAlignment.Center;
            quipTextMesh.color = QuipTextColor;

            textRenderer = go.GetComponent<MeshRenderer>();
            if (textRenderer != null)
            {
                ConfigureRenderer(textRenderer, resolvedTextMat, 2);
                ApplyTextPropertyBlock();
            }
        }

        private static void ConfigureRenderer(MeshRenderer mr, Material mat, int sortingOrder)
        {
            if (mr == null) return;
            if (mat != null && mr.sharedMaterial != mat)
            {
                mr.sharedMaterial = mat;
            }
            mr.sortingOrder = sortingOrder;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = LightProbeUsage.Off;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        private Material ResolveBubbleMaterial()
        {
            return ResolveOrCreateSharedMaterial(
                ref bubbleMaterial,
                ref _sharedBubbleMat,
                "M_Tuanzi_SpeechBubble",
                SpeechBubbleShaderName,
                "Universal Render Pipeline/Unlit",
                mat =>
                {
                    if (mat.HasProperty(AspectId))
                    {
                        mat.SetFloat(AspectId, PillWidth / PillHeight);
                    }
                });
        }

        private Material ResolveIconMaterial(out Texture2D resolvedAtlas)
        {
            resolvedAtlas = iconAtlasTexture != null ? iconAtlasTexture : GetOrCreateSharedIconAtlas();

            Material mat = ResolveOrCreateSharedMaterial(
                ref iconMaterial,
                ref _sharedIconMat,
                "M_MoodBubble_Icons",
                MoodIconShaderName,
                "Universal Render Pipeline/Unlit",
                null);

            if (mat == _sharedIconMat)
            {
                if (mat.HasProperty(BaseMapId) && mat.GetTexture(BaseMapId) != resolvedAtlas)
                {
                    mat.SetTexture(BaseMapId, resolvedAtlas);
                }
            }
            else if (iconAtlasTexture == null && mat.HasProperty(BaseMapId) && mat.GetTexture(BaseMapId) is Texture2D matTex)
            {
                resolvedAtlas = matTex;
            }

            return mat;
        }

        private Material ResolveTextMaterial()
        {
            // Keep M_Tuanzi_BubbleText on disk untouched while binding live dynamic font texture onto a single shared DontSave material
            if (_sharedRuntimeTextMat == null)
            {
                Shader shader = Shader.Find(DynamicTextShaderName);
                if (shader == null) shader = Shader.Find("GUI/Text Shader");
                if (shader == null) return null;

                _sharedRuntimeTextMat = new Material(shader)
                {
                    name = "M_Tuanzi_BubbleText_Runtime",
                    enableInstancing = true,
                    hideFlags = HideFlags.DontSave
                };
                if (_sharedRuntimeTextMat.HasProperty(BaseColorId))
                {
                    _sharedRuntimeTextMat.SetColor(BaseColorId, Color.white);
                }
            }

            if (_sharedFont != null && _sharedFont.material != null && _sharedFont.material.mainTexture != null)
            {
                SyncTextureOnMaterial(_sharedRuntimeTextMat, _sharedFont.material.mainTexture);
            }

            return _sharedRuntimeTextMat;
        }

        private static Material ResolveOrCreateSharedMaterial(
            ref Material instanceField,
            ref Material staticShared,
            string matName,
            string shaderName,
            string fallbackShaderName,
            Action<Material> onCreated)
        {
            if (instanceField != null) return instanceField;

            Material loaded = Resources.Load<Material>(matName);
            if (loaded != null)
            {
                instanceField = loaded;
                return loaded;
            }

            if (staticShared == null)
            {
                Shader shader = Shader.Find(shaderName);
                if (shader == null) shader = Shader.Find(fallbackShaderName);
                if (shader == null) return null;

                staticShared = new Material(shader)
                {
                    name = matName,
                    enableInstancing = true,
                    hideFlags = HideFlags.DontSave
                };
                onCreated?.Invoke(staticShared);
            }
            return staticShared;
        }

        private static Texture2D GetOrCreateSharedIconAtlas()
        {
            if (_sharedIconAtlas == null)
            {
                _sharedIconAtlas = CreateProceduralIconAtlasTexture();
                _sharedIconAtlas.hideFlags = HideFlags.DontSave;
            }
            return _sharedIconAtlas;
        }

        private static void EnsureSharedFont()
        {
            bool needsRebuild = _sharedFont == null ||
                                _sharedFont.material == null ||
                                _sharedFont.material.mainTexture == null;

            if (needsRebuild)
            {
                _sharedFont = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft YaHei", "Microsoft YaHei UI", "SimHei", "DengXian" },
                    BubbleFontSize);

                if (_sharedFont != null)
                {
                    _sharedFont.hideFlags = HideFlags.DontSave;
                    _sharedFont.RequestCharactersInTexture("团", BubbleFontSize, FontStyle.Bold);
                    if (_sharedFont.material != null)
                    {
                        _sharedFont.material.hideFlags = HideFlags.DontSave;
                        if (_sharedFont.material.mainTexture != null)
                        {
                            _sharedFont.material.mainTexture.hideFlags = HideFlags.DontSave;
                        }
                    }
                }
                else
                {
                    _sharedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
            }

            Font.textureRebuilt -= HandleFontTextureRebuilt;
            Font.textureRebuilt += HandleFontTextureRebuilt;
        }

        private static void HandleFontTextureRebuilt(Font rebuiltFont)
        {
            if (_sharedFont == null || rebuiltFont != _sharedFont) return;
            SyncFontTextureToAllActiveInstances();
        }

        private static void SyncFontTextureToAllActiveInstances()
        {
            if (_sharedFont == null || _sharedFont.material == null) return;
            Texture fontTex = _sharedFont.material.mainTexture;
            if (fontTex == null) return;

            if (_sharedRuntimeTextMat != null)
            {
                SyncTextureOnMaterial(_sharedRuntimeTextMat, fontTex);
            }

            for (int i = ActiveInstances.Count - 1; i >= 0; i--)
            {
                TuanziMoodBubble3D inst = ActiveInstances[i];
                if (inst == null)
                {
                    ActiveInstances.RemoveAt(i);
                    continue;
                }
                if (inst._isVisible && inst.textRenderer != null)
                {
                    if (_sharedRuntimeTextMat != null && inst.textRenderer.sharedMaterial != _sharedRuntimeTextMat)
                    {
                        inst.textRenderer.sharedMaterial = _sharedRuntimeTextMat;
                    }
                    inst.ApplyTextPropertyBlock();
                }
            }
        }

        private static void SyncTextureOnMaterial(Material mat, Texture fontTex)
        {
            if (mat.mainTexture != fontTex)
            {
                mat.mainTexture = fontTex;
            }
            if (mat.HasProperty(MainTexId) && mat.GetTexture(MainTexId) != fontTex)
            {
                mat.SetTexture(MainTexId, fontTex);
            }
        }

        private void ApplyTonePropertyBlock(BubbleTone tone)
        {
            if (pillRenderer == null) return;

            GetToneColors(tone, out Color fillColor, out Color borderColor);
            _pillMpb ??= new MaterialPropertyBlock();
            pillRenderer.GetPropertyBlock(_pillMpb);
            _pillMpb.SetColor(BaseColorId, fillColor);
            _pillMpb.SetColor(BorderColorId, borderColor);
            _pillMpb.SetFloat(AspectId, Mathf.Max(1.2f, _currentPillWidth / PillHeight));
            pillRenderer.SetPropertyBlock(_pillMpb);
        }

        private void ApplyIconPropertyBlock(BubbleIcon icon)
        {
            if (iconRenderer == null) return;

            int idx = Mathf.Clamp((int)icon, 0, AtlasCols * AtlasRows - 1);
            int col = idx % AtlasCols;
            int row = idx / AtlasCols;
            Vector4 st = new Vector4(0.25f, 0.5f, col * 0.25f, (1 - row) * 0.5f);

            _iconMpb ??= new MaterialPropertyBlock();
            iconRenderer.GetPropertyBlock(_iconMpb);
            _iconMpb.SetColor(BaseColorId, Color.white);
            _iconMpb.SetVector(BaseMapSTId, st);
            iconRenderer.SetPropertyBlock(_iconMpb);
        }

        private void ApplyTextPropertyBlock()
        {
            if (textRenderer == null) return;

            _textMpb ??= new MaterialPropertyBlock();
            textRenderer.GetPropertyBlock(_textMpb);
            _textMpb.SetColor(BaseColorId, Color.white);
            textRenderer.SetPropertyBlock(_textMpb);
        }

        private static void GetToneColors(BubbleTone tone, out Color fillColor, out Color borderColor)
        {
            switch (tone)
            {
                case BubbleTone.Happy:
                    fillColor = new Color(1.00f, 0.97f, 0.90f, 0.96f);
                    borderColor = new Color(0.84f, 0.50f, 0.36f, 0.96f);
                    break;
                case BubbleTone.Work:
                    fillColor = new Color(0.93f, 0.98f, 1.00f, 0.96f);
                    borderColor = new Color(0.30f, 0.56f, 0.76f, 0.96f);
                    break;
                case BubbleTone.Hungry:
                    fillColor = new Color(1.00f, 0.94f, 0.87f, 0.96f);
                    borderColor = new Color(0.82f, 0.48f, 0.22f, 0.96f);
                    break;
                case BubbleTone.Sleep:
                    fillColor = new Color(0.95f, 0.93f, 1.00f, 0.96f);
                    borderColor = new Color(0.46f, 0.42f, 0.74f, 0.96f);
                    break;
                case BubbleTone.Pout:
                    fillColor = new Color(1.00f, 0.91f, 0.93f, 0.96f);
                    borderColor = new Color(0.84f, 0.34f, 0.46f, 0.96f);
                    break;
                case BubbleTone.Panic:
                    fillColor = new Color(1.00f, 0.92f, 0.89f, 0.96f);
                    borderColor = new Color(0.88f, 0.28f, 0.26f, 0.96f);
                    break;
                case BubbleTone.Road:
                    fillColor = new Color(0.91f, 0.99f, 0.93f, 0.96f);
                    borderColor = new Color(0.26f, 0.66f, 0.46f, 0.96f);
                    break;
                case BubbleTone.Neutral:
                default:
                    fillColor = new Color(1.00f, 0.99f, 0.96f, 0.96f);
                    borderColor = new Color(0.45f, 0.34f, 0.28f, 0.95f);
                    break;
            }
        }

        private void ApplyDynamicBubbleLayout(string text)
        {
            float rawTextWidth = MeasureQuipWidthUnits(text);
            float iconScale = 1f;
            float iconW = IconSize;
            float gap = IconTextGap;
            float maxTextW = Mathf.Max(0.25f, MaxUsableContentWidth - iconW - gap);

            float fit = (rawTextWidth > maxTextW && rawTextWidth > 1e-4f)
                ? Mathf.Clamp(maxTextW / rawTextWidth, 0.42f, 1f)
                : 1f;

            // Gently harmonize icon size on very long sentences so icon & text stay balanced inside the pill.
            if (fit < 0.85f)
            {
                iconScale = Mathf.Lerp(1f, fit, 0.35f);
                iconW = IconSize * iconScale;
                gap = IconTextGap * iconScale;
                maxTextW = Mathf.Max(0.25f, MaxUsableContentWidth - iconW - gap);
                fit = (rawTextWidth > maxTextW && rawTextWidth > 1e-4f)
                    ? Mathf.Clamp(maxTextW / rawTextWidth, 0.40f, 1f)
                    : 1f;
            }

            float fittedTextWidth = rawTextWidth * fit;

            // Keep symmetric outer margin inside the shader's usable pill interior so icon & text can never overflow.
            float contentW = iconW + gap + fittedTextWidth;
            float requiredPillW = (contentW + PillSidePad * 2f) / UsablePillWidthRatio;
            float pillW = Mathf.Clamp(requiredPillW, MinPillWidth, MaxPillWidth);
            _currentPillWidth = pillW;

            float contentLeft = -contentW * 0.5f;
            float iconX = contentLeft + iconW * 0.5f;
            float textCenterX = contentLeft + iconW + gap + fittedTextWidth * 0.5f;
            float textCenterY = PillVisualCenterY + ComputeTextVerticalOffsetUnits(text, fit);

            if (pillRenderer != null)
            {
                pillRenderer.transform.localScale = new Vector3(pillW, PillHeight, 1f);
            }
            if (iconRenderer != null)
            {
                iconRenderer.transform.localPosition = new Vector3(iconX, PillVisualCenterY, -0.012f);
                iconRenderer.transform.localScale = new Vector3(iconW, iconW, 1f);
            }
            if (quipTextMesh != null)
            {
                quipTextMesh.anchor = TextAnchor.MiddleCenter;
                quipTextMesh.alignment = TextAlignment.Center;
                quipTextMesh.transform.localPosition = new Vector3(textCenterX, textCenterY, -0.014f);
                quipTextMesh.transform.localScale = new Vector3(fit, fit, 1f);
            }
        }

        private static float ComputeTextVerticalOffsetUnits(string text, float fit)
        {
            // Unity TextMesh MiddleCenter anchors on full line-height (including extra top/bottom leading),
            // which pushes CJK/YaHei glyphs visibly downward. Compensate proportionally to actual scale.
            float unitPerPx = 0.1f * TextCharacterSize * fit;
            if (_sharedFont == null || string.IsNullOrEmpty(text))
            {
                return TextVerticalCenterBiasPx * unitPerPx;
            }

            int effectiveFontSize = _sharedFont.dynamic ? BubbleFontSize : 0;
            int minY = int.MaxValue;
            int maxY = int.MinValue;
            bool hasGlyph = false;
            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch == ' ' || ch == '\r' || ch == '\n') continue;
                if (_sharedFont.GetCharacterInfo(ch, out CharacterInfo ci, effectiveFontSize, FontStyle.Bold))
                {
                    if (ci.minY < minY) minY = ci.minY;
                    if (ci.maxY > maxY) maxY = ci.maxY;
                    hasGlyph = true;
                }
            }

            if (!hasGlyph || _sharedFont.lineHeight <= 0)
            {
                return TextVerticalCenterBiasPx * unitPerPx;
            }

            // TextMesh places baseline at -ascent from line top and shifts Middle anchor up by lineHeight * 0.5.
            // Ink midpoint relative to MiddleCenter origin is: 0.5*lineHeight - ascent + 0.5*(minY + maxY).
            // Shifting by the negation aligns the visual glyph ink midpoint onto PillVisualCenterY.
            float lineScale = _sharedFont.fontSize > 0 ? (float)BubbleFontSize / _sharedFont.fontSize : 1f;
            float ascentPx = _sharedFont.ascent * lineScale;
            float lineHeightPx = _sharedFont.lineHeight * lineScale;
            float inkMidPx = 0.5f * lineHeightPx - ascentPx + 0.5f * (minY + maxY);
            float compensationPx = Mathf.Clamp(-inkMidPx, -12f, 18f);
            return compensationPx * unitPerPx;
        }

        private static float MeasureQuipWidthUnits(string text)
        {
            if (_sharedFont == null || string.IsNullOrEmpty(text)) return 0.4f;

            int effectiveFontSize = _sharedFont.dynamic ? BubbleFontSize : 0;
            float maxLinePx = 0f;
            float linePx = 0f;

            for (int i = 0; i < text.Length; i++)
            {
                char ch = text[i];
                if (ch == '\r') continue;
                if (ch == '\n')
                {
                    if (linePx > maxLinePx) maxLinePx = linePx;
                    linePx = 0f;
                    continue;
                }

                if (_sharedFont.GetCharacterInfo(ch, out CharacterInfo ci, effectiveFontSize, FontStyle.Bold))
                {
                    float minAdvance = ch > 127 ? BubbleFontSize * 0.92f : (ch == ' ' ? BubbleFontSize * 0.30f : BubbleFontSize * 0.42f);
                    linePx += Mathf.Max(ci.advance, minAdvance);
                }
                else
                {
                    linePx += BubbleFontSize * (ch > 127 ? 1.02f : 0.56f);
                }
            }

            if (linePx > maxLinePx) maxLinePx = linePx;
            // 1.06x safety factor accounts for bold glyph bearings & kerning overhang on dynamic OS fonts.
            return maxLinePx * 0.1f * TextCharacterSize * 1.06f;
        }

        private static Vector3 ComputeTextFitScale(string text)
        {
            float widthUnits = MeasureQuipWidthUnits(text);
            if (widthUnits <= MaxQuipLocalWidth || widthUnits <= 1e-4f) return Vector3.one;
            float fit = Mathf.Clamp(MaxQuipLocalWidth / widthUnits, 0.42f, 1f);
            return new Vector3(fit, fit, 1f);
        }

        private static Vector3 EvaluatePopScale(float t)
        {
            if (t >= 1f) return Vector3.one;

            float s;
            if (t < 0.55f)
            {
                float u = t / 0.55f;
                float ease = 1f - (1f - u) * (1f - u);
                s = Mathf.Lerp(0.24f, 1.14f, ease);
            }
            else
            {
                float u = (t - 0.55f) / 0.45f;
                float ease = u * u * (3f - 2f * u);
                s = Mathf.Lerp(1.14f, 1.0f, ease);
            }

            float wobble = Mathf.Sin(t * Mathf.PI * 2f) * (1f - t) * 0.06f;
            return new Vector3(s * (1f + wobble), s * (1f - wobble), s);
        }

        private static int _cameraFrame = -1;
        private static Camera _frameCamera;
        private static Camera ResolveCamera(Camera camOverride)
        {
            if (camOverride != null) return camOverride;

            if (Application.isPlaying && _cameraFrame == Time.frameCount && _frameCamera != null && _frameCamera.isActiveAndEnabled)
                return _frameCamera;
            Camera mainCam = Camera.main;
            _cameraFrame = Time.frameCount;
            _frameCamera = mainCam;
            if (mainCam != null) return mainCam;

            int count = Camera.GetAllCameras(CameraScratch);
            for (int i = 0; i < count; i++)
            {
                if (CameraScratch[i] != null && CameraScratch[i].enabled)
                {
                    return CameraScratch[i];
                }
            }
            return null;
        }

        // -------------------------------------------------------------------
        // Procedural 512x256 4x2 Icon Atlas SDF Rasterizer
        // -------------------------------------------------------------------

        private static void DrawTile(BubbleIcon icon, Color32[] pixels, int originX, int originY, Vector2[] dizzyPts)
        {
            const float pxAA = 2.4f / AtlasTileSize;

            for (int ly = 0; ly < AtlasTileSize; ly++)
            {
                float ny = ((ly + 0.5f) / AtlasTileSize) * 2f - 1f;
                int rowOffset = (originY + ly) * AtlasWidth + originX;

                for (int lx = 0; lx < AtlasTileSize; lx++)
                {
                    float nx = ((lx + 0.5f) / AtlasTileSize) * 2f - 1f;
                    Color c = SampleIconPixel(icon, new Vector2(nx, ny), pxAA, dizzyPts);
                    pixels[rowOffset + lx] = c;
                }
            }
        }

        private static Color SampleIconPixel(BubbleIcon icon, Vector2 p, float pxAA, Vector2[] dizzyPts)
        {
            switch (icon)
            {
                case BubbleIcon.Sparkle:   return SampleSparkle(p, pxAA);
                case BubbleIcon.Work:      return SampleWork(p, pxAA);
                case BubbleIcon.Bread:     return SampleBread(p, pxAA);
                case BubbleIcon.Sleep:     return SampleSleep(p, pxAA);
                case BubbleIcon.Pout:      return SamplePout(p, pxAA);
                case BubbleIcon.Panic:     return SamplePanic(p, pxAA);
                case BubbleIcon.Dizzy:     return SampleDizzy(p, pxAA, dizzyPts);
                case BubbleIcon.RoadBoost: return SampleRoadBoost(p, pxAA);
                default:                   return Color.clear;
            }
        }

        private static Color SampleSparkle(Vector2 p, float pxAA)
        {
            float dMain = SdStar(p, 0.58f, 4, 2.75f) - 0.035f;
            float dMiniA = SdStar(p - new Vector2(-0.50f, 0.48f), 0.21f, 4, 2.65f) - 0.02f;
            float dMiniB = SdStar(p - new Vector2(0.50f, -0.46f), 0.17f, 4, 2.65f) - 0.015f;
            float d = Mathf.Min(dMain, Mathf.Min(dMiniA, dMiniB));

            float shine = Mathf.Clamp01(0.55f + (p.y - p.x * 0.4f) * 0.55f);
            Color fill = Color.Lerp(new Color(1.00f, 0.72f, 0.16f, 1f), new Color(1.00f, 0.94f, 0.48f, 1f), shine);
            Color outline = new Color(0.50f, 0.28f, 0.10f, 1f);
            return CompositeOutlined(d, 0.045f, pxAA, fill, outline);
        }

        private static Color SampleWork(Vector2 p, float pxAA)
        {
            Vector2 rp = Rotate2D(p - new Vector2(0.02f, -0.02f), 0.72f);

            float dHandle = SdRoundBox(rp - new Vector2(0f, -0.18f), new Vector2(0.105f, 0.42f), 0.06f);
            Color woodFill = Color.Lerp(new Color(0.76f, 0.46f, 0.22f, 1f), new Color(0.92f, 0.66f, 0.36f, 1f), Mathf.Clamp01(0.5f - rp.x * 3.0f));
            Color woodOutline = new Color(0.36f, 0.20f, 0.10f, 1f);
            Color handleLayer = CompositeOutlined(dHandle, 0.04f, pxAA, woodFill, woodOutline);

            float dHead = SdRoundBox(rp - new Vector2(0f, 0.30f), new Vector2(0.38f, 0.175f), 0.085f);
            float headHighlight = SmoothStep(0.08f, 0.44f, rp.y);
            Color steelFill = Color.Lerp(new Color(0.46f, 0.68f, 0.90f, 1f), new Color(0.80f, 0.92f, 1.00f, 1f), headHighlight);
            Color steelOutline = new Color(0.20f, 0.32f, 0.50f, 1f);
            Color headLayer = CompositeOutlined(dHead, 0.042f, pxAA, steelFill, steelOutline);

            float dStar = SdStar(p - new Vector2(0.50f, -0.44f), 0.22f, 4, 2.70f) - 0.02f;
            Color starLayer = CompositeOutlined(dStar, 0.036f, pxAA, new Color(1.00f, 0.84f, 0.24f, 1f), new Color(0.48f, 0.26f, 0.10f, 1f));

            Color combined = AlphaOver(handleLayer, headLayer);
            return AlphaOver(combined, starLayer);
        }

        private static Color SampleBread(Vector2 p, float pxAA)
        {
            Vector2 q = p - new Vector2(0f, -0.03f);
            float dome = 0.06f * (1f - Mathf.Clamp01(q.x * q.x / 0.34f));
            float dLoaf = SdRoundBox(q - new Vector2(0f, dome * 0.45f), new Vector2(0.58f, 0.31f + dome * 0.45f), 0.27f);

            float topFactor = Mathf.Clamp01((q.y + 0.18f) * 1.9f);
            Color crust = Color.Lerp(new Color(0.84f, 0.50f, 0.20f, 1f), new Color(0.99f, 0.78f, 0.38f, 1f), topFactor);

            float s1 = SdSegment(q, new Vector2(-0.29f, 0.19f), new Vector2(-0.15f, 0.03f), 0.028f);
            float s2 = SdSegment(q, new Vector2(-0.04f, 0.21f), new Vector2(0.10f, 0.05f), 0.028f);
            float s3 = SdSegment(q, new Vector2(0.21f, 0.19f), new Vector2(0.35f, 0.03f), 0.028f);
            float dSlash = Mathf.Min(s1, Mathf.Min(s2, s3));

            float slashMask = 1f - SmoothStep(-pxAA, pxAA, dSlash);
            Color crumb = new Color(1.00f, 0.95f, 0.76f, 1f);
            Color fill = Color.Lerp(crust, crumb, slashMask);

            return CompositeOutlined(dLoaf, 0.046f, pxAA, fill, new Color(0.42f, 0.22f, 0.10f, 1f));
        }

        private static Color SampleSleep(Vector2 p, float pxAA)
        {
            float d1 = SdLetterZ(p, new Vector2(-0.48f, -0.42f), 0.115f, 0.044f);
            float d2 = SdLetterZ(p, new Vector2(-0.05f, -0.04f), 0.155f, 0.052f);
            float d3 = SdLetterZ(p, new Vector2(0.40f, 0.38f), 0.210f, 0.062f);
            float d = Mathf.Min(d1, Mathf.Min(d2, d3));

            float grad = Mathf.Clamp01((p.x + p.y + 1.1f) * 0.45f);
            Color fill = Color.Lerp(new Color(0.56f, 0.62f, 0.96f, 1f), new Color(0.76f, 0.80f, 1.00f, 1f), grad);
            return CompositeOutlined(d, 0.038f, pxAA, fill, new Color(0.22f, 0.22f, 0.48f, 1f));
        }

        private static Color SamplePout(Vector2 p, float pxAA)
        {
            Vector2 rp = Rotate2D(p, 0.18f);
            Vector2 q = new Vector2(Mathf.Abs(rp.x), Mathf.Abs(rp.y));

            float a1 = SdSegment(q, new Vector2(0.14f, 0.56f), new Vector2(0.16f, 0.24f), 0.068f);
            float a2 = SdSegment(q, new Vector2(0.16f, 0.24f), new Vector2(0.24f, 0.16f), 0.068f);
            float a3 = SdSegment(q, new Vector2(0.24f, 0.16f), new Vector2(0.56f, 0.14f), 0.068f);
            float d = Mathf.Min(a1, Mathf.Min(a2, a3));

            float innerShine = Mathf.Clamp01(0.5f + (rp.y - rp.x) * 0.4f);
            Color fill = Color.Lerp(new Color(0.95f, 0.30f, 0.38f, 1f), new Color(1.00f, 0.54f, 0.60f, 1f), innerShine);
            return CompositeOutlined(d, 0.042f, pxAA, fill, new Color(0.46f, 0.12f, 0.18f, 1f));
        }

        private static Color SamplePanic(Vector2 p, float pxAA)
        {
            float dBar = SdCapsuleTapered(p, new Vector2(0f, 0.56f), new Vector2(0f, -0.06f), 0.165f, 0.095f);
            float dDot = SdCircle(p, new Vector2(0f, -0.45f), 0.145f);
            float dSparkL = SdSegment(p, new Vector2(-0.54f, 0.48f), new Vector2(-0.36f, 0.34f), 0.045f);
            float dSparkR = SdSegment(p, new Vector2(0.54f, 0.48f), new Vector2(0.36f, 0.34f), 0.045f);

            float d = Mathf.Min(Mathf.Min(dBar, dDot), Mathf.Min(dSparkL, dSparkR));
            float grad = Mathf.Clamp01((p.y + 0.6f) * 0.8f);
            Color fill = Color.Lerp(new Color(0.94f, 0.24f, 0.22f, 1f), new Color(1.00f, 0.58f, 0.32f, 1f), grad);
            return CompositeOutlined(d, 0.044f, pxAA, fill, new Color(0.44f, 0.12f, 0.10f, 1f));
        }

        private static Color SampleDizzy(Vector2 p, float pxAA, Vector2[] dizzyPts)
        {
            if (p.sqrMagnitude > 0.72f * 0.72f)
            {
                return new Color(0.26f, 0.18f, 0.48f, 0f);
            }

            float minDist = float.MaxValue;
            for (int i = 0; i < dizzyPts.Length - 1; i++)
            {
                float seg = SdSegment(p, dizzyPts[i], dizzyPts[i + 1], 0.074f);
                if (seg < minDist) minDist = seg;
            }

            float grad = Mathf.Clamp01(0.5f + p.y * 0.7f);
            Color fill = Color.Lerp(new Color(0.58f, 0.44f, 0.94f, 1f), new Color(0.78f, 0.68f, 1.00f, 1f), grad);
            return CompositeOutlined(minDist, 0.040f, pxAA, fill, new Color(0.26f, 0.18f, 0.48f, 1f));
        }

        private static Color SampleRoadBoost(Vector2 p, float pxAA)
        {
            float lTop = SdSegment(p, new Vector2(-0.46f, 0.40f), new Vector2(-0.06f, 0f), 0.10f);
            float lBot = SdSegment(p, new Vector2(-0.46f, -0.40f), new Vector2(-0.06f, 0f), 0.10f);
            float dLeft = Mathf.Min(lTop, lBot);

            float rTop = SdSegment(p, new Vector2(0.08f, 0.40f), new Vector2(0.48f, 0f), 0.10f);
            float rBot = SdSegment(p, new Vector2(0.08f, -0.40f), new Vector2(0.48f, 0f), 0.10f);
            float dRight = Mathf.Min(rTop, rBot);

            Color outline = new Color(0.12f, 0.36f, 0.24f, 1f);
            Color leftLayer = CompositeOutlined(dLeft, 0.042f, pxAA, new Color(0.38f, 0.88f, 0.56f, 1f), outline);
            Color rightLayer = CompositeOutlined(dRight, 0.042f, pxAA, new Color(0.18f, 0.80f, 0.68f, 1f), outline);
            return AlphaOver(leftLayer, rightLayer);
        }

        private static Vector2[] BuildDizzySpiralPoints()
        {
            const int count = 44;
            const float maxTheta = 4.15f * Mathf.PI;
            var pts = new Vector2[count];

            for (int i = 0; i < count; i++)
            {
                float t = (i / (float)(count - 1)) * maxTheta;
                float r = 0.59f * (t / maxTheta);
                pts[i] = new Vector2(Mathf.Cos(t) * r, Mathf.Sin(t) * r);
            }
            return pts;
        }

        private static Color CompositeOutlined(float d, float outlineWidth, float pxAA, Color fillColor, Color outlineColor)
        {
            float outerAlpha = 1f - SmoothStep(outlineWidth - pxAA, outlineWidth + pxAA, d);
            float innerBlend = 1f - SmoothStep(-pxAA, pxAA, d);
            Color rgb = Color.Lerp(outlineColor, fillColor, innerBlend);
            return new Color(rgb.r, rgb.g, rgb.b, outerAlpha);
        }

        private static Color AlphaOver(Color dst, Color src)
        {
            float outA = src.a + dst.a * (1f - src.a);
            if (outA <= 1e-4f)
            {
                return new Color(src.r, src.g, src.b, 0f);
            }
            float inv = 1f / outA;
            return new Color(
                (src.r * src.a + dst.r * dst.a * (1f - src.a)) * inv,
                (src.g * src.a + dst.g * dst.a * (1f - src.a)) * inv,
                (src.b * src.a + dst.b * dst.a * (1f - src.a)) * inv,
                outA);
        }

        private static float SmoothStep(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / Mathf.Max(1e-5f, edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        private static Vector2 Rotate2D(Vector2 p, float radians)
        {
            float c = Mathf.Cos(radians);
            float s = Mathf.Sin(radians);
            return new Vector2(c * p.x - s * p.y, s * p.x + c * p.y);
        }

        private static float SdCircle(Vector2 p, Vector2 center, float radius)
        {
            return (p - center).magnitude - radius;
        }

        private static float SdSegment(Vector2 p, Vector2 a, Vector2 b, float radius)
        {
            return SdCapsuleTapered(p, a, b, radius, radius);
        }

        private static float SdCapsuleTapered(Vector2 p, Vector2 a, Vector2 b, float rA, float rB)
        {
            Vector2 pa = p - a;
            Vector2 ba = b - a;
            float denom = Vector2.Dot(ba, ba);
            float h = denom > 1e-6f ? Mathf.Clamp01(Vector2.Dot(pa, ba) / denom) : 0f;
            float r = Mathf.Lerp(rA, rB, h);
            return (pa - ba * h).magnitude - r;
        }

        private static float SdRoundBox(Vector2 p, Vector2 halfSize, float radius)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - halfSize + new Vector2(radius, radius);
            Vector2 maxQ = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f));
            return maxQ.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }

        private static float SdStar(Vector2 p, float r, int n, float m)
        {
            float an = Mathf.PI / n;
            float en = Mathf.PI / m;
            Vector2 acs = new Vector2(Mathf.Cos(an), Mathf.Sin(an));
            Vector2 ecs = new Vector2(Mathf.Cos(en), Mathf.Sin(en));

            float bn = Mathf.Atan2(p.x, p.y) % (2f * an);
            if (bn < 0f) bn += 2f * an;
            bn -= an;

            Vector2 q = new Vector2(Mathf.Cos(bn), Mathf.Abs(Mathf.Sin(bn))) * p.magnitude;
            q -= r * acs;
            q += ecs * Mathf.Clamp(-Vector2.Dot(q, ecs), 0f, r * acs.y / ecs.y);
            return q.magnitude * Mathf.Sign(q.x);
        }

        private static float SdLetterZ(Vector2 p, Vector2 center, float halfSize, float thickness)
        {
            Vector2 q = p - center;
            Vector2 tl = new Vector2(-halfSize, halfSize);
            Vector2 tr = new Vector2(halfSize, halfSize);
            Vector2 bl = new Vector2(-halfSize, -halfSize);
            Vector2 br = new Vector2(halfSize, -halfSize);

            float dTop = SdSegment(q, tl, tr, thickness);
            float dDiag = SdSegment(q, tr, bl, thickness);
            float dBot = SdSegment(q, bl, br, thickness);
            return Mathf.Min(dTop, Mathf.Min(dDiag, dBot));
        }
    }
}
