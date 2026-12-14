using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    // One layout mask for the town, updated with the scatter cache. No decals per placed object.
    internal sealed class FoundationMap
    {
        private static readonly int Map = Shader.PropertyToID("_TTT_Foundations");
        private static readonly int Rect = Shader.PropertyToID("_TTT_FoundationRect");
        private Texture2D _map;
        private Color32[] _pixels;
        private Vector3 _origin;
        private float _scale;
        private int _size;

        public void Rebuild(GridBuildingController town)
        {
            var grid = town.Grid;
            _origin = grid.Origin;
            float width = Mathf.Max(grid.PrimaryWidth, grid.PrimaryHeight) * GridConstants.PrimaryCellSize;
            int size = Mathf.Clamp(Mathf.NextPowerOfTwo(Mathf.CeilToInt(width * 8)), 256, 2048);
            if (!_map || size != _size)
            {
                Release();
                _size = size;
                _map = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
                {
                    name = "Town foundation contact, verge and lamplight", hideFlags = HideFlags.DontSave,
                    wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear
                };
                _pixels = new Color32[size * size];
            }
            else System.Array.Clear(_pixels, 0, _pixels.Length);
            _scale = size / width;
            foreach (var b in town.GetAllBuildings())
            {
                if (!b || b.IsHiddenForRelocation) continue;
                Vector3 half = b.WorldFootprintSize * .5f;
                Stamp(b.WorldCenter, half.x * .68f, half.z * .68f, 1.24f, .8f, .65f);
                Stamp(b.EntranceWorldPosition, .38f, .38f, .74f, .2f, 1f);
                if (b.IsConstructed) Stamp(b.EntranceWorldPosition, 0, 0, 2.25f, 0, 0, .7f);
            }
            foreach (var d in town.GetAllDecorations())
            {
                if (!d) continue;
                Vector2Int dims = d.RotatedSubSize;
                bool lamp = d.Definition && d.Definition.decorId != null && d.Definition.decorId.StartsWith("E_Lamp_", System.StringComparison.Ordinal);
                Stamp(d.transform.position, lamp ? .14f : dims.x*.4f, lamp ? .14f : dims.y*.4f, .42f, .95f, .68f);
                if (lamp) Stamp(d.transform.position, 0, 0, 2.65f, 0, 0, 1f);
            }
            foreach (var r in town.GetAllRoads())
            {
                if (!r) continue;
                var center = r.transform.position;
                if (r.Style && r.Style.styleId == "SteppingStone")
                {
                    // The stone road has no continuous bed. Follow its central stones and
                    // the connected arms from build_pack1_roads_v2 instead of shading a square.
                    Stamp(center, .24f, .24f, .47f, .9f, .74f);
                    var rotation = Quaternion.Euler(0,r.CurrentYawDegrees,0);
                    Stamp(center + rotation*new Vector3(-.44f,0,.32f), .1f,.1f,.39f,.76f,.59f);
                    Stamp(center + rotation*new Vector3(.42f,0,-.30f), .1f,.1f,.38f,.76f,.59f);
                    var mask = town.ComputeNeighborMask(r.PrimaryCell);
                    if (mask == RoadNeighborMask.None) mask = RoadNeighborMask.South;
                    for (int i = 0; i < 4; i++)
                    {
                        if (((int)mask & (1<<i)) == 0) continue;
                        var arm = Quaternion.Euler(0,90*i,0);
                        Stamp(center + arm*new Vector3(.14f,0,.56f),.19f,.19f,.43f,.83f,.65f);
                        Stamp(center + arm*new Vector3(-.18f,0,.75f),.10f,.10f,.39f,.82f,.65f);
                    }
                }
                else Stamp(center, .78f, .78f, .45f, .46f, .58f);
            }
            _map.SetPixels32(_pixels);
            _map.Apply(false, false);
            Shader.SetGlobalTexture(Map, _map);
            Shader.SetGlobalVector(Rect, new Vector4(_origin.x, _origin.z, 1f/width, 1f/width));
        }

        // Rounded distance field. Max rather than additive overlap keeps junctions at the same density.
        private void Stamp(Vector3 center, float xRadius, float zRadius, float feather, float shade, float wear, float glow = 0)
        {
            float cx = (center.x - _origin.x) * _scale - .5f;
            float cz = (center.z - _origin.z) * _scale - .5f;
            xRadius *= _scale;
            zRadius *= _scale;
            feather *= _scale;
            int x0 = Mathf.Max(0, Mathf.FloorToInt(cx - xRadius - feather));
            int z0 = Mathf.Max(0, Mathf.FloorToInt(cz - zRadius - feather));
            int x1 = Mathf.Min(_size-1, Mathf.CeilToInt(cx + xRadius + feather));
            int z1 = Mathf.Min(_size-1, Mathf.CeilToInt(cz + zRadius + feather));
            for (int z = z0; z <= z1; z++)
            for (int x = x0; x <= x1; x++)
            {
                float dx = Mathf.Max(0, Mathf.Abs(x-cx)-xRadius);
                float dz = Mathf.Max(0, Mathf.Abs(z-cz)-zRadius);
                float t = Mathf.Clamp01(1f - Mathf.Sqrt(dx*dx + dz*dz) / feather);
                int index = z*_size+x;
                Color32 c = _pixels[index];
                c.r = (byte)Mathf.Max(c.r, shade*t*t*255f);
                c.g = (byte)Mathf.Max(c.g, wear*t*255f);
                c.b = (byte)Mathf.Max(c.b, glow*t*t*(3-2*t)*255f);
                _pixels[index] = c;
            }
        }

        public void Release()
        {
            if (!_map) return;
            if (Shader.GetGlobalTexture(Map) == _map)
            {
                Shader.SetGlobalVector(Rect, Vector4.zero);
                Shader.SetGlobalTexture(Map, null);
            }
            if (Application.isPlaying) Object.Destroy(_map);
            else Object.DestroyImmediate(_map);
            _map = null;
            _pixels = null;
        }
    }
}
