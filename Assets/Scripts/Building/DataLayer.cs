// ─── SnapPoint.cs ─────────────────────────────────────────────────────────────
using UnityEngine;
using System.Collections.Generic;
using TheForest.Building.Core;
using TheForest.Building.Events;

namespace TheForest.Building.Data
{
    /// <summary>Attachment point on a building piece where other pieces can snap.</summary>
    public class SnapPoint : MonoBehaviour
    {
        public enum SnapType { Top, Bottom, SideLeft, SideRight, End, Corner }

        [SerializeField] private SnapType      type;
        [SerializeField] private PlacementMode allowedOrientation = PlacementMode.Horizontal;
        [SerializeField] private bool          isOccupied;

        public SnapType      Type              => type;
        public PlacementMode AllowedMode       => allowedOrientation;
        public bool          IsOccupied        => isOccupied;
        public LogPiece      OwnerPiece        { get; private set; }

        private void Awake() => OwnerPiece = GetComponentInParent<LogPiece>();

        /// <summary>Try to occupy this snap point. Returns false if already occupied.</summary>
        public bool TryOccupy()
        {
            if (isOccupied) return false;
            isOccupied = true;
            return true;
        }

        public void Release() => isOccupied = false;

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = isOccupied ? Color.red : Color.cyan;
            Gizmos.DrawWireSphere(transform.position, 0.12f);
        }
    }
}


// ─── LogPiece.cs ──────────────────────────────────────────────────────────────

namespace TheForest.Building.Data
{
    /// <summary>
    /// Core component attached to every placed building element.
    /// Tracks identity, damage state, and structural dependency relationships.
    /// Never communicates directly with other systems — raises events only.
    /// </summary>
    public class LogPiece : MonoBehaviour
    {
        // ── Serialised identity ──────────────────────────────────────────────
        [Header("Identity")]
        [SerializeField] private LogType       logType      = LogType.Full;
        [SerializeField] private PlacementMode orientation  = PlacementMode.Horizontal;
        [SerializeField] private bool          isSpiked;

        [Header("Structural")]
        [SerializeField] private bool          isImmutable;
        [SerializeField] private float         maxHealth    = 100f;
        [SerializeField] private float         currentHealth = 100f;
        [SerializeField] private DamageState   damageState  = DamageState.Undamaged;

        [Header("Snap Points")]
        [SerializeField] private List<SnapPoint> snapPoints = new();

        // ── Dependency graph (set by StructuralDependencyGraph) ──────────────
        private readonly HashSet<LogPiece> _supportedBy = new();
        private readonly HashSet<LogPiece> _supporting  = new();

        // ── Properties ───────────────────────────────────────────────────────
        public LogType       LogType        => logType;
        public PlacementMode Orientation    => orientation;
        public bool          IsSpiked       => isSpiked;
        public bool          IsImmutable    => isImmutable;
        public float         MaxHealth      => maxHealth;
        public float         CurrentHealth  => currentHealth;
        public DamageState   DamageState    => damageState;
        public IReadOnlyCollection<LogPiece> SupportedBy => _supportedBy;
        public IReadOnlyCollection<LogPiece> Supporting  => _supporting;
        public IReadOnlyList<SnapPoint>      SnapPoints   => snapPoints;

        /// <summary>True when no other piece depends on this one and it is not immutable.</summary>
        public bool CanDismantle => _supporting.Count == 0 && !isImmutable;

        // ── Initialisation ───────────────────────────────────────────────────
        /// <summary>Called by FreeformPlacementSystem immediately after instantiation.</summary>
        public void Initialize(LogType type, PlacementMode orient, float health)
        {
            logType       = type;
            orientation   = orient;
            maxHealth     = health;
            currentHealth = health;
            damageState   = DamageState.Undamaged;
        }

        // ── Dependency helpers (called by StructuralDependencyGraph only) ────
        public void AddSupportedBy(LogPiece p)    => _supportedBy.Add(p);
        public void RemoveSupportedBy(LogPiece p) => _supportedBy.Remove(p);
        public void AddSupporting(LogPiece p)     => _supporting.Add(p);
        public void RemoveSupporting(LogPiece p)  => _supporting.Remove(p);

        // ── Damage ────────────────────────────────────────────────────────────
        /// <summary>Apply damage. Returns true if piece was destroyed.</summary>
        public bool ApplyDamage(float damage)
        {
            if (isImmutable || damageState == DamageState.Destroyed) return false;

            currentHealth = Mathf.Max(0f, currentHealth - damage);
            var prev      = damageState;

            if (currentHealth <= 0f)
            {
                damageState = DamageState.Destroyed;
                EventBus<BuildingPieceDestroyedEvent>.Raise(
                    new BuildingPieceDestroyedEvent(logType, transform.position));
                return true;
            }

            damageState = currentHealth < maxHealth * 0.5f ? DamageState.Damaged : DamageState.Undamaged;
            if (damageState != prev)
                EventBus<BuildingPieceDamagedEvent>.Raise(
                    new BuildingPieceDamagedEvent(gameObject, damage, damageState, transform.position));
            return false;
        }

