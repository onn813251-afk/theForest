using UnityEngine;

// ═══════════════════════════════════════════════════════════════════════════════
// 2.1  INDICATOR CONFIG
// ═══════════════════════════════════════════════════════════════════════════════
namespace TheForest.Building.Config
{
    [CreateAssetMenu(fileName = "IndicatorConfig", menuName = "The Forest/Building/Indicator Config")]
    public class IndicatorConfig : ScriptableObject
    {
        [Header("Raycasting")]
        public float  maxRaycastDistance    = 5f;
        public float  snapDetectionRadius   = 0.8f;
        public LayerMask groundLayer        = ~0;
        public LayerMask logLayer;

        [Header("Indicator Prefabs")]
        public GameObject horizontalPrefab;   // white rectangle
        public GameObject verticalPrefab;     // white circle + dot
        public GameObject snapArrowPrefab;    // white arrow (snap direction)
        public GameObject connectionDashPrefab; // white dashed connector
        public GameObject diagonalArrowPrefab;
        public GameObject cutMarkWidthPrefab; // red dashed horizontal
        public GameObject cutMarkSplitPrefab; // red vertical line
        public GameObject invalidPrefab;      // red silhouette
        public GameObject strutPrefab;        // L-shape at corner
        public GameObject stairsPrefab;       // wavy arrow
        public GameObject doorCutPrefab;      // red column

        [Header("HDRP Decal Materials")]
        [Tooltip("Assign HDRP Decal material for surface-conforming indicators")]
        public Material decalValidMaterial;
        public Material decalInvalidMaterial;

        [Header("Update Rate")]
        [Tooltip("How many times per second the indicator raycasts")]
        public float updateRate = 30f;

        [Header("Angle Thresholds (degrees below camera horizon)")]
        [Tooltip("Camera pitch where horizontal mode activates")]
        public float horizontalModeAngle = 30f;
        [Tooltip("Camera pitch where vertical mode activates")]
        public float verticalModeAngle   = 70f;
    }
}

// ═══════════════════════════════════════════════════════════════════════════════
// 2.3  PLACEMENT CONFIG
// ═══════════════════════════════════════════════════════════════════════════════
namespace TheForest.Building.Config
{
    [CreateAssetMenu(fileName = "PlacementConfig", menuName = "The Forest/Building/Placement Config")]
    public class PlacementConfig : ScriptableObject
    {
        [Header("Snap System")]
        public float snapRadius              = 0.8f;
        public float minPlacementDistance    = 0.05f;

        [Header("Terrain Limits")]
        public float maxGroundAngle          = 45f;
        public float maxTerrainSlope         = 60f;
        public LayerMask terrainLayer        = ~0;
        public LayerMask obstacleMask        = ~0;

        [Header("Log Dimensions (meters)")]
        public float fullLogLength           = 3.0f;
        public float logRadius               = 0.20f;
        public float wallLogHeight           = 0.35f;  // vertical step per stacked log
        public float palisadeSpacing         = 0.42f;  // gap between palisade logs

        [Header("Rotation")]
        public float rotationStep            = 22.5f;  // degrees per Q/R tap

        [Header("Ghost Visual")]
        public float  ghostAlpha             = 0.50f;
        public Color  ghostValidColor        = new Color(1.0f, 1.0f, 1.0f, 0.50f);
        public Color  ghostInvalidColor      = new Color(1.0f, 0.2f, 0.2f, 0.50f);
        public string ghostShaderAlphaParam  = "_Alpha";
    }
}

// ═══════════════════════════════════════════════════════════════════════════════
// 2.5  BLUEPRINT CONFIG
// ═══════════════════════════════════════════════════════════════════════════════
namespace TheForest.Building.Config
{
    using TheForest.Building.Data;

    [CreateAssetMenu(fileName = "BlueprintConfig", menuName = "The Forest/Building/Blueprint Config")]
    public class BlueprintConfig : ScriptableObject
    {
        [Header("Ghost")]
        public Material   ghostMaterialValid;
        public Material   ghostMaterialInvalid;
        public float      ghostCheckRadius    = 0.30f;

        [Header("Placement")]
        public float      blueprintRotStep    = 90f;
        public LayerMask  overlapCheckMask;

        [Header("Material Range")]
        [Tooltip("Max distance to add materials to blueprint ghost")]
        public float      materialAddRange    = 3.0f;

        [Header("Guide Book")]
        public KeyCode    guideBookKey        = KeyCode.B;
        public KeyCode    modeToggleKey       = KeyCode.X;
        public KeyCode    rotateCCWKey        = KeyCode.Q;
        public KeyCode    rotateCWKey         = KeyCode.R;

        [Header("Registry")]
        public BlueprintData[] defaultBlueprints;  // 23 standard
        public BlueprintData[] hiddenBlueprints;   // 16 hidden (locked by default)
    }
}

