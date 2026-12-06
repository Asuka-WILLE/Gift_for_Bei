using UnityEngine;

namespace TuanTuanTown.Character
{
    /// <summary>
    /// Controls the 4x2 Kaomoji expression atlas (zero-allocation MaterialPropertyBlock UV offset)
    /// and synchronized Q-bounce BlendShapes (Squash, Stretch, CheekPuff) on 长草颜团子 (Tuanzi).
    /// Supports both Unity URP (_BaseMap_ST) and Built-in RP (_MainTex_ST) for 100+ character batching.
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

        [Header("Renderers (Auto-found if left empty)")]
        [SerializeField] private SkinnedMeshRenderer bodyRenderer;
        [SerializeField] private SkinnedMeshRenderer faceDecalRenderer;

        [Header("Expression Atlas (4x2)")]
        [SerializeField] private TuanziExpression currentExpression = TuanziExpression.Default;
        [SerializeField] private bool autoCheekPuffOnPout = true;

        [Header("Body Tint (Optional Variant Differentiation)")]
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
        private MaterialPropertyBlock _bodyMpb;

        private int _bodySquashIdx = -1;
        private int _bodyStretchIdx = -1;
        private int _bodyPuffIdx = -1;
        private int _faceSquashIdx = -1;
        private int _faceStretchIdx = -1;
        private int _facePuffIdx = -1;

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

        private void AutoBindRenderers()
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

        /// <summary>Switch facial expression cleanly at runtime.</summary>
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

        /// <summary>Tint the white base body (e.g., to distinguish job roles or "唐唐/笨笨/团团" variants).</summary>
        public void SetBodyTint(Color color)
        {
            bodyTint = color;
            ApplyBodyTint();
        }

        /// <summary>Set Q-bounce Squash/Stretch/CheekPuff weights (0..100), synchronized on Body & Face.</summary>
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

            // Base FaceDecal mesh UVs are already mapped to tile (0, 0): U in [0..0.25], V in [0.5..1.0].
            // Therefore ST scale stays (1, 1) and offset shifts by (+col * 0.25, -row * 0.5).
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
            float effectivePuff = (autoCheekPuffOnPout && currentExpression == TuanziExpression.Pout && cheekPuff <= 0.01f)
                ? 100f : cheekPuff;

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