        /// <summary>Restore health (Repair Tool).</summary>
        public void Repair(float amount)
        {
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            damageState   = currentHealth >= maxHealth ? DamageState.Undamaged
                          : currentHealth >= maxHealth * 0.5f ? DamageState.Undamaged
                          : DamageState.Damaged;
        }

        // ── State transitions ────────────────────────────────────────────────
        public void SetImmutable()
        {
            if (isImmutable) return;
            isImmutable = true;
            EventBus<PieceImmutableEvent>.Raise(new PieceImmutableEvent(gameObject, transform.position));
        }

        public void SetSpiked()
        {
            if (isSpiked) return;
            isSpiked = true;
            EventBus<SpikeCreatedEvent>.Raise(new SpikeCreatedEvent(gameObject, transform.position));
        }
    }
}



namespace TheForest.Building.Data
{
    [System.Serializable]
    public struct MaterialCost
    {
        public string materialId;
        public int    amount;
    }

    [CreateAssetMenu(fileName = "MaterialDatabase", menuName = "The Forest/Building/Material Database")]
    public class MaterialDatabase : ScriptableObject
    {
        [Header("Log Prefabs")]
        public GameObject fullLogPrefab;
        public GameObject threeQuarterLogPrefab;
        public GameObject halfLogPrefab;
        public GameObject quarterLogPrefab;
        public GameObject splitLogPrefab;
        public GameObject splitQuarterPrefab;
        public GameObject stickPrefab;
        public GameObject largeSttonePrefab;

        private readonly Dictionary<string, GameObject> _lookup = new();
        private bool _built;

        private void OnEnable()  { _built = false; Build(); }
        private void OnValidate(){ _built = false; Build(); }

        private void Build()
        {
            if (_built) return;
            _lookup.Clear();
            Reg("full_log",          fullLogPrefab);
            Reg("three_quarter_log", threeQuarterLogPrefab);
            Reg("half_log",          halfLogPrefab);
            Reg("quarter_log",       quarterLogPrefab);
            Reg("split_log",         splitLogPrefab);
            Reg("split_quarter",     splitQuarterPrefab);
            Reg("stick",             stickPrefab);
            Reg("large_stone",       largeSttonePrefab);
            _built = true;
        }

        private void Reg(string id, GameObject prefab)
        { if (prefab != null) _lookup[id] = prefab; }

        public GameObject GetPrefab(string id)
        { Build(); _lookup.TryGetValue(id, out var p); return p; }

        public static LogType LogTypeForId(string id) => id switch
        {
            "full_log"          => LogType.Full,
            "three_quarter_log" => LogType.ThreeQuarter,
            "half_log"          => LogType.Half,
            "quarter_log"       => LogType.Quarter,
            "split_log"         => LogType.Split,
            "split_quarter"     => LogType.SplitQuarter,
            "stick"             => LogType.Stick,
            "large_stone"       => LogType.Stone,
            _                   => LogType.Full
        };
    }
}




namespace TheForest.Building.Data
{
    [System.Serializable]
    public struct BlueprintPieceInfo
    {
        public string      materialId;
        public Vector3     localPosition;
        public Quaternion  localRotation;
        public LogType     logType;
    }

    [CreateAssetMenu(fileName = "Blueprint_", menuName = "The Forest/Building/Blueprint Data")]
    public class BlueprintData : ScriptableObject
    {
        [Header("Identity")]
        public string  blueprintId;
        public string  displayName;
        [TextArea] public string description;
        public Sprite  icon;
        public bool    isHidden = false;

        [Header("Prefabs")]
        public GameObject ghostPrefab;
        public GameObject completedPrefab;

        [Header("Cost")]
        public List<MaterialCost> materialCosts = new();

        [Header("Layout")]
        public List<BlueprintPieceInfo> pieces = new();

        [Header("Catalogue")]
        public string category = "Shelter";

        public int TotalMaterialCount
        {
            get { int t = 0; foreach (var c in materialCosts) t += c.amount; return t; }
        }

        // ── Known log costs from Data 18 (logs / sticks / rope / tarp) ────────
        public static readonly Dictionary<string, (int logs, int sticks, int rope, int tarp)> KnownCosts = new()
        {
            { "tarp_tent",       (  0,  2, 0, 1) },
            { "lean_to",         ( 53,  0, 0, 0) },
            { "small_log_cabin", ( 75,  0, 0, 0) },
            { "lookout_tower",   ( 60,  0, 1, 0) },
            { "tree_platform_1", (  7,  0, 1, 0) },
            { "tree_shelter_1",  ( 70,  0, 1, 0) },
            { "tree_shelter_2",  ( 96,  0, 1, 0) },
        };
    }
}
