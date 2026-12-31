using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TuanTuanTown.WorldLoop
{
    // A fixed pool of seeded quads and ribbons. Their trajectories are evaluated on the GPU.
    internal sealed class WeatherField
    {
        readonly Mesh _mesh;
        readonly Material _material;
        readonly MeshRenderer _renderer;
        static readonly int Climate = Shader.PropertyToID("_Climate");
        static readonly int Funnel = Shader.PropertyToID("_Funnel");
        bool _ambient, _tornado;

        internal WeatherField(Transform parent)
        {
            var go = new GameObject("WeatherField", typeof(MeshFilter), typeof(MeshRenderer));
            go.hideFlags = HideFlags.DontSave;
            go.transform.SetParent(parent, false);
            _renderer = go.GetComponent<MeshRenderer>();
            _renderer.shadowCastingMode = ShadowCastingMode.Off;
            _renderer.receiveShadows = false;
            _material = new Material(Resources.Load<Shader>("TownWeather")) { hideFlags = HideFlags.DontSave };
            _renderer.sharedMaterial = _material;
            _mesh = new Mesh { name = "Weather ribbons", hideFlags = HideFlags.DontSave };
            var vertices = new List<Vector3>();
            var coords = new List<Vector2>();
            var indices = new List<int>();
            var random = new System.Random(9301);
            void Batch(int kind, int count, int segments)
            {
                for (int i = 0; i < count; i++)
                {
                    var seed = new Vector3(kind, (float)random.NextDouble(), (i+.5f)/count);
                    for (int j = 0; j <= segments; j++)
                    {
                        int v = vertices.Count;
                        vertices.Add(seed);
                        vertices.Add(seed);
                        coords.Add(new Vector2((float)j/segments, -1));
                        coords.Add(new Vector2((float)j/segments, 1));
                        if (j == 0) continue;
                        indices.Add(v-2); indices.Add(v-1); indices.Add(v);
                        indices.Add(v); indices.Add(v-1); indices.Add(v+1);
                    }
                }
            }
            Batch(0, 3200, 1); // drops
            Batch(1, 2300, 1); // flakes
            Batch(2, 335, 1);  // leaves
            Batch(3, 72, 24);  // air currents
            Batch(4, 54, 48);  // spiral bands
            Batch(5, 110, 1);  // lifted leaves
            _mesh.SetVertices(vertices);
            _mesh.SetUVs(0, coords);
            _mesh.SetTriangles(indices, 0);
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1024);
            _mesh.UploadMeshData(true);
            go.GetComponent<MeshFilter>().sharedMesh = _mesh;
        }

        internal void Update(float time, float rain, float snow, float wind)
        {
            _ambient = rain + snow + wind > 0;
            _renderer.enabled = _ambient || _tornado;
            _material.SetVector(Climate, new Vector4(rain, snow, wind, time));
        }

        internal void SetTornado(Vector3 center, float strength)
        {
            _tornado = strength > 0;
            _renderer.enabled = _ambient || _tornado;
            _material.SetVector(Funnel, new Vector4(center.x, center.y, center.z, strength));
        }

        internal void Hide()
        {
            if (_renderer) _renderer.enabled = false;
        }

        internal void Dispose()
        {
            Release(_mesh);
            Release(_material);
            if (_renderer) Release(_renderer.gameObject);
        }

        static void Release(Object obj)
        {
            if (Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }
    }
}
