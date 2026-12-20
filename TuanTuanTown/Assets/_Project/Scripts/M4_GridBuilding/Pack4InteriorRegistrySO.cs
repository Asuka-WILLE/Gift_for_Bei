using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuanTuanTown.GridBuilding
{
    /// <summary>
    /// Runtime-loadable ScriptableObject stored at Assets/_Project/Resources/Pack4InteriorRegistry.asset.
    /// Anchors all Pack4 interior stage prefabs, village centerpiece landmarks, and shared Pack4 materials
    /// so Standalone Win64 builds never strip any Pack4 interior mesh, texture, or shader material.
    /// </summary>
    [CreateAssetMenu(fileName = "Pack4InteriorRegistry", menuName = "TuanTuanTown/GridBuilding/Pack4 Interior Registry")]
    public class Pack4InteriorRegistrySO : ScriptableObject
    {
        public const string ResourcesLoadPath = "Pack4InteriorRegistry";

        [Serializable]
        public class InteriorStageEntry
        {
            public string interiorKey;
            public GameObject prefab;
        }

        [Serializable]
        public class LandmarkPrefabEntry
        {
            public string landmarkId;
            public string displayName;
            public GameObject prefab;
        }

        [Header("Shared Pack4 Materials (2 Interior + 2 Cutaway Shell)")]
        public Material interiorLitMaterial;
        public Material interiorGlowMaterial;
        public Material cutawayLitMaterial;
        public Material cutawayGlowMaterial;

        [Header("Persisted Pack4 Interior Diorama Stage Prefabs")]
        public List<InteriorStageEntry> interiorStages = new List<InteriorStageEntry>();

        [Header("Persisted Pack4 Village Centerpiece Landmarks")]
        public List<LandmarkPrefabEntry> villageLandmarks = new List<LandmarkPrefabEntry>();

        [Header("Persisted Interactive Hinged Door Assemblies")]
        public GameObject doorAssemblyPrefab;
        public GameObject doorArchAssemblyPrefab;
        public GameObject doorOutwardAssemblyPrefab;
        public GameObject doorArchOutwardAssemblyPrefab;

        private Dictionary<string, GameObject> _stageLookup;

        public GameObject FindInteriorStagePrefab(string interiorKey)
        {
            if (string.IsNullOrEmpty(interiorKey) || interiorStages == null) return null;
            if (_stageLookup == null || _stageLookup.Count != interiorStages.Count)
            {
                _stageLookup = new Dictionary<string, GameObject>(interiorStages.Count, StringComparer.Ordinal);
                for (int i = 0; i < interiorStages.Count; i++)
                {
                    var e = interiorStages[i];
                    if (e != null && !string.IsNullOrEmpty(e.interiorKey) && e.prefab != null)
                    {
                        _stageLookup[e.interiorKey] = e.prefab;
                    }
                }
            }

            _stageLookup.TryGetValue(interiorKey, out var prefab);
            return prefab;
        }

        public GameObject FindVillageLandmark(string landmarkId)
        {
            if (string.IsNullOrEmpty(landmarkId) || villageLandmarks == null) return null;
            for (int i = 0; i < villageLandmarks.Count; i++)
            {
                var e = villageLandmarks[i];
                if (e != null && string.Equals(e.landmarkId, landmarkId, StringComparison.Ordinal))
                {
                    return e.prefab;
                }
            }
            return null;
        }
    }
}