// ═══════════════════════════════════════════════════════════════════════════════
// 2.6  STRUCTURAL CONFIG
// ═══════════════════════════════════════════════════════════════════════════════
namespace TheForest.Building.Config
{
    [CreateAssetMenu(fileName = "StructuralConfig", menuName = "The Forest/Building/Structural Config")]
    public class StructuralConfig : ScriptableObject
    {
        [Header("Strut System")]
        [Tooltip("Max span a single strut pair can bridge (in log-unit count)")]
        public int   maxStrutSpan                  = 5;
        [Tooltip("How many middle columns can be removed per strut pair")]
        public int   maxColumnsPerStrut             = 3;
        public float strutCornerDetectionRadius     = 0.60f;
        public float strutPlacementAngleTolerance   = 15f;   // degrees

        [Header("Stacking")]
        public int   standardWallHeight             = 6;     // logs for a standard wall
        public int   maxStackHeight                 = 20;

        [Header("Foundation")]
        public int   pillarFoundationCorners        = 4;
        public float minSplitLogsForRainBlock       = 3f;    // split logs on one frame

        [Header("Support Detection")]
        [Tooltip("Sphere radius to detect what a newly placed piece rests on")]
        public float supportDetectionRadius         = 0.35f;
        public LayerMask buildingPieceLayer;
    }
}

// ═══════════════════════════════════════════════════════════════════════════════
// 2.9  ELECTRICITY CONFIG
// ═══════════════════════════════════════════════════════════════════════════════
namespace TheForest.Building.Config
{
    [CreateAssetMenu(fileName = "ElectricityConfig", menuName = "The Forest/Building/Electricity Config")]
    public class ElectricityConfig : ScriptableObject
    {
        [Header("Solar Panel")]
        public float solarOutputWatts       = 10f;
        public float solarStartHour         = 6f;
        public float solarEndHour           = 19f;

        [Header("Battery (Large)")]
        public float batteryCapacityWh      = 50f;   // watt-hours stored
        public float batteryChargeRateW     = 8f;    // watts charged/sec
        public float batteryDischargeRateW  = 5f;    // watts drawn/sec at night

        [Header("Wire")]
        public float wireConnectionRadius   = 0.50f;
        public float minPowerThreshold      = 0.10f; // below this = off

        [Header("Consumer Costs (watts)")]
        public float lightBulbW             = 2f;
        public float spotlightW             = 8f;
        public float multiTrapW             = 5f;
        public float poweredCrossW          = 3f;
        public float spinTrapW              = 4f;
        public float boneTowerW             = 6f;
    }
}

// ═══════════════════════════════════════════════════════════════════════════════
// 2.12  BUILDING DAMAGE CONFIG
// ═══════════════════════════════════════════════════════════════════════════════
namespace TheForest.Building.Config
{
    [CreateAssetMenu(fileName = "BuildingDamageConfig", menuName = "The Forest/Building/Damage Config")]
    public class BuildingDamageConfig : ScriptableObject
    {
        [Header("Log Health")]
        public float fullLogHealth          = 100f;
        public float splitLogHealth         = 55f;
        public float stickHealth            = 25f;
        public float stoneHealth            = 220f;

        [Header("Damage Visual Threshold")]
        [Range(0.1f, 0.9f)]
        [Tooltip("Health ratio below which piece shows damage visuals")]
        public float damagedThreshold       = 0.50f;

        [Header("Incoming Damage")]
        public float cannibalSwingDamage    = 15f;
        public float mutantSwingDamage      = 35f;
        public float explosiveDamage        = 200f;
        public float fallingTreeDamage      = 80f;

        [Header("Repair Tool")]
        public float repairRatePerSec       = 30f;
        public float repairHoldActivate     = 0.5f;  // hold seconds before repair begins

        [Header("Spike Damage")]
        public float spikeDamageOnContact   = 25f;
        public float spikeDpsWhileContact   = 10f;

        [Header("Global Toggle")]
        [Tooltip("Mirror of Settings → Structure Damage toggle")]
        public bool  structureDamageEnabled = true;
    }
}

// ═══════════════════════════════════════════════════════════════════════════════
// 2.14  KELVIN BUILDING CONFIG
// ═══════════════════════════════════════════════════════════════════════════════
namespace TheForest.Building.Config
{
    [CreateAssetMenu(fileName = "KelvinBuildingConfig", menuName = "The Forest/Building/Kelvin Config")]
    public class KelvinBuildingConfig : ScriptableObject
    {
        [Header("Log Fetching")]
        public int   logsPerBasicTrip        = 2;
        public int   logsPerSledTrip         = 12;
        public float logSearchRadius         = 30f;
        public float logHolderFillRadius     = 5f;

        [Header("Blueprint Completion")]
        public float blueprintDetectRadius   = 20f;
        [Tooltip("Pause between consecutive blueprint jobs")]
        public float blueprintTransitionDelay = 1f;

        [Header("Area Clearing")]
        public float clearRadius5m           = 5f;
        public float clearRadius10m          = 10f;
        public float clearRadius20m          = 20f;

        [Header("Repair")]
        public float repairSearchRadius      = 25f;
        public float repairTimePerPiece      = 3f;

        [Header("Behaviour")]
        [Tooltip("Seconds before a new command cancels current task gracefully")]
        public float taskCancellationDelay   = 0.5f;
        [Tooltip("Seconds idle before Kelvin auto-returns to Follow state")]
        public float idleReturnFollowDelay   = 5f;
    }
}
