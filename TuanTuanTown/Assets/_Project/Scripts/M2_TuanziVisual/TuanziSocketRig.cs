using UnityEngine;

namespace TuanTuanTown.TuanziVisual
{
    /// <summary>
    /// Exposes the 6 modular attachment sockets authored in Tuanzi v1.3 rig
    /// (Socket_Head, Socket_Sprout, Socket_Grab, Socket_Back, Socket_Hand_L, Socket_Hand_R)
    /// plus default sprout visibility toggle for modular head-plant swapping.
    /// </summary>
    [DisallowMultipleComponent]
    public class TuanziSocketRig : MonoBehaviour
    {
        [SerializeField] private Transform socketHead;
        [SerializeField] private Transform socketSprout;
        [SerializeField] private Transform socketGrab;
        [SerializeField] private Transform socketBack;
        [SerializeField] private Transform socketHandL;
        [SerializeField] private Transform socketHandR;
        [SerializeField] private Renderer defaultSproutRenderer;

        public Transform SocketHead => socketHead;
        public Transform SocketSprout => socketSprout;
        public Transform SocketGrab => socketGrab;
        public Transform SocketBack => socketBack;
        public Transform SocketHandL => socketHandL;
        public Transform SocketHandR => socketHandR;
        public Renderer DefaultSproutRenderer => defaultSproutRenderer;

        private void Awake()
        {
            AutoBindSockets();
        }

        private void OnValidate()
        {
            AutoBindSockets();
        }

        public void AutoBindSockets()
        {
            var transforms = GetComponentsInChildren<Transform>(true);
            foreach (var t in transforms)
            {
                if (socketHead == null && t.name == "Socket_Head") socketHead = t;
                else if (socketSprout == null && t.name == "Socket_Sprout") socketSprout = t;
                else if (socketGrab == null && t.name == "Socket_Grab") socketGrab = t;
                else if (socketBack == null && t.name == "Socket_Back") socketBack = t;
                else if (socketHandL == null && t.name == "Socket_Hand_L") socketHandL = t;
                else if (socketHandR == null && t.name == "Socket_Hand_R") socketHandR = t;
            }

            if (defaultSproutRenderer == null)
            {
                var renderers = GetComponentsInChildren<Renderer>(true);
                foreach (var r in renderers)
                {
                    if (r.name.Contains("Sprout"))
                    {
                        defaultSproutRenderer = r;
                        break;
                    }
                }
            }
        }

        public void SetDefaultSproutVisible(bool visible)
        {
            if (defaultSproutRenderer != null)
            {
                defaultSproutRenderer.enabled = visible;
            }
        }

        public bool AreAllSocketsBound()
        {
            return socketHead != null &&
                   socketSprout != null &&
                   socketGrab != null &&
                   socketBack != null &&
                   socketHandL != null &&
                   socketHandR != null;
        }
    }
}
