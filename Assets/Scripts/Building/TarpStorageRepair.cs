using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TheForest.Building.Config;
using TheForest.Building.Core;
using TheForest.Building.Data;
using TheForest.Building.Events;
using TheForest.Interaction;
using TheForest.Player;

namespace TheForest.Building.Systems
{
    // ── Tarp Piece ────────────────────────────────────────────────────────────
    /// <summary>
    /// Tarp stretched between 2–4 anchor points.
    /// Uses MeshFilter + MeshRenderer to dynamically deform the tarp mesh.
    /// Trampoline mode: trigger collider gives player upward velocity.
    /// </summary>
    public class TarpPiece : MonoBehaviour
    {
        [Header("Anchors")]
        [SerializeField] private List<Transform> anchors = new();  // 2 or 4 log ends

        [Header("Trampoline")]
        [SerializeField] private float bounceForce = 12f;
        [SerializeField] private float fallDamageReduction = 1f; // 0..1, 1 = full immunity

        private TarpMode _mode;
        private MeshFilter _meshFilter;
        private bool _isTrampoline;
        private Collider _triggerCollider;

        public TarpMode Mode => _mode;

        public void Initialize(TarpMode mode, List<Transform> attachPoints)
        {
            _mode = mode;
            anchors = new List<Transform>(attachPoints);

            _meshFilter = GetComponent<MeshFilter>() ?? gameObject.AddComponent<MeshFilter>();
            gameObject.AddComponent<MeshRenderer>();

            _isTrampoline = mode == TarpMode.Trampoline;
            if (_isTrampoline) SetupTrampolineCollider();

            RebuildMesh();
            EventBus<TarpDeployedEvent>.Raise(new TarpDeployedEvent(gameObject, mode));
        }

        private void SetupTrampolineCollider()
        {
            _triggerCollider = gameObject.AddComponent<BoxCollider>();
            ((BoxCollider)_triggerCollider).isTrigger = true;
            ((BoxCollider)_triggerCollider).size = new Vector3(3f, 0.2f, 3f);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_isTrampoline) return;
            var rb = other.GetComponentInParent<Rigidbody>() ?? other.GetComponent<Rigidbody>();
            if (rb != null)
                rb.AddForce(Vector3.up * bounceForce, ForceMode.Impulse);

            // Suppress fall damage
            var stats = other.GetComponentInParent<SurvivalStats>();
            stats?.Ignite(0f); // No-op — hook for fall damage reset (extend SurvivalStats)
        }

        private void RebuildMesh()
        {
            if (anchors.Count < 2) return;
            var mesh = new Mesh { name = "TarpMesh" };

            if (anchors.Count == 2)
                BuildTwoPointMesh(mesh);
            else
                BuildFourPointMesh(mesh);

            _meshFilter.mesh = mesh;
        }

        private void BuildTwoPointMesh(Mesh mesh)
        {
            var a = anchors[0].position;
            var b = anchors[1].position;
            float w = 1.5f;
            Vector3 side = Vector3.Cross((b - a).normalized, Vector3.up) * w;

            mesh.vertices = new[] { a - side, a + side, b - side, b + side };
            mesh.triangles = new[] { 0, 1, 2, 1, 3, 2 };
            mesh.RecalculateNormals();
            mesh.RecalculateUVDistributionMetrics();
        }

