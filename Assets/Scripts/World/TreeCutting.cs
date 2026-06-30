using UnityEngine;
using TheForest.Interaction;

namespace TheForest.World
{
    public class TreeCutting : MonoBehaviour, IInteractable, IChoppable
    {
        [Header("Sức bền cây")]
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private float currentHealth = 100f;

        [Header("Loại cây")]
        [SerializeField] private bool isSmallTree;

        [Header("Model & vật lý đổ")]
        [SerializeField] private GameObject standingModel;
        [SerializeField] private GameObject stumpModel;
        [SerializeField] private GameObject fallingLogPrefab;
        [SerializeField] private float fallForce = 6f;
        [SerializeField] private float fallenLogLifetime = 20f;

        [Header("Loot rơi ra")]
        [SerializeField] private Items.ItemData logItem;
        [SerializeField] private Items.ItemData stickItem;
        [SerializeField] private int logAmount = 3;
        [SerializeField] private int stickAmount = 2;
        [SerializeField] private GameObject lootPickupPrefab;

        public TreeState State { get; private set; } = TreeState.Standing;

        private void Awake()
        {
            currentHealth = maxHealth;
        }

        // ===================== IInteractable =====================
        public void Interact(GameObject interactor)
        {
            if (State != TreeState.Standing) return;

            var swinger = interactor.GetComponent<TheForest.Player.WeaponSwinger>();
            if (swinger == null)
            {
                Debug.LogWarning("[TreeCutting] Không tìm thấy thành phần WeaponSwinger trên người chơi tương tác.");
                return;
            }

            swinger.RequestSwing(this);
        }

        public string GetPrompt()
        {
            return "Chặt cây";
        }

        public bool CanInteract()
        {
            return State == TreeState.Standing;
        }

        public void OnFocus()
        {
        }

        public void OnLoseFocus()
        {
        }

        // ===================== IChoppable =====================
        public bool CanBeChopped()
        {
            return State == TreeState.Standing;
        }

        public bool ApplyChop(float damage, Transform attacker)
        {
            if (State != TreeState.Standing) return false;
            currentHealth = Mathf.Max(0f, currentHealth - damage);
            if (currentHealth <= 0f)
            {
                FellTree(attacker);
                return true;   // nhát hạ gục
            }
            return false;
        }


        private void FellTree(Transform attacker)
        {
            State = TreeState.Stump; // Chuyển sang trạng thái gốc cây chuẩn theo Enum gốc của dự án

            if (standingModel != null) standingModel.SetActive(false);
            if (stumpModel != null) stumpModel.SetActive(true);

            if (fallingLogPrefab != null)
            {
                GameObject fallingLog = Instantiate(fallingLogPrefab, transform.position, transform.rotation);
                Rigidbody rb = fallingLog.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    Vector3 fallDirection = (transform.position - attacker.position).normalized;
                    fallDirection.y = 0f;
                    rb.AddForce(fallDirection * fallForce, ForceMode.Impulse);
                }
                Destroy(fallingLog, fallenLogLifetime);
            }

            SpawnLoot();
        }

        private void SpawnLoot()
        {
            if (lootPickupPrefab == null) return;

            // Sinh ra Khúc gỗ (Log) ngoài thế giới
            for (int i = 0; i < logAmount; i++)
            {
                Vector3 spawnOffset = new Vector3(Random.Range(-1f, 1f), 0.5f, Random.Range(-1f, 1f));
                Instantiate(lootPickupPrefab, transform.position + spawnOffset, Quaternion.identity);
            }

            // Sinh ra Cành cây (Stick) ngoài thế giới - Giải quyết triệt để cảnh báo CS0414
            for (int i = 0; i < stickAmount; i++)
            {
                Vector3 spawnOffset = new Vector3(Random.Range(-0.5f, 0.5f), 0.2f, Random.Range(-0.5f, 0.5f));
                Instantiate(lootPickupPrefab, transform.position + spawnOffset, Quaternion.identity);
            }
        }

        /// <summary>
        /// Phương thức hồi sinh cây phục vụ đồng bộ cho hệ thống TreeRegrowManager gọi qua mỗi chu kỳ ngày mới.
        /// </summary>
        public void Regrow()
        {
            State = TreeState.Standing;
            currentHealth = maxHealth;

            if (standingModel != null) standingModel.SetActive(true);
            if (stumpModel != null) stumpModel.SetActive(false);

            Debug.Log($"[Tree] {gameObject.name} đã được hệ thống hồi sinh thành công về trạng thái cổ thụ đứng thẳng!");
        }
    }
}