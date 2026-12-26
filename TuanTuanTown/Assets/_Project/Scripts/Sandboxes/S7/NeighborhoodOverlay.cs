using TuanTuanTown.GridBuilding;
using UnityEngine;
using UnityEngine.UI;

namespace TuanTuanTown.Sandbox.S7
{
    // One non-interactive mesh, projected onto the same ground cells used by construction.
    [ExecuteAlways, RequireComponent(typeof(CanvasRenderer)), DefaultExecutionOrder(500)]
    public sealed class NeighborhoodOverlay : Graphic
    {
        private TownUrbanPlanner.NeighborhoodPlan _plan;
        public TownUrbanPlanner.NeighborhoodPlan Preview => _plan;
        private UnityEngine.Camera _camera;
        private TownGridData _grid;
        private Color[] _colors;
        private Matrix4x4 _projection;

        public void Show(TownUrbanPlanner.NeighborhoodPlan plan, UnityEngine.Camera worldCamera,
            TownGridData grid, Color[] colors)
        {
            _plan = plan;
            _camera = worldCamera;
            _grid = grid;
            _colors = colors;
            raycastTarget = false;
            enabled = plan != null && plan.Error == null && worldCamera != null;
            if (enabled)
            {
                if (transform.GetSiblingIndex() != 0) transform.SetAsFirstSibling();
                SetVerticesDirty();
            }
        }

        private void LateUpdate()
        {
            if (!_camera) return;
            var next = _camera.projectionMatrix * _camera.worldToCameraMatrix;
            if (next == _projection) return;
            _projection = next;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!_camera || _plan == null) return;
            var rect = rectTransform.rect;
            Vector3 Project(float x, float z)
            {
                var point = _camera.WorldToViewportPoint(_grid.Origin + new Vector3(
                    x * GridConstants.PrimaryCellSize, .07f, z * GridConstants.PrimaryCellSize));
                // The UI can be rendered to a different aspect ratio from the main camera.
                return new Vector3(rect.center.x + (point.x - .5f) * _camera.aspect * rect.height,
                    rect.yMin + point.y * rect.height, point.z);
            }
            void Draw(Vector2 origin, Vector2 size, Color tint, float inset = 0)
            {
                var min = origin + Vector2.one * inset;
                var max = origin + size - Vector2.one * inset;
                Vector3 a = Project(min.x, min.y), b = Project(min.x, max.y);
                Vector3 c = Project(max.x, max.y), d = Project(max.x, min.y);
                if (Mathf.Min(Mathf.Min(a.z,b.z), Mathf.Min(c.z,d.z)) < .1f) return;
                a.z = b.z = c.z = d.z = 0;
                int start = mesh.currentVertCount;
                mesh.AddVert(a, tint, Vector2.zero);
                mesh.AddVert(b, tint, Vector2.zero);
                mesh.AddVert(c, tint, Vector2.zero);
                mesh.AddVert(d, tint, Vector2.zero);
                mesh.AddTriangle(start, start+1, start+2);
                mesh.AddTriangle(start, start+2, start+3);
            }

            foreach (var cell in _plan.Roads) Draw(cell, Vector2.one, new Color(1,.97f,.82f,.86f), .035f);
            foreach (var cell in _plan.Connections) Draw(cell, Vector2.one, new Color(.12f,.53f,.44f,.95f));
            foreach (var lot in _plan.Lots)
            {
                var size = GridMath.GetRotatedSize(lot.Definition.primaryFootprint, lot.Rotation);
                var tint = _colors[(int)lot.Use];
                Draw(lot.Origin, size, new Color(1,1,1,.64f), .08f);
                tint.a = .87f;
                Draw(lot.Origin, size, tint, .2f);
                var door = TownUrbanPlanner.GetFrontDoorPrimaryCell(lot.Definition, lot.Origin, lot.Rotation);
                Draw(door, Vector2.one, tint, .23f);
            }
            foreach (var plant in _plan.Garden)
                Draw((Vector2)plant.sub / GridConstants.SubCellsPerPrimary,
                    (Vector2)plant.def.subFootprint / GridConstants.SubCellsPerPrimary, plant.def.decorId.StartsWith("E_Lamp_")
                        ? new Color(1f,.66f,.08f,1f) : new Color(.1f,.48f,.29f,.9f));
        }
    }
}
