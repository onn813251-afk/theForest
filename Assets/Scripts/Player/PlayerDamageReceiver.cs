using UnityEngine;
using TheForest.Interaction;

namespace TheForest.Player
{
    /// <summary>
    /// Cổng nhận damage của player. Cho đòn đi qua PlayerBlock trước,
    /// rồi mới trừ máu qua SurvivalStats. AI gọi DealDamage (IDamageable).
    /// </summary>
    [RequireComponent(typeof(SurvivalStats))]
    public class PlayerDamageReceiver : MonoBehaviour, IDamageable
    {
        [SerializeField] private SurvivalStats stats;
        [SerializeField] private PlayerBlock block;
        [SerializeField] private TheForest.UI.HitFeedbackUI hitFeedback; // flash đỏ (tùy chọn)

        private void Awake()
        {
            if (stats == null) stats = GetComponent<SurvivalStats>();
            if (block == null) block = GetComponent<PlayerBlock>();
        }

        public void DealDamage(float amount, Vector3 hitDirection,
                               Transform attacker, bool isCreepyMutant)
        {
            float finalDamage = amount;
            if (block != null)
                finalDamage = block.ProcessIncoming(amount, hitDirection, attacker, isCreepyMutant);

            if (finalDamage > 0f)
            {
                stats.ApplyDamage(finalDamage);
                if (hitFeedback != null) hitFeedback.Flash(new Color(0.7f, 0f, 0f, 0.3f)); // máu đỏ
            }
        }
    }
}
