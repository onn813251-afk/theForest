using System;
using UnityEngine;
using TheForest.Interaction;
using TheForest.Items;
using TheForest.Player;

namespace TheForest.AI
{
    /// <summary>
    /// Máu động vật + nhận đòn (IChoppable: dùng lại hệ rìu/vũ khí, giáo ném).
    /// Chết -> rơi loot (thịt/da/đầu) + spawn corpse Animal (hút Starving/Skinny).
    /// Nhiều con chết 1 đòn (Rabbit/Fish/Lizard) -> đặt maxHealth thấp.
    /// </summary>
    [RequireComponent(typeof(AnimalAI))]
    public class AnimalHealth : MonoBehaviour, IChoppable
    {
        [Header("Máu")]
        [SerializeField] private float maxHealth = 20f;
        [SerializeField] private float health = 20f;

        [Header("Loot")]
        [SerializeField] private ItemData meatItem;   // fresh meat
        [SerializeField] private int meatAmount = 1;
        [SerializeField] private ItemData hideItem;   // da (skin)
        [SerializeField] private int hideAmount = 0;
        [SerializeField] private ItemData headItem;   // đầu (trophy) - tùy chọn
        [SerializeField] private GameObject lootPickupPrefab;

        [Header("Xác")]
        [SerializeField] private GameObject animalCorpsePrefab; // CannibalCorpse Kind=Animal

        private AnimalAI _ai;
        public bool IsDead { get; private set; }
        public event Action OnDeath;

        private void Awake()
        {
            _ai = GetComponent<AnimalAI>();
            health = maxHealth;
        }

        // ===================== IChoppable =====================
        public bool CanBeChopped() => !IsDead;

        public bool ApplyChop(float damage, Transform attacker)
        {
            if (IsDead) return false;
            health = Mathf.Max(0f, health - damage);

            // Bị đánh -> hoảng chạy (trừ Boar có thể phản công)
            _ai.OnHurt(attacker);

            if (health <= 0f) { Die(attacker); return true; }
            return false;
        }

        private void Die(Transform killer)
        {
            IsDead = true;
            OnDeath?.Invoke();
            _ai.OnDeath();

            DropLoot();

            if (animalCorpsePrefab != null)
                Instantiate(animalCorpsePrefab, transform.position, transform.rotation);

            Destroy(gameObject, 0.2f);
        }

        private void DropLoot()
        {
            SpawnLoot(meatItem, meatAmount);
            SpawnLoot(hideItem, hideAmount);
            SpawnLoot(headItem, 1);
        }

        private void SpawnLoot(ItemData item, int amount)
        {
            if (item == null || amount <= 0 || lootPickupPrefab == null) return;
            Vector3 pos = transform.position + Vector3.up * 0.3f
                + new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), 0f, UnityEngine.Random.Range(-0.6f, 0.6f));
            var go = Instantiate(lootPickupPrefab, pos, Quaternion.identity);
            var pickup = go.GetComponent<ItemPickup>();
            if (pickup != null) pickup.Configure(item, amount);
        }

        // Cho bẫy giết trực tiếp
        public void KillByTrap()
        {
            if (IsDead) return;
            health = 0f;
            Die(null);
        }
    }
}
