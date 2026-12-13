using System.Collections.Generic;
using TuanTuanTown.TuanziAI;
using UnityEngine;

namespace TuanTuanTown.Sandbox.S10
{
    // R holds pressure, G holds expanding waves. One camera-local field shared by the terrain, roads and blades.
    internal sealed class ResidentFootfalls
    {
        private static readonly int Map = Shader.PropertyToID("_TTT_Footfall");
        private static readonly int Rect = Shader.PropertyToID("_TTT_FootRect");
        private const int Size = 512;
        private struct Stride
        {
            public TuanziAIController Actor;
            public Vector3 Anchor;
            public bool Left;
        }

        private struct Print
        {
            public Vector3 Center;
            public float Time;
        }

        private Stride[] _strides = new Stride[128];
        private readonly Print[] _steps = new Print[512];
        private int _next, _count;
        private readonly byte[] _pixels = new byte[Size * Size * 2];
        private readonly Texture2D _texture = new Texture2D(Size, Size, TextureFormat.RG16, false, true)
        {
            name = "Resident footfall mask", hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp
        };

        public void Draw(IReadOnlyList<TuanziAIController> actors, UnityEngine.Camera camera)
        {
            Vector3 forward = camera.transform.forward;
            float distance = camera.transform.position.y / Mathf.Max(.18f, -forward.y);
            Vector3 center = camera.transform.position + forward * distance;
            float width = Mathf.Clamp(distance*1.86f, 26f, 96f);
            float scale = Size / width;
            float left = Mathf.Floor(center.x*scale-Size*.5f)/scale;
            float bottom = Mathf.Floor(center.z*scale-Size*.5f)/scale;
            System.Array.Clear(_pixels, 0, _pixels.Length);
            if (_strides.Length < actors.Count) System.Array.Resize(ref _strides, actors.Count*2);
            float now = Time.time;
            for (int i = 0; i < actors.Count; i++)
            {
                var actor = actors[i];
                if (!actor || !actor.gameObject.activeInHierarchy) continue;
                Vector3 p = actor.transform.position;
                ref Stride stride = ref _strides[i];
                var move = p - stride.Anchor;
                move.y = 0;
                // Reset at spawns, teleports and grabs. Place alternating feet at distance intervals,
                // so a paused town and a stationary worker never generate extra steps.
                if (stride.Actor != actor || p.y > .32f || move.sqrMagnitude > 1f)
                    stride = new Stride { Actor = actor, Anchor = p };
                else if (move.sqrMagnitude > .12f)
                {
                    var dir = move.normalized;
                    var across = new Vector3(dir.z, 0, -dir.x);
                    var centerStep = p - dir*.18f + across*(stride.Left ? .105f : -.105f);
                    _steps[_next] = new Print { Center = centerStep, Time = now };
                    _next = (_next + 1) % _steps.Length;
                    _count = Mathf.Min(_count+1, _steps.Length);
                    stride.Left = !stride.Left;
                    stride.Anchor = p;
                }
                float elevation = Mathf.Max(0, p.y-.12f);
                float strength = 1f / (1f + elevation*2.6f);
                float r = (.54f + Mathf.Min(elevation*.18f,.38f))*scale;
                float cx = (p.x-left)*scale-.5f, cy = (p.z-bottom)*scale-.5f;
                int x0 = Mathf.Max(0, Mathf.FloorToInt(cx-r)), x1 = Mathf.Min(Size-1, Mathf.CeilToInt(cx+r));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(cy-r)), y1 = Mathf.Min(Size-1, Mathf.CeilToInt(cy+r));
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x-cx)/r, dy = (y-cy)/r;
                    float falloff = Mathf.Max(0f, 1f - dx*dx - dy*dy);
                    int k = (y * Size + x)*2;
                    _pixels[k] = (byte)Mathf.Max(_pixels[k], 255f*strength*falloff*falloff);
                }
            }
            for (int i = 0; i < _count; i++)
            {
                Print print = _steps[(_next-1-i+_steps.Length) % _steps.Length];
                float age = (now-print.Time)/.78f;
                if (age >= 1f) { _count = i; break; }
                float cx = (print.Center.x-left)*scale-.5f, cy = (print.Center.z-bottom)*scale-.5f;
                float radius = .12f + .39f * age;
                float range = Mathf.Max(.26f,radius+.09f)*scale;
                int x0 = Mathf.Max(0, Mathf.FloorToInt(cx-range)), x1 = Mathf.Min(Size-1, Mathf.CeilToInt(cx+range));
                int y0 = Mathf.Max(0, Mathf.FloorToInt(cy-range)), y1 = Mathf.Min(Size-1, Mathf.CeilToInt(cy+range));
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x-cx)/scale, dy = (y-cy)/scale;
                    float dist = Mathf.Sqrt(dx*dx+dy*dy);
                    int k = (y*Size+x)*2;
                    float wave = Mathf.Max(0, 1f-Mathf.Abs(dist-radius)*15f);
                    float pressure = Mathf.Max(0, 1f-dist*4.4f);
                    _pixels[k] = (byte)Mathf.Max(_pixels[k], pressure*(1f-age)*142f);
                    _pixels[k+1] = (byte)Mathf.Max(_pixels[k+1], wave*(1f-age)*255f);
                }
            }
            _texture.LoadRawTextureData(_pixels);
            _texture.Apply(false, false);
            Shader.SetGlobalTexture(Map, _texture);
            Shader.SetGlobalVector(Rect, new Vector4(left, bottom, 1f/width, 1f/width));
        }

        public void Release()
        {
            if (Shader.GetGlobalTexture(Map) == _texture)
            {
                Shader.SetGlobalTexture(Map, null);
                Shader.SetGlobalVector(Rect, Vector4.zero);
            }
            if (Application.isPlaying) Object.Destroy(_texture);
            else Object.DestroyImmediate(_texture);
        }
    }
}
