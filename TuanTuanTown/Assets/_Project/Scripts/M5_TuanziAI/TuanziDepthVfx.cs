using System.Collections.Generic;
using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.TuanziAI
{
    /// <summary>
    /// Lightweight zero-GC pooled floating 3D icon/particle VFX for gameplay depth events:
    /// Heart (social/wave), Note (music/milk tea), CoffeeZap (cafe wake-up), SteamBubble (onsen drop),
    /// Confetti (stacking/rescue/volley combo), CheerRing (first-person station boost).
    /// Uses pure URP/Unlit shared material + procedural textures so ZERO pink shaders and ZERO leaks.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TuanziDepthVfx : MonoBehaviour
    {
        private sealed class FloatingPuff
        {
            public GameObject Go;
            public Renderer Rend;
            public Vector3 Vel;
            public float Life;
            public float MaxLife;
            public float StartScale;
            public bool Billboard;
        }

        private static TuanziDepthVfx _instance;
        private readonly List<FloatingPuff> _active = new List<FloatingPuff>(64);
        private readonly Queue<FloatingPuff> _pool = new Queue<FloatingPuff>(64);
        private Material _sharedMat;
        private Texture2D _heartTex;
        private Texture2D _circleTex;
        private Texture2D _starTex;
        private bool _subscribed;

        public int ActivePuffCount => _active.Count;

        public static TuanziDepthVfx EnsureInstance()
        {
            if (_instance != null) return _instance;
            var go = new GameObject("_TuanziDepthVfxPool");
            _instance = go.AddComponent<TuanziDepthVfx>();
            return _instance;
        }

        private void Awake()
        {
            if (_instance == null) _instance = this;
            EnsureAssets();
        }

        private void OnEnable()
        {
            if (!_subscribed)
            {
                _subscribed = true;
                EventBus.Subscribe<TownSpecialPlayVfxEvent>(OnVfxEvent);
            }
        }

        private void OnDisable()
        {
            if (_subscribed)
            {
                _subscribed = false;
                EventBus.Unsubscribe<TownSpecialPlayVfxEvent>(OnVfxEvent);
            }
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            if (_sharedMat != null) DestroySafe(_sharedMat);
            if (_heartTex != null) DestroySafe(_heartTex);
            if (_circleTex != null) DestroySafe(_circleTex);
            if (_starTex != null) DestroySafe(_starTex);
        }

        private void OnVfxEvent(TownSpecialPlayVfxEvent evt)
        {
            SpawnBurst(evt.VfxKind, evt.WorldPos, evt.Count);
        }

        public void SpawnBurst(string kind, Vector3 worldPos, int count = 8)
        {
            EnsureAssets();
            int n = Mathf.Clamp(count, 1, 20);
            for (int i = 0; i < n; i++)
            {
                var p = AcquirePuff();
                float angle = (i / (float)n) * Mathf.PI * 2f + Random.Range(-0.2f, 0.2f);
                Color col;
                Texture2D tex = _circleTex;
                float scale = 0.24f;
                Vector3 vel;
                float life = 1.15f;

                switch (kind)
                {
                    case "Heart":
                        tex = _heartTex;
                        col = Color.Lerp(new Color(1f, 0.42f, 0.62f, 0.96f), new Color(1f, 0.65f, 0.78f, 0.96f), Random.value);
                        vel = new Vector3(Mathf.Cos(angle) * 0.65f, Random.Range(1.2f, 2.1f), Mathf.Sin(angle) * 0.65f);
                        scale = Random.Range(0.28f, 0.42f);
                        life = 1.35f;
                        break;
                    case "Note":
                        tex = _starTex;
                        col = Color.Lerp(new Color(0.45f, 0.85f, 0.95f, 0.95f), new Color(1f, 0.85f, 0.35f, 0.95f), Random.value);
                        vel = new Vector3(Mathf.Cos(angle) * 0.75f, Random.Range(1.0f, 1.8f), Mathf.Sin(angle) * 0.75f);
                        scale = Random.Range(0.22f, 0.34f);
                        life = 1.25f;
                        break;
                    case "CoffeeZap":
                        tex = _starTex;
                        col = Color.Lerp(new Color(1f, 0.86f, 0.18f, 1f), new Color(1f, 0.56f, 0.12f, 1f), Random.value);
                        vel = new Vector3(Mathf.Cos(angle) * 2.1f, Random.Range(1.6f, 3.0f), Mathf.Sin(angle) * 2.1f);
                        scale = Random.Range(0.26f, 0.42f);
                        life = 0.85f;
                        break;
                    case "SteamBubble":
                        tex = _circleTex;
                        col = Color.Lerp(new Color(0.86f, 0.97f, 1f, 0.80f), new Color(0.65f, 0.90f, 0.98f, 0.72f), Random.value);
                        vel = new Vector3(Mathf.Cos(angle) * 0.55f, Random.Range(1.3f, 2.3f), Mathf.Sin(angle) * 0.55f);
                        scale = Random.Range(0.28f, 0.52f);
                        life = 1.45f;
                        break;
                    case "CheerRing":
                        tex = _starTex;
                        col = new Color(1f, 0.88f, 0.36f, 0.95f);
                        vel = new Vector3(Mathf.Cos(angle) * 1.9f, Random.Range(0.8f, 1.8f), Mathf.Sin(angle) * 1.9f);
                        scale = Random.Range(0.26f, 0.38f);
                        life = 1.0f;
                        break;
                    default: // Confetti / Rescue
                        tex = _starTex;
                        col = Color.HSVToRGB(Random.value, 0.65f, 1f);
                        vel = new Vector3(Mathf.Cos(angle) * Random.Range(1.4f, 3.1f), Random.Range(2.4f, 4.4f), Mathf.Sin(angle) * Random.Range(1.4f, 3.1f));
                        scale = Random.Range(0.22f, 0.38f);
                        life = 1.55f;
                        break;
                }

                p.Go.transform.position = worldPos + Vector3.up * (0.6f + Random.Range(0f, 0.5f));
                p.Go.transform.localScale = Vector3.one * scale;
                p.Vel = vel;
                p.Life = life;
                p.MaxLife = life;
                p.StartScale = scale;
                p.Billboard = true;
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_BaseColor", col);
                mpb.SetTexture("_BaseMap", tex);
                p.Rend.SetPropertyBlock(mpb);
                p.Go.SetActive(true);
                _active.Add(p);
            }
        }

        private void Update()
        {
            Step(Time.unscaledDeltaTime);
        }

        public void Step(float dt)
        {
            if (dt <= 0f || _active.Count == 0) return;
            Camera cam = Camera.main;
            Quaternion billRot = cam != null ? cam.transform.rotation : Quaternion.identity;

            for (int i = _active.Count - 1; i >= 0; i--)
            {
                var p = _active[i];
                p.Life -= dt;
                if (p.Life <= 0f || p.Go == null)
                {
                    if (p.Go != null) p.Go.SetActive(false);
                    _active.RemoveAt(i);
                    _pool.Enqueue(p);
                    continue;
                }

                float norm = p.Life / Mathf.Max(0.01f, p.MaxLife);
                p.Go.transform.position += p.Vel * dt;
                p.Vel.y -= 1.8f * dt;
                p.Go.transform.localScale = Vector3.one * (p.StartScale * Mathf.Clamp01(norm * 1.4f));
                if (p.Billboard) p.Go.transform.rotation = billRot;
            }
        }

        private FloatingPuff AcquirePuff()
        {
            if (_pool.Count > 0) return _pool.Dequeue();
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            go.name = "_DepthVfxQuad";
            go.transform.SetParent(transform, false);
            var col = go.GetComponent<Collider>();
            if (col != null) DestroySafe(col);
            var rend = go.GetComponent<Renderer>();
            rend.sharedMaterial = _sharedMat;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            return new FloatingPuff { Go = go, Rend = rend };
        }

        private void EnsureAssets()
        {
            if (_sharedMat != null) return;
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            _sharedMat = new Material(sh) { hideFlags = HideFlags.DontSave };
            _sharedMat.SetFloat("_Surface", 1f);
            _sharedMat.SetFloat("_Blend", 0f);
            _sharedMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _sharedMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _sharedMat.SetInt("_ZWrite", 0);
            _sharedMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _sharedMat.renderQueue = 3200;

            _circleTex = MakeCircleTex(32);
            _heartTex = MakeHeartTex(32);
            _starTex = MakeStarTex(32);
        }

        private static Texture2D MakeCircleTex(int sz)
        {
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
            float c = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c;
                    float a = Mathf.Clamp01(1f - d * d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeHeartTex(int sz)
        {
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    float u = (x / (float)(sz - 1) - 0.5f) * 2.5f;
                    float v = (y / (float)(sz - 1) - 0.42f) * 2.5f;
                    float eq = Mathf.Pow(u * u + v * v - 1f, 3f) - u * u * v * v * v;
                    float a = eq <= 0f ? 1f : Mathf.Clamp01(1f - eq * 6f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            return tex;
        }

        private static Texture2D MakeStarTex(int sz)
        {
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
            float c = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
                for (int x = 0; x < sz; x++)
                {
                    float u = Mathf.Abs(x - c) / c;
                    float v = Mathf.Abs(y - c) / c;
                    float d = Mathf.Pow(u, 0.7f) + Mathf.Pow(v, 0.7f);
                    float a = Mathf.Clamp01(1.1f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply();
            return tex;
        }

        private static void DestroySafe(Object o)
        {
            if (o == null) return;
            if (Application.isPlaying) Destroy(o);
            else DestroyImmediate(o);
        }
    }
}
