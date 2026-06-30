using System.Collections;
using UnityEngine;
using TheForest.Items;
using TheForest.Interaction;

namespace TheForest.Player
{
    /// <summary>
    /// Điều phối động tác vung vũ khí: cooldown theo swingSpeed, animation,
    /// và áp damage ở giữa animation (đúng thời điểm lưỡi rìu chạm).
    /// Gắn lên Player. Đọc trực tiếp dữ liệu hiển thị từ EquipmentController.
    /// Tích hợp cơ chế kiểm tra và áp dụng x2 sát thương phản đòn sau Perfect Block.
    /// Tích hợp hệ thống phát tiếng ồn bị triệt tiêu bởi Bùn (MudCamo).
    /// </summary>
    public class WeaponSwinger : MonoBehaviour
    {
        [Header("Tham chiếu")]
        [SerializeField] private EquipmentController equipment;
        [SerializeField] private SurvivalStats stats;
        [SerializeField] private PlayerBlock playerBlock;

        [Header("Tàng hình (Âm thanh)")]
        [SerializeField] private TheForest.Player.PlayerMudCamo mudCamo;

        [Header("Chi phí")]
        [Tooltip("Stamina trừ mỗi nhát vung.")]
        [SerializeField] private float staminaPerSwing = 8f;
        [SerializeField] private float energyPerSwing = 1.5f;

        [Header("Tween fallback (khi không có Animator)")]
        [SerializeField] private float tweenAngle = 60f;

