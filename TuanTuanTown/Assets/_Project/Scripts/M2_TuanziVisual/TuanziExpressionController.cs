using UnityEngine;

namespace TuanTuanTown.TuanziVisual
{
    /// <summary>
    /// Controls the 4x2 Kaomoji expression atlas (zero-allocation MaterialPropertyBlock UV offset),
    /// candy pastel body tinting, and synchronized Q-bounce BlendShapes (Squash, Stretch, CheekPuff)
    /// on 长草颜团子 (Tuanzi v1.3). Supports URP (_BaseMap_ST / _BaseColor) for 100+ character performance.
    /// </summary>
    [ExecuteAlways]
    public class TuanziExpressionController : MonoBehaviour
    {
        public enum TuanziExpression
        {
            Default = 0,       // 呆萌默认 (•‿•)
            Happy = 1,         // 开心弯眼 (^‿^)
            GrabbedPanic = 2,  // 被抓惊恐 (⊙口⊙)
            Dizzy = 3,         // 甩飞晕眩 (@_@)
            Cry = 4,           // 委屈含泪 (T_T)
            Work = 5,          // 认真干活 (•̀ᴗ•́)
            SlackSleep = 6,    // 摸鱼流口水 (－ω－)
            Pout = 7           // 鼓腮傲娇 (•̆₃•̆)
        }

        public enum CandyTintPreset
        {
            MilkyWhite = 0,    // 经典奶白（原版长草颜团子）
            SakuraPink = 1,    // 淡樱花粉
            ButterCream = 2,   // 暖奶油黄
            MintCandy = 3,     // 淡薄荷糖
            SkyBaby = 4,       // 宝宝晴空蓝
            LavenderMochi = 5  // 芋泥淡紫
        }

        [Header("Renderers (Auto-found if left empty)")]
        [SerializeField] private SkinnedMeshRenderer bodyRenderer;
        [SerializeField] private SkinnedMeshRenderer faceDecalRenderer;

        [Header("Expression Atlas (4x2)")]
        [SerializeField] private TuanziExpression currentExpression = TuanziExpression.Default;
        [SerializeField] private bool autoCheekPuffOnPout = true;

        [Header("Body Tint (Optional Soft Pastel Variant)")]
        [SerializeField] private Color bodyTint = Color.white;

        [Header("Synchronized Q-Bounce BlendShapes (0 - 100)")]
        [Range(0f, 100f)] [SerializeField] private float squash = 0f;
        [Range(0f, 100f)] [SerializeField] private float stretch = 0f;
        [Range(0f, 100f)] [SerializeField] private float cheekPuff = 0f;

        private const int AtlasColumns = 4;
        private const int AtlasRows = 2;

        private static readonly int BaseMapSTId = Shader.PropertyToID("_BaseMap_ST");
        private static readonly int MainTexSTId = Shader.PropertyToID("_MainTex_ST");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private MaterialPropertyBlock _faceMpb;
        private SkinnedMeshRenderer _sproutRenderer;
        private int _sproutSquashIdx = -1, _sproutStretchIdx = -1;
        private MaterialPropertyBlock _bodyMpb;

        private int _bodySquashIdx = -1;
        private int _bodyStretchIdx = -1;
        private int _bodyPuffIdx = -1;
        private int _faceSquashIdx = -1;
        private int _faceStretchIdx = -1;
        private int _facePuffIdx = -1;

        public TuanziExpression CurrentExpression => currentExpression;
        public Color BodyTint => bodyTint;
        public float Squash => squash;
        public float Stretch => stretch;
        public float CheekPuff => cheekPuff;
        public SkinnedMeshRenderer BodyRenderer => bodyRenderer;
        public SkinnedMeshRenderer FaceDecalRenderer => faceDecalRenderer;

        public static Color GetPresetColor(CandyTintPreset preset)
        {
            switch (preset)
            {
                case CandyTintPreset.SakuraPink:    return new Color(1.00f, 0.91f, 0.93f, 1f);
                case CandyTintPreset.ButterCream:   return new Color(1.00f, 0.97f, 0.87f, 1f);
                case CandyTintPreset.MintCandy:     return new Color(0.90f, 0.99f, 0.94f, 1f);
                case CandyTintPreset.SkyBaby:       return new Color(0.90f, 0.96f, 1.00f, 1f);
                case CandyTintPreset.LavenderMochi: return new Color(0.95f, 0.91f, 1.00f, 1f);
                case CandyTintPreset.MilkyWhite:
                default:                            return Color.white;
            }
        }

        private void Awake()
        {
            AutoBindRenderers();
            CacheBlendShapeIndices();
            ApplyAll();
        }

        private void OnValidate()
        {
            AutoBindRenderers();
            CacheBlendShapeIndices();
            ApplyAll();
        }

        public void AutoBindRenderers()
        {
            if (bodyRenderer != null && faceDecalRenderer != null) return;
            var renderers = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var smr in renderers)
            {
                if (bodyRenderer == null && smr.name.Contains("Body"))
                    bodyRenderer = smr;
                else if (faceDecalRenderer == null && smr.name.Contains("Face"))
                    faceDecalRenderer = smr;
            }
        }

        private void CacheBlendShapeIndices()
        {
            _sproutRenderer = GetComponent<TuanziSocketRig>()?.DefaultSproutRenderer as SkinnedMeshRenderer;
            var sprout = _sproutRenderer != null ? _sproutRenderer.sharedMesh : null;
            _sproutSquashIdx = sprout != null ? sprout.GetBlendShapeIndex("Squash") : -1;
            _sproutStretchIdx = sprout != null ? sprout.GetBlendShapeIndex("Stretch") : -1;

            if (bodyRenderer != null && bodyRenderer.sharedMesh != null)
            {
                var m = bodyRenderer.sharedMesh;
                _bodySquashIdx = m.GetBlendShapeIndex("Squash");
                _bodyStretchIdx = m.GetBlendShapeIndex("Stretch");
                _bodyPuffIdx = m.GetBlendShapeIndex("CheekPuff");
            }

            if (faceDecalRenderer != null && faceDecalRenderer.sharedMesh != null)
            {
                var m = faceDecalRenderer.sharedMesh;
                _faceSquashIdx = m.GetBlendShapeIndex("Squash");
                _faceStretchIdx = m.GetBlendShapeIndex("Stretch");
                _facePuffIdx = m.GetBlendShapeIndex("CheekPuff");
            }
        }

        public void SetExpression(TuanziExpression expression)
        {
            currentExpression = expression;
            ApplyExpression();
            if (autoCheekPuffOnPout)
            {
                cheekPuff = (expression == TuanziExpression.Pout) ? 100f : 0f;
                ApplyBlendShapes();
            }
        }

        public void SetBodyTint(Color color)
        {
            bodyTint = color;
            ApplyBodyTint();
        }

        public void SetCandyTintPreset(CandyTintPreset preset)
        {
            SetBodyTint(GetPresetColor(preset));
        }

        public void SetDeform(float squashWeight, float stretchWeight, float cheekPuffWeight = -1f)
        {
            squash = Mathf.Clamp(squashWeight, 0f, 100f);
            stretch = Mathf.Clamp(stretchWeight, 0f, 100f);
            if (cheekPuffWeight >= 0f)
                cheekPuff = Mathf.Clamp(cheekPuffWeight, 0f, 100f);
            ApplyBlendShapes();
        }

        public void ApplyAll()
        {
            AutoBindRenderers();
            CacheBlendShapeIndices();
            ApplyExpression();
            ApplyBodyTint();
            ApplyBlendShapes();
        }

        private void ApplyExpression()
        {
            if (faceDecalRenderer == null) return;
            _faceMpb ??= new MaterialPropertyBlock();

            int idx = (int)currentExpression;
            int col = idx % AtlasColumns;
            int row = idx / AtlasColumns;

            // Base FaceDecal mesh UVs are mapped to tile (0, 0): U in [0..0.25], V in [0.5..1.0].
            // ST scale stays (1, 1) and offset shifts by (+col * 0.25, -row * 0.5).
            Vector4 st = new Vector4(1f, 1f, col * (1f / AtlasColumns), -row * (1f / AtlasRows));

            faceDecalRenderer.GetPropertyBlock(_faceMpb);
            _faceMpb.SetVector(BaseMapSTId, st);
            _faceMpb.SetVector(MainTexSTId, st);
            faceDecalRenderer.SetPropertyBlock(_faceMpb);
        }

        private void ApplyBodyTint()
        {
            if (bodyRenderer == null) return;
            _bodyMpb ??= new MaterialPropertyBlock();
            bodyRenderer.GetPropertyBlock(_bodyMpb);
            _bodyMpb.SetColor(BaseColorId, bodyTint);
            _bodyMpb.SetColor(ColorId, bodyTint);
            bodyRenderer.SetPropertyBlock(_bodyMpb);
        }

        private void ApplyBlendShapes()
        {
            if (_sproutRenderer != null)
            {
                if (_sproutSquashIdx >= 0) _sproutRenderer.SetBlendShapeWeight(_sproutSquashIdx, squash);
                if (_sproutStretchIdx >= 0) _sproutRenderer.SetBlendShapeWeight(_sproutStretchIdx, stretch);
            }

            float effectivePuff = (autoCheekPuffOnPout && currentExpression == TuanziExpression.Pout && cheekPuff <= 0.01f)
                ? 100f
                : cheekPuff;

            if (bodyRenderer != null)
            {
                if (_bodySquashIdx >= 0) bodyRenderer.SetBlendShapeWeight(_bodySquashIdx, squash);
                if (_bodyStretchIdx >= 0) bodyRenderer.SetBlendShapeWeight(_bodyStretchIdx, stretch);
                if (_bodyPuffIdx >= 0) bodyRenderer.SetBlendShapeWeight(_bodyPuffIdx, effectivePuff);
            }

            if (faceDecalRenderer != null)
            {
                if (_faceSquashIdx >= 0) faceDecalRenderer.SetBlendShapeWeight(_faceSquashIdx, squash);
                if (_faceStretchIdx >= 0) faceDecalRenderer.SetBlendShapeWeight(_faceStretchIdx, stretch);
                if (_facePuffIdx >= 0) faceDecalRenderer.SetBlendShapeWeight(_facePuffIdx, effectivePuff);
            }
        }
    }
}
