using System.Collections.Generic;
using TuanTuanTown.GridBuilding;
using UnityEngine;
using UnityEngine.Rendering;

namespace TuanTuanTown.Sandbox.S10
{
    // Render-only relief. Picking, navigation and save coordinates stay on the original plane.
    internal sealed class PaintedRelief
    {
        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly List<int> _indices = new List<int>();
        private MeshFilter _filter;
        private Mesh _original, _mesh;
        private Matrix4x4 _toLocal;
        private float _groundY;
        private int _revision = -1, _roads = -1;

        public void Sync(GridBuildingController town)
        {
            var paint = town.GroundPaintController;
            if (paint == null || paint.GroundRenderer == null) return;
            if (_filter != null && _filter.gameObject != paint.GroundRenderer.gameObject) Release();
            if (_mesh != null && _revision == paint.PaintRevision && _roads == town.RoadRevision) return;
            if (_mesh == null)
            {
                _filter = paint.GroundRenderer.GetComponent<MeshFilter>();
                if (_filter == null || _filter.sharedMesh == null) return;
                _original = _filter.sharedMesh;
                _mesh = new Mesh { name = "Town surface relief", indexFormat = IndexFormat.UInt32 };
                _mesh.MarkDynamic();
            }
            _revision = paint.PaintRevision;
            _roads = town.RoadRevision;
            _points.Clear();
            _indices.Clear();
            var tr = _filter.transform;
            _toLocal = tr.worldToLocalMatrix;
            _groundY = tr.position.y;
            var rect = paint.GridOriginVector;
            var min = tr.TransformPoint(_original.bounds.min);
            var max = tr.TransformPoint(_original.bounds.max);
            float right = rect.x + 2 * paint.GridWidth, top = rect.y + 2 * paint.GridHeight;
            Flat(min.x, min.z, max.x, rect.y);
            Flat(min.x, top, max.x, max.z);
            Flat(min.x, rect.y, rect.x, top);
            Flat(right, rect.y, max.x, top);

            for (int j = 0; j < paint.GridHeight; j++)
            for (int i = 0; i < paint.GridWidth; i++)
            {
                var cell = new Vector2Int(i,j);
                int id = paint.GetCellMaterial(cell);
                if (id >= 4 && town.GetRoadAt(cell)) id = 0;
                float x = rect.x + 2*i, z = rect.y + 2*j;
                if (id == 8 || id == 9)
                {
                    // Matching metre intervals in TownGroundPalette.hlsl.
                    int columns = id == 8 ? 2 : 3;
                    for (int row = 0; row < 3; row++)
                    for (int col = 0; col < columns; col++)
                        Slab(x + 2f*col/columns, z + 2f*row/3, 2f/columns, 2f/3);
                }
                else if (id == 6 || id == 5 || id == 4 || id == 7 || id == 10 || id == 11)
                    Mound(x,z,id,cell,town,paint);
                else Flat(x,z,x+2,z+2);
            }
            _mesh.Clear();
            _mesh.SetVertices(_points);
            _mesh.SetTriangles(_indices, 0, true);
            _mesh.RecalculateNormals();
            _filter.sharedMesh = _mesh;
        }

        private void Point(float x, float z, float y = 0) =>
            _points.Add(_toLocal.MultiplyPoint3x4(new Vector3(x, _groundY+y, z)));

        private void Quad(int a,int b,int c,int d)
        {
            _indices.Add(a); _indices.Add(b); _indices.Add(c);
            _indices.Add(a); _indices.Add(c); _indices.Add(d);
        }

        private void Flat(float x,float z,float right,float top)
        {
            if (right <= x || top <= z) return;
            int a = _points.Count;
            Point(x,z); Point(x,top); Point(right,top); Point(right,z);
            Quad(a,a+1,a+2,a+3);
        }

        private void Slab(float x,float z,float w,float d)
        {
            int a = _points.Count;
            const float bevel = .048f, rise = .026f;
            Point(x,z); Point(x,z+d); Point(x+w,z+d); Point(x+w,z);
            Point(x+bevel,z+bevel,rise); Point(x+bevel,z+d-bevel,rise);
            Point(x+w-bevel,z+d-bevel,rise); Point(x+w-bevel,z+bevel,rise);
            Quad(a+4,a+5,a+6,a+7);
            for (int i = 0; i < 4; i++)
            {
                int b = a+i, c = a+(i+1)%4;
                Quad(b,c,c+4,b+4);
            }
        }

        private void Mound(float x,float z,int id,Vector2Int cell,GridBuildingController town,TownGroundPaintController paint)
        {
            // Share the same height at both sides of a patch. A corner is raised
            // only if all four cells meet, so roads and flat terrain stay watertight.
            bool Same(Vector2Int delta)
            {
                var next = cell+delta;
                return paint.GetCellMaterial(next)==id && !town.GetRoadAt(next);
            }
            bool left = Same(Vector2Int.left), right = Same(Vector2Int.right);
            bool down = id!=6 && Same(Vector2Int.down), up = id!=6 && Same(Vector2Int.up);
            bool CanRaise(int i,int j,int width,int height)
            {
                if (i==0 && !left || i==width && !right || j==0 && !down || j==height && !up)
                    return false;
                if ((i==0 || i==width) && (j==0 || j==height))
                    return Same(new Vector2Int(i==0 ? -1 : 1,j==0 ? -1 : 1));
                return true;
            }
            int rows = id == 6 ? 18 : 6;
            const int columns = 6;
            for (int j = 0; j <= rows; j++)
            for (int i = 0; i <= columns; i++)
            {
                float px = x + 2f*i/columns, pz = z + 2f*j/rows;
                float h;
                if (id == 6)
                    h = .021f * (1 - Mathf.Cos(j * Mathf.PI / 3));
                else if (id == 11)
                    h = -0.095f;
                else if (id == 7)
                    h = Mathf.PerlinNoise(px * 0.45f + 41f, pz * 0.45f + 19f) * 0.135f;
                else
                    h = Mathf.PerlinNoise(px * 1.6f + 129, pz * 1.6f + 75) * (id == 10 ? .052f : .035f);
                if (!CanRaise(i,j,columns,rows)) h = 0;
                int a = _points.Count;
                Point(px,pz,h);
                if (i > 0 && j > 0) Quad(a-columns-2,a-1,a,a-columns-1);
            }
        }

        public void Release()
        {
            if (_mesh == null) return;
            if (_filter != null && _filter.sharedMesh == _mesh) _filter.sharedMesh = _original;
            if (Application.isPlaying) Object.Destroy(_mesh);
            else Object.DestroyImmediate(_mesh);
            _mesh = null;
            _revision = -1;
        }
    }
}
