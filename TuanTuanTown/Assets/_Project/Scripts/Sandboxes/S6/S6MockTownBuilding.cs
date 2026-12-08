using TuanTuanTown.Core;
using UnityEngine;

namespace TuanTuanTown.Sandbox.S6
{
    /// <summary>Lightweight stand-in for a placed building so M6_EconomyProd can be exercised without M4.</summary>
    public class S6MockTownBuilding : MonoBehaviour, ITownBuilding
    {
        private static int _nextId = 9000;

        [SerializeField] private int instanceId;
        [SerializeField] private string buildingId;
        [SerializeField] private string displayName;
        [SerializeField] private TownBuildingRole role;
        [SerializeField] private int level = 1;
        [SerializeField] private bool constructed = true;
        [SerializeField] private Vector2Int primaryCell;

        public int InstanceId => instanceId;
        public string BuildingId => buildingId;
        public string DisplayName => displayName;
        public TownBuildingRole BuildingRole => role;
        public int Level { get => level; set => level = Mathf.Clamp(value, 1, 4); }
        public bool IsConstructed { get => constructed; set => constructed = value; }
        public bool IsHiddenForRelocation => false;
        public Vector2Int PrimaryCell => primaryCell;
        public Vector3 WorldCenter => transform.position;
        public Vector3 EntranceWorldPosition => transform.position + new Vector3(0f, 0f, -3.5f);
        public float DropZoneRadius => 1.25f;
        public Vector3 FootprintWorldSize => new Vector3(6f, 4f, 6f);
        public GameObject GameObject => gameObject;

        public void Configure(string id, string name, TownBuildingRole buildingRole, int lv, bool isConstructed, Vector2Int cell)
        {
            instanceId = _nextId++;
            buildingId = id;
            displayName = name;
            role = buildingRole;
            level = Mathf.Clamp(lv, 1, 4);
            constructed = isConstructed;
            primaryCell = cell;
            TownBuildingRegistry.Register(this);
        }

        private void OnEnable()
        {
            if (instanceId > 0) TownBuildingRegistry.Register(this);
        }

        private void OnDisable()
        {
            TownBuildingRegistry.Unregister(this);
        }

        private void OnDestroy()
        {
            TownBuildingRegistry.Unregister(this);
        }
    }
}