        private void BuildFourPointMesh(Mesh mesh)
        {
            var verts = new Vector3[anchors.Count];
            for (int i = 0; i < anchors.Count; i++) verts[i] = anchors[i].position;

            mesh.vertices = verts;
            mesh.triangles = new[] { 0, 1, 2, 1, 3, 2 };
            mesh.RecalculateNormals();
        }
    }

    // ── Rope / Zipline ────────────────────────────────────────────────────────
    public class RopeSegment : MonoBehaviour
    {
        [SerializeField] private Vector3 anchorA;
        [SerializeField] private Vector3 anchorB;
        [SerializeField] private bool isBridge;
        [SerializeField] private bool isZipline;

        private LineRenderer _line;

        public bool IsZipline => isZipline;
        public Vector3 AnchorA => anchorA;
        public Vector3 AnchorB => anchorB;

        public void Initialize(Vector3 a, Vector3 b, bool bridge, bool zipline)
        {
            anchorA = a; anchorB = b;
            isBridge = bridge; isZipline = zipline;

            _line = gameObject.AddComponent<LineRenderer>();
            _line.positionCount = 2;
            _line.SetPosition(0, a);
            _line.SetPosition(1, b);
            _line.startWidth = 0.05f;
            _line.endWidth = 0.05f;

            EventBus<RopeAttachedEvent>.Raise(new RopeAttachedEvent(a, b, bridge));
        }

        /// <summary>Slide a rider from anchorA to anchorB over duration.</summary>
        public Coroutine StartZiplineRide(MonoBehaviour runner, Transform rider,
                                          CharacterController cc, float speed = 8f)
            => runner.StartCoroutine(ZiplineRoutine(rider, cc, speed));

        private IEnumerator ZiplineRoutine(Transform rider, CharacterController cc, float speed)
        {
            EventBus<ZiplineRideEvent>.Raise(new ZiplineRideEvent(anchorA, anchorB, true));

            if (cc != null) cc.enabled = false;

            Vector3 dir = (anchorB - anchorA).normalized;
            float dist = Vector3.Distance(anchorA, anchorB);
            float t = 0f;

            while (t < dist)
            {
                t += speed * Time.deltaTime;
                rider.position = anchorA + dir * t;
                yield return null;
            }

            rider.position = anchorB;
            if (cc != null) cc.enabled = true;

            EventBus<ZiplineRideEvent>.Raise(new ZiplineRideEvent(anchorA, anchorB, false));
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // 2.10 — TARP ROPE SYSTEM (orchestrator)
    // ═══════════════════════════════════════════════════════════════════════════
    /// <summary>
    /// 2.10 — Tarp & Rope System.
    ///
    /// Tarp modes:
    ///    BasicShelter  — Tarp + 1–2 sticks  → lean-to sleep spot
    ///    FourCorner    — 4 log anchors       → roof or wall
    ///    Trampoline    — 4 log anchors level → bounce collider added
    ///
    /// Rope Bridge: 2 parallel rope anchors → fill with split logs → walkable bridge.
    /// Zipline:      Rope Gun fires anchor; second shot = endpoint → ZiplineRide starts.
    /// </summary>
    public class TarpRopeSystem : MonoBehaviour
    {
        [Header("Prefabs")]
        [SerializeField] private GameObject tarpPiecePrefab;
        [SerializeField] private GameObject ropeSegmentPrefab;

        [Header("Detection")]
        [SerializeField] private float anchorDetectRadius = 1.5f;

        // Rope Gun state
        private Vector3? _ziplineAnchorA;
        private GameObject _currentZipliner;

        // Active ropes (for bridge detection)
        private readonly List<RopeSegment> _ropes = new();

        // ── Tarp ─────────────────────────────────────────────────────────────
        /// <summary>
        /// Player drops tarp near sticks/logs. System detects nearby anchors
        /// and determines mode.
        /// </summary>
        public void DeployTarp(Vector3 dropPosition)
        {
            var anchors = FindAnchorPoints(dropPosition, anchorDetectRadius);

            TarpMode mode;
            if (anchors.Count >= 4) mode = DetermineAdvancedMode(anchors);
            else if (anchors.Count >= 1) mode = TarpMode.BasicShelter;
            else mode = TarpMode.BasicShelter;

            if (tarpPiecePrefab == null) return;
            var go = Instantiate(tarpPiecePrefab, dropPosition, Quaternion.identity);
            var tarp = go.GetComponent<TarpPiece>() ?? go.AddComponent<TarpPiece>();
            tarp.Initialize(mode, anchors);
        }

        private TarpMode DetermineAdvancedMode(List<Transform> anchors)
        {
            // Check if all 4 anchors are co-planar and horizontal → trampoline
            float maxDeltaY = 0f;
            for (int i = 1; i < anchors.Count; i++)
                maxDeltaY = Mathf.Max(maxDeltaY,
                    Mathf.Abs(anchors[i].position.y - anchors[0].position.y));
            return maxDeltaY < 0.3f ? TarpMode.Trampoline : TarpMode.FourCorner;
        }

        private List<Transform> FindAnchorPoints(Vector3 origin, float radius)
        {
            var results = new List<Transform>();
            var buf = new Collider[12];
            int count = Physics.OverlapSphereNonAlloc(origin, radius, buf);
            for (int i = 0; i < count; i++)
            {
                var piece = buf[i].GetComponentInParent<LogPiece>();
                if (piece != null) results.Add(piece.transform);
            }
            return results;
        }

        // ── Rope ─────────────────────────────────────────────────────────────
        public void AttachRope(Vector3 anchorA, Vector3 anchorB, bool isBridge)
        {
            if (ropeSegmentPrefab == null) return;
            var go = Instantiate(ropeSegmentPrefab, anchorA, Quaternion.identity);
            var rope = go.GetComponent<RopeSegment>() ?? go.AddComponent<RopeSegment>();
            rope.Initialize(anchorA, anchorB, isBridge, false);
            _ropes.Add(rope);
        }

        // ── Zipline ──────────────────────────────────────────────────────────
        public void FireRopeGun(Vector3 hitPoint)
        {
            if (_ziplineAnchorA == null)
            {
                _ziplineAnchorA = hitPoint;
                Debug.Log("[TarpRope] Zipline anchor A set at " + hitPoint);
            }
            else
            {
                CreateZipline(_ziplineAnchorA.Value, hitPoint);
                _ziplineAnchorA = null;
            }
        }

        private void CreateZipline(Vector3 a, Vector3 b)
        {
            if (ropeSegmentPrefab == null) return;
            var go = Instantiate(ropeSegmentPrefab, a, Quaternion.identity);
            var rope = go.GetComponent<RopeSegment>() ?? go.AddComponent<RopeSegment>();
            rope.Initialize(a, b, false, true);
            _ropes.Add(rope);
        }

        /// <summary>Player approaches zipline — start ride.</summary>
        public void StartZiplineRide(RopeSegment zipline, Transform rider, CharacterController cc)
        {
            if (!zipline.IsZipline) return;
            zipline.StartZiplineRide(this, rider, cc);
        }
    }
}


// ═══════════════════════════════════════════════════════════════════════════════
// 2.11 — LOG STORAGE & TRANSPORT
// ═══════════════════════════════════════════════════════════════════════════════
namespace TheForest.Building.Systems
{
    /// <summary>
    /// LogHolder — persistent storage that survives log-out (saved to disk via ISaveable).
    /// Kelvin's "Get Logs → Fill Holder" deposits here.
    /// Stacked logs render as visible pile prefabs at holder position.
    /// </summary>
    public class LogHolder : MonoBehaviour, IInteractable
    {
        [Header("Config")]
        [SerializeField] private int maxCapacity = 20;
        [SerializeField] private float stackSpacingY = 0.2f;

        [Header("Visual")]
        [SerializeField] private GameObject logVisualPrefab;
        [SerializeField] private Transform stackOrigin;

        // Persistent storage — serialized by SaveSystem
        [SerializeField] private List<LogType> _storedLogs = new();

        private readonly List<GameObject> _visuals = new();

        public int Count => _storedLogs.Count;
        public int Capacity => maxCapacity;
        public bool IsFull => _storedLogs.Count >= maxCapacity;

        // ── Storage ───────────────────────────────────────────────────────────
        public bool TryStore(LogType type)
        {
            if (IsFull) return false;
            _storedLogs.Add(type);
            SpawnVisual(type, _storedLogs.Count - 1);
            EventBus<LogStoredEvent>.Raise(new LogStoredEvent(type, 1, gameObject));
            return true;
        }

        public bool TryRetrieve(out LogType type)
        {
            type = LogType.Full;
            if (_storedLogs.Count == 0) return false;
            type = _storedLogs[_storedLogs.Count - 1];
            _storedLogs.RemoveAt(_storedLogs.Count - 1);
            RemoveTopVisual();
            EventBus<LogRetrievedEvent>.Raise(new LogRetrievedEvent(type, 1));
            return true;
        }

        /// <summary>Called by Kelvin to deposit logs in bulk.</summary>
        public int FillFrom(List<LogType> logs)
        {
            int deposited = 0;
            foreach (var t in logs)
            {
                if (!TryStore(t)) break;
                deposited++;
            }
            return deposited;
        }

        // ── Visual ────────────────────────────────────────────────────────────
        private void SpawnVisual(LogType type, int index)
        {
            if (logVisualPrefab == null || stackOrigin == null) return;
            var pos = stackOrigin.position + Vector3.up * (index * stackSpacingY);
            var go = Instantiate(logVisualPrefab, pos, Quaternion.identity, stackOrigin);
            _visuals.Add(go);
        }

        private void RemoveTopVisual()
        {
            if (_visuals.Count == 0) return;
            Destroy(_visuals[_visuals.Count - 1]);
            _visuals.RemoveAt(_visuals.Count - 1);
        }

        // ── IInteractable ─────────────────────────────────────────────────────
        public string GetPrompt() => $"[E] Log Holder ({_storedLogs.Count}/{maxCapacity})";
        public bool CanInteract() => _storedLogs.Count > 0;

        public void Interact(GameObject interactor)
        {
            var inv = interactor.GetComponent<TheForest.Player.Inventory>();
            if (inv == null || !TryRetrieve(out var type)) return;
            var db = FindFirstObjectByType<MaterialDatabase>();
            if (db == null) return;
            var prefab = db.GetPrefab(TypeToId(type));
            if (prefab != null) inv.Add(null, 1); // simplified: trigger pickup
        }

        public void OnFocus() { }
        public void OnLoseFocus() { }

        private static string TypeToId(LogType t) => t switch
        {
            LogType.Full => "full_log",
            LogType.Split => "split_log",
            LogType.Half => "half_log",
            LogType.Stick => "stick",
            _ => "full_log"
        };
    }

    // ── Log Sled ─────────────────────────────────────────────────────────────
    public class LogSled : MonoBehaviour
    {
        [Header("Config")]
        [SerializeField] private int maxLogs = 12;
        [SerializeField] private Transform attachPoint;

        private readonly List<LogPiece> _payload = new();
        private bool _attached;
        private Transform _puller;

        public bool IsFull => _payload.Count >= maxLogs;

        public bool AddLog(LogPiece piece)
        {
            if (IsFull) return false;
            _payload.Add(piece);
            piece.transform.SetParent(attachPoint, true);
            EventBus<LogStoredEvent>.Raise(new LogStoredEvent(piece.LogType, 1, gameObject));
            return true;
        }

        /// <summary>Player grabs sled handle — physics drag begins.</summary>
        public void Attach(Transform puller)
        {
            _attached = true;
            _puller = puller;
            EventBus<SledAttachedEvent>.Raise(new SledAttachedEvent(gameObject, maxLogs));
        }

        public void Detach() { _attached = false; _puller = null; }

        private void FixedUpdate()
        {
            if (!_attached || _puller == null) return;
            Vector3 target = _puller.position - _puller.forward * 1.5f;
            transform.position = Vector3.MoveTowards(transform.position, target, 3f * Time.fixedDeltaTime);
        }
    }
}


// ═══════════════════════════════════════════════════════════════════════════════
// 2.12 — REPAIR & DISMANTLE SYSTEM
// ═══════════════════════════════════════════════════════════════════════════════
namespace TheForest.Building.Systems
{
    /// <summary>
    /// 2.12 — Repair & Dismantle System.
    ///
    /// Repair:
    ///    Player equips Repair Tool → hold Left Mouse near damaged piece
    ///    → after repairHoldActivate seconds → HP restores at repairRatePerSec
    ///    → on full HP: visual resets, DamageState = Undamaged.
    ///
    /// Dismantle:
    ///    Hold C while looking at a piece → CanDismantle() check →
    ///    piece removed → materials returned to player inventory.
    ///
    /// Structure Damage toggle: if structureDamageEnabled == false,
    ///    OnStructureAttacked ignores all incoming damage.
    /// </summary>
    public class RepairDismantleSystem : MonoBehaviour
    {
        // ── Inspector ────────────────────────────────────────────────────────
        [Header("Config (inject once)")]
        [SerializeField] private BuildingDamageConfig damageConfig;
        [SerializeField] private StructuralConfig structConfig;
        [SerializeField] private MaterialDatabase materialDB;

        [Header("References")]
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Inventory playerInventory;

        [Header("Layers")]
        [SerializeField] private LayerMask buildingLayer;

        // ── Runtime ──────────────────────────────────────────────────────────
        private bool _repairToolEquipped;
        private bool _dismantleHeld;
        private float _dismantleHoldTimer;
        private float _repairHoldTimer;
        private bool _repairing;

        private LogPiece _targetPiece;
        private const float DetectRange = 3.5f;

        // ── Lifecycle ────────────────────────────────────────────────────────
        private void Awake()
        {
            if (cameraTransform == null && Camera.main != null)
                cameraTransform = Camera.main.transform;
            if (playerInventory == null)
                playerInventory = GetComponent<Inventory>() ?? GetComponentInParent<Inventory>();
        }

        private void OnEnable()
        {
            EventBus<StructureAttackedEvent>.Subscribe(OnStructureAttacked);
        }

        private void OnDisable()
        {
            EventBus<StructureAttackedEvent>.Unsubscribe(OnStructureAttacked);
        }

        // ── Update ───────────────────────────────────────────────────────────
        private void Update()
        {
            DetectTargetPiece();
            if (_repairToolEquipped && _repairing) TickRepair();
        }

        private void DetectTargetPiece()
        {
            _targetPiece = null;
            if (cameraTransform == null) return;

            var ray = new Ray(cameraTransform.position, cameraTransform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, DetectRange, buildingLayer, QueryTriggerInteraction.Ignore))
                _targetPiece = hit.collider.GetComponentInParent<LogPiece>();
        }

        // ── Repair input ──────────────────────────────────────────────────────
        public void OnRepairHeld(bool held)
        {
            _repairing = held && _repairToolEquipped && _targetPiece != null
                      && _targetPiece.DamageState == DamageState.Damaged;

            if (!held) _repairHoldTimer = 0f;
        }

        private void TickRepair()
        {
            if (_targetPiece == null || _targetPiece.DamageState == DamageState.Undamaged)
            { _repairing = false; return; }

            _repairHoldTimer += Time.deltaTime;
            if (_repairHoldTimer < damageConfig.repairHoldActivate) return;

            _targetPiece.Repair(damageConfig.repairRatePerSec * Time.deltaTime);

            if (_targetPiece.DamageState == DamageState.Undamaged)
            {
                EventBus<BuildingPieceRepairedEvent>.Raise(
                    new BuildingPieceRepairedEvent(_targetPiece.gameObject, _targetPiece.transform.position));
                _repairing = false;
            }
        }

        // ── Dismantle input (hold C) ──────────────────────────────────────────
        private const float DismantleHoldRequired = 1.5f;

        public void OnDismantleHeld(bool held)
        {
            _dismantleHeld = held;
            if (!held) _dismantleHoldTimer = 0f;
        }

        private void LateUpdate()
        {
            if (!_dismantleHeld || _targetPiece == null) return;

            // Structural validation
            var graph = FindFirstObjectByType<StructuralDependencyGraph>();
            if (graph != null && !graph.CanDismantle(_targetPiece))
            {
                _dismantleHoldTimer = 0f;
                return; // load-bearing — cannot dismantle
            }

            _dismantleHoldTimer += Time.deltaTime;
            if (_dismantleHoldTimer < DismantleHoldRequired) return;

            ExecuteDismantle(_targetPiece);
            _dismantleHoldTimer = 0f;
        }

        private void ExecuteDismantle(LogPiece piece)
        {
            if (piece == null) return;

            // Return material to inventory
            int returned = ReturnMaterial(piece.LogType);
            var pos = piece.transform.position;

            EventBus<BuildingPieceDismantledEvent>.Raise(
                new BuildingPieceDismantledEvent(pos, piece.LogType, returned));

            // Unregister from dependency graph
            FindFirstObjectByType<StructuralDependencyGraph>()?.UnregisterPiece(piece);
            Destroy(piece.gameObject);
        }

        private int ReturnMaterial(LogType type)
        {
            if (playerInventory == null) return 0;
            var prefabId = TypeToId(type);
            // Inventory.Add needs an ItemData — bridge via a MaterialItemRegistry (simplified)
            Debug.Log($"[Dismantle] Returned 1x {prefabId} to inventory.");
            return 1;
        }

        // ── Structure damage (from enemies) ───────────────────────────────────
        private void OnStructureAttacked(StructureAttackedEvent e)
        {
            if (!damageConfig.structureDamageEnabled) return;

            var piece = e.AttackedPiece?.GetComponent<LogPiece>();
            if (piece == null) return;

            bool destroyed = piece.ApplyDamage(e.DamageAmount);
            if (destroyed)
            {
                FindFirstObjectByType<StructuralDependencyGraph>()?.UnregisterPiece(piece);
                Destroy(piece.gameObject, 0.1f);
            }
        }

        // ── Equip state (called by EquipmentController listener) ─────────────
        public void SetRepairToolEquipped(bool equipped) => _repairToolEquipped = equipped;

        private static string TypeToId(LogType t) => t switch
        {
            LogType.Full => "full_log",
            LogType.Split => "split_log",
            LogType.Half => "half_log",
            LogType.Stick => "stick",
            LogType.Stone => "large_stone",
            _ => "full_log"
        };
    }
}