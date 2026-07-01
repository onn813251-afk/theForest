using Companion.Events;
using UnityEngine;

namespace TheForest.Core.Events
{
    /// <summary>Phát khi một xác vừa xuất hiện/biến mất. Người ăn xác/khiêng xác subscribe.</summary>
    [CreateAssetMenu(fileName = "Ch_CorpseSpawned", menuName = "The Forest/Core/Events/Corpse Spawned")]
    public class CorpseSpawnedChannelSO : EventChannelSO<Transform> { }
}
