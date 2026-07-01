using Companion.Events;
using UnityEngine;

namespace TheForest.Core.Events
{
    /// <summary>Yêu cầu thay đổi aggression cục bộ theo zone. AggressionManager subscribe & xử lý.</summary>
    public readonly struct AggressionDelta
    {
        public readonly int ZoneId;
        public readonly float Amount; // dương = tăng, âm = giảm

        public AggressionDelta(int zoneId, float amount)
        {
            ZoneId = zoneId;
            Amount = amount;
        }
    }

    [CreateAssetMenu(fileName = "Ch_Aggression", menuName = "The Forest/Core/Events/Aggression Channel")]
    public class AggressionEventChannelSO : EventChannelSO<AggressionDelta> { }
}
