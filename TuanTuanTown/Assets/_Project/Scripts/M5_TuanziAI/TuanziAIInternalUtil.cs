using UnityEngine;

namespace TuanTuanTown.TuanziAI
{
    /// <summary>
    /// Internal shared helpers for M5_TuanziAI object cleanup and collider sanitization
    /// across EditMode setup and PlayMode runtime.
    /// </summary>
    internal static class TuanziAIInternalUtil
    {
        internal static void DestroySafe(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying)
            {
                Object.Destroy(obj);
            }
            else
            {
                Object.DestroyImmediate(obj);
            }
        }

        internal static void DisableCollidersInHierarchy(GameObject root, bool destroy = false)
        {
            if (root == null) return;
            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                Collider col = colliders[i];
                if (col == null) continue;
                col.enabled = false;
                if (destroy)
                {
                    DestroySafe(col);
                }
            }
        }
    }
}