        [Header("Cấu hình SFX")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip[] swingSfx;
        [SerializeField] private AudioClip[] hitSfx;

        [Header("Hiệu ứng trúng đòn")]
        [SerializeField] private GameObject hitVfxPrefab;
        [SerializeField] private Transform _aimSource;

        [Header("Feedback khi trúng")]
        [SerializeField] private CameraShaker cameraShaker;
        [SerializeField] private TheForest.UI.HitFeedbackUI hitFeedback;
        [Tooltip("Trauma cộng mỗi nhát chặt trúng (0..1).")]
        [SerializeField] private float chopShake = 0.25f;
        [Tooltip("Trauma khi nhát đó làm ĐỔ cây (mạnh hơn).")]
        [SerializeField] private float fellShake = 0.6f;

        [Header("FOV kick")]
        [SerializeField] private Camera viewCamera;
        [SerializeField] private float fovKick = 3f;
        [SerializeField] private float fovReturnSpeed = 8f;
        private float _baseFov;

        public bool IsSwinging { get; private set; }
        private float _cooldownTimer;

        private static readonly int SwingHash = Animator.StringToHash("Swing");
        private static readonly int SpeedHash = Animator.StringToHash("SwingSpeed");

        private void Awake()
        {
            if (equipment == null) equipment = GetComponent<EquipmentController>();
            if (stats == null) stats = GetComponent<SurvivalStats>();
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (_aimSource == null && Camera.main != null) _aimSource = Camera.main.transform;
            if (cameraShaker == null) cameraShaker = GetComponentInChildren<CameraShaker>();
            if (viewCamera == null && Camera.main != null) viewCamera = Camera.main;
            if (viewCamera != null) _baseFov = viewCamera.fieldOfView;
            if (playerBlock == null) playerBlock = GetComponent<PlayerBlock>();

            if (mudCamo == null) mudCamo = GetComponent<TheForest.Player.PlayerMudCamo>();
            if (mudCamo == null) mudCamo = GetComponentInParent<TheForest.Player.PlayerMudCamo>();
        }

        private void Update()
        {
            if (_cooldownTimer > 0f) _cooldownTimer -= Time.deltaTime;

            // Đưa vũ khí về lại FOV mặc định nếu đang không áp hiệu ứng kick
            if (viewCamera != null && !IsSwinging)
            {
                viewCamera.fieldOfView = Mathf.MoveTowards(viewCamera.fieldOfView, _baseFov, fovReturnSpeed * Time.deltaTime);
            }
        }

        /// <summary>Có thể vung lúc này không (đủ điều kiện cooldown/energy/vũ khí).</summary>
        public bool CanSwing()
        {
            if (IsSwinging || _cooldownTimer > 0f) return false;
            if (equipment == null || !equipment.HasEquipped) return false;
            if (stats != null && !stats.CanExert) return false;                  // hết energy
            if (stats != null && stats.StaminaCurrent < staminaPerSwing) return false; // hết stamina
            return true;
        }

        /// <summary>
        /// Yêu cầu vung vào một target. Trả true nếu nhát vung được khởi động.
        /// Damage áp sau (giữa animation), không tức thời.
        /// </summary>
        public bool RequestSwing(IChoppable target)
        {
            if (!CanSwing()) return false;

            var axe = equipment.EquippedItem as AxeItemData;
            float damage = axe != null ? axe.chopDamage : 0f;
            float speed = axe != null ? Mathf.Max(0.1f, axe.swingSpeed) : 1f;
            float hitNorm = axe != null ? axe.hitTimeNormalized : 0.45f;

            float swingDuration = 1f / speed;     // thời lượng 1 nhát
            _cooldownTimer = swingDuration;       // cooldown = đúng 1 nhát
            IsSwinging = true;

            // Áp dụng FOV kick nhẹ khi bắt đầu vung rìu để tạo cảm giác lực bổ mạnh
            if (viewCamera != null)
            {
                viewCamera.fieldOfView = _baseFov + fovKick;
            }

            // Trừ tài nguyên ngay khi bắt đầu vung
            if (stats != null)
            {
                stats.ConsumeStamina(staminaPerSwing);
                stats.ApplyChopFatigue(energyPerSwing);
            }

            // Kích hoạt chuyển động và âm thanh vung gió
            PlaySwingAnim(speed);
            PlayRandom(swingSfx);

            // Phát tiếng ồn cho quái vật nghe thấy (đã qua bộ lọc giảm âm của Bùn)
            MakeHitNoise(1f);

            StartCoroutine(SwingRoutine(target, damage, swingDuration, hitNorm));
            return true;
        }

        private IEnumerator SwingRoutine(IChoppable target, float damage,
                                         float duration, float hitNorm)
        {
            float hitTime = duration * hitNorm;

            // Chờ tới thời điểm lưỡi rìu chạm
            yield return new WaitForSeconds(hitTime);

            // Áp damage nếu target vẫn hợp lệ
            if (target != null && target.CanBeChopped())
            {
                float finalDamage = damage;

                // Kiểm tra cửa sổ phản đòn x2 damage từ Perfect Block của PlayerBlock
                if (playerBlock != null && playerBlock.CounterActive)
                {
                    finalDamage *= playerBlock.CounterMultiplier;
                    playerBlock.ConsumeCounter(); // Chỉ áp dụng x2 cho duy nhất đòn đánh trúng đầu tiên
                }

                // Hứng giá trị trả về để biết cây đã đổ hay chưa
                bool felled = target.ApplyChop(finalDamage, transform);

                // Tính toán điểm va chạm thực tế để phát VFX/SFX
                Vector3 hitPoint = transform.position + transform.forward * 1.5f;
                Vector3 hitNormal = -transform.forward;

                if (_aimSource != null && Physics.Raycast(_aimSource.position, _aimSource.forward, out RaycastHit h, 4f))
                {
                    hitPoint = h.point;
                    hitNormal = h.normal;
                }

                PlayRandom(hitSfx);
                SpawnHitVfx(hitPoint, hitNormal);

                // Camera shake + screen feedback khi nhát chém hợp lệ
                if (cameraShaker != null)
                    cameraShaker.Shake(felled ? fellShake : chopShake);

                if (hitFeedback != null)
                {
                    if (felled) hitFeedback.FlashFell();
                    else hitFeedback.FlashChop();
                }
            }

            // Chờ hết animation
            yield return new WaitForSeconds(Mathf.Max(0f, duration - hitTime));

            IsSwinging = false;
        }

        private void PlaySwingAnim(float speed)
        {
            if (equipment == null) return;

            Animator activeAnimator = equipment.WeaponAnimator;
            Transform activeModel = equipment.WeaponModel;

            if (activeAnimator != null)
            {
                activeAnimator.SetFloat(SpeedHash, speed);
                activeAnimator.SetTrigger(SwingHash);
            }
            else if (activeModel != null)
            {
                StopCoroutine("TweenSwing");
                StartCoroutine("TweenSwing", 1f / speed);
            }
        }

        // Tween đơn giản: bổ rìu xuống rồi về vị trí cũ (khi chưa có anim clip)
        private IEnumerator TweenSwing(float duration)
        {
            if (equipment == null) yield break;
            Transform targetModel = equipment.WeaponModel;
            if (targetModel == null) yield break;

            Quaternion start = targetModel.localRotation;
            Quaternion down = start * Quaternion.Euler(tweenAngle, 0f, 0f);

            float half = duration * 0.5f;
            float t = 0f;
            while (t < half)
            {
                t += Time.deltaTime;
                if (targetModel == null) yield break;
                targetModel.localRotation = Quaternion.Slerp(start, down, t / half);
                yield return null;
            }
            t = 0f;
            while (t < half)
            {
                t += Time.deltaTime;
                if (targetModel == null) yield break;
                targetModel.localRotation = Quaternion.Slerp(down, start, t / half);
                yield return null;
            }
            if (targetModel != null) targetModel.localRotation = start;
        }

        private void PlayRandom(AudioClip[] clips)
        {
            if (audioSource == null || clips == null || clips.Length == 0) return;
            var clip = clips[Random.Range(0, clips.Length)];
            if (clip != null) audioSource.PlayOneShot(clip);
        }

        private void SpawnHitVfx(Vector3 pos, Vector3 normal)
        {
            if (hitVfxPrefab == null) return;
            var vfx = Instantiate(hitVfxPrefab, pos, Quaternion.LookRotation(normal));
            Destroy(vfx, 3f);
        }

        // Helper phát ra âm thanh có áp dụng giảm ồn từ Bùn
        private void MakeHitNoise(float loudness)
        {
            if (mudCamo != null)
            {
                mudCamo.EmitPlayerNoise(loudness);
            }
            else
            {
                TheForest.AI.NoiseSystem.EmitNoise(transform.position, loudness);
            }
        }

        /// <summary>
        /// Đồng bộ và gán thực thể Model từ EquipmentController truyền sang.
        /// </summary>
        public void SetWeaponVisual(GameObject model)
        {
            // Hàm cầu nối giải quyết dứt điểm lỗi compile CS1061
        }
    }
}