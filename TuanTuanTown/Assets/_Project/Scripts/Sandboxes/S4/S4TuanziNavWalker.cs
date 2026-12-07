using System.Collections.Generic;
using TuanTuanTown.GridBuilding;
using TuanTuanTown.TuanziVisual;
using UnityEngine;
using UnityEngine.AI;

namespace TuanTuanTown.Sandbox.S4
{
    /// <summary>
    /// Lightweight 1.0m Tuanzi NavMesh patrol walker for Test_S4_GridBuilding.
    /// Verifies building avoidance (zero wall clipping), road speed/area preference,
    /// and clean adaptation after incremental NavMesh updates.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    public class S4TuanziNavWalker : MonoBehaviour
    {
        [Header("Navigation")]
        [SerializeField] private float baseMoveSpeed = 2.35f;
        [SerializeField] private float roadSpeedMultiplier = 1.35f;
        [SerializeField] private float waypointPauseSeconds = 0.65f;
        [SerializeField] private List<Vector3> waypoints = new List<Vector3>();

        [Header("Accessories (Serialized for EditMode & PlayMode)")]
        [SerializeField] private GameObject headAccessoryPrefab;
        [SerializeField] private GameObject handAccessoryPrefab;
        [SerializeField] private GameObject backAccessoryPrefab;
        [SerializeField] private GameObject sproutAccessoryPrefab;

        private NavMeshAgent _agent;
        private TuanziVisualFacade _facade;
        private int _currentIndex;
        private float _pauseTimer;
        private bool _isPlayingRun;
        private bool _patrolEnabled = true;

        public NavMeshAgent Agent => _agent;
        public bool IsOnRoad { get; private set; }
        public IReadOnlyList<Vector3> Waypoints => waypoints;

        public void Initialize(TuanziVisualFacade facade, List<Vector3> patrolWaypoints)
        {
            _facade = facade;
            EnsureAgent();
            SetWaypoints(patrolWaypoints);
        }

        private void Awake()
        {
            EnsureAgent();
            if (_facade == null) _facade = GetComponent<TuanziVisualFacade>();
        }

        private void Start()
        {
            EnsureAgent();
            if (_facade == null) _facade = GetComponent<TuanziVisualFacade>();
            EnsureSerializedAccessories();

            _patrolEnabled = waypoints != null && waypoints.Count > 0;
            if (_patrolEnabled && _agent != null && _agent.isOnNavMesh)
            {
                Vector3 wp = waypoints[0];
                if (NavMesh.SamplePosition(wp, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
                {
                    _agent.SetDestination(hit.position);
                }
            }
        }

        public void SetAccessories(GameObject head, GameObject hand, GameObject back = null, GameObject sprout = null)
        {
            headAccessoryPrefab = head;
            handAccessoryPrefab = hand;
            backAccessoryPrefab = back;
            sproutAccessoryPrefab = sprout;
            EnsureSerializedAccessories();
        }

        public void EnsureSerializedAccessories()
        {
            if (headAccessoryPrefab != null) EquipAccessory(headAccessoryPrefab, "Head");
            if (handAccessoryPrefab != null) EquipAccessory(handAccessoryPrefab, "Hand_R");
            if (backAccessoryPrefab != null) EquipAccessory(backAccessoryPrefab, "Back");
            if (sproutAccessoryPrefab != null) EquipAccessory(sproutAccessoryPrefab, "Sprout");
        }

        public void EnsureAgent()
        {
            if (_agent == null) _agent = GetComponent<NavMeshAgent>();
            if (_agent == null) _agent = gameObject.AddComponent<NavMeshAgent>();

            _agent.radius = 0.34f;
            _agent.height = 1.05f;
            _agent.speed = baseMoveSpeed;
            _agent.angularSpeed = 520f;
            _agent.acceleration = 16f;
            _agent.stoppingDistance = 0.25f;
            _agent.autoBraking = true;
            _agent.areaMask = NavMesh.AllAreas;
        }

        public void SetWaypoints(List<Vector3> patrolWaypoints)
        {
            waypoints.Clear();
            if (patrolWaypoints != null) waypoints.AddRange(patrolWaypoints);
            _currentIndex = 0;
            _pauseTimer = 0f;
            _patrolEnabled = waypoints.Count > 0;

            if (_patrolEnabled && _agent != null && _agent.isOnNavMesh)
            {
                _agent.SetDestination(waypoints[0]);
            }
        }

        public void EquipAccessory(GameObject accessoryPrefab, string socketType)
        {
            if (accessoryPrefab == null)
            {
                Debug.LogWarning($"[S4TuanziNavWalker] accessoryPrefab is null for '{socketType}' on '{name}'.");
                return;
            }
            if (_facade == null) _facade = GetComponent<TuanziVisualFacade>();
            if (_facade == null)
            {
                Debug.LogWarning($"[S4TuanziNavWalker] Missing TuanziVisualFacade on '{name}'.");
                return;
            }
            _facade.AutoBindComponents();
            if (_facade.SocketRig == null)
            {
                Debug.LogWarning($"[S4TuanziNavWalker] Missing TuanziSocketRig on '{name}'.");
                return;
            }
            _facade.SocketRig.AutoBindSockets();

            Transform socket = null;
            switch (socketType)
            {
                case "Head":
                    headAccessoryPrefab = accessoryPrefab;
                    socket = _facade.SocketRig.SocketHead;
                    break;
                case "Hand_R":
                    handAccessoryPrefab = accessoryPrefab;
                    socket = _facade.SocketRig.SocketHandR;
                    break;
                case "Back":
                    backAccessoryPrefab = accessoryPrefab;
                    socket = _facade.SocketRig.SocketBack;
                    break;
                case "Sprout":
                    sproutAccessoryPrefab = accessoryPrefab;
                    socket = _facade.SocketRig.SocketSprout;
                    _facade.SocketRig.SetDefaultSproutVisible(false);
                    break;
            }
            if (socket == null)
            {
                Debug.LogWarning($"[S4TuanziNavWalker] Missing socket '{socketType}' on '{name}'.");
                return;
            }

            Transform existing = socket.Find(accessoryPrefab.name);
            if (existing != null) return;

            var inst = Instantiate(accessoryPrefab);
            inst.name = accessoryPrefab.name;
            inst.transform.SetParent(null, false);
            inst.transform.position = socket.position;
            inst.transform.rotation = transform.rotation;
            inst.transform.localScale = Vector3.one;
            inst.transform.SetParent(socket, true);

            foreach (var col in inst.GetComponentsInChildren<Collider>(true))
            {
                col.enabled = false;
            }
        }

        public bool TryComputePath(Vector3 destination, out NavMeshPath path)
        {
            EnsureAgent();
            path = new NavMeshPath();
            return _agent.CalculatePath(destination, path);
        }

        private void Update()
        {
            if (!Application.isPlaying || _agent == null || !_agent.isOnNavMesh) return;

            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 0.35f, NavMesh.AllAreas))
            {
                IsOnRoad = (hit.mask & (1 << GridConstants.RoadAreaIndex)) != 0;
                _agent.speed = IsOnRoad ? baseMoveSpeed * roadSpeedMultiplier : baseMoveSpeed;
            }

            if (_patrolEnabled && waypoints.Count > 0 && !_agent.pathPending)
            {
                if (!_agent.hasPath || _agent.remainingDistance <= _agent.stoppingDistance + 0.15f)
                {
                    _pauseTimer += Time.deltaTime;
                    if (_pauseTimer >= waypointPauseSeconds)
                    {
                        _pauseTimer = 0f;
                        _currentIndex = (_currentIndex + 1) % waypoints.Count;
                        Vector3 next = waypoints[_currentIndex];
                        if (NavMesh.SamplePosition(next, out NavMeshHit wpHit, 2.5f, NavMesh.AllAreas))
                        {
                            _agent.SetDestination(wpHit.position);
                        }
                    }
                }
            }

            bool moving = _agent.velocity.sqrMagnitude > 0.08f;
            if (moving != _isPlayingRun && _facade != null)
            {
                _isPlayingRun = moving;
                _facade.PlayAnimation(
                    moving ? TuanziVisualFacade.TuanziAnimState.Run : TuanziVisualFacade.TuanziAnimState.Idle,
                    0f, 0.14f);
            }
        }
    }
}
