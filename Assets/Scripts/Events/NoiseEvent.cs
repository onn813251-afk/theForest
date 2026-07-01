using Companion.Events;
using UnityEngine;

namespace TheForest.Core.Events
{
    /// <summary>
    /// Sự kiện tiếng động phát ra trong thế giới. Ai nghe được là do người nghe tự quyết
    /// (dựa trên khoảng cách & hearingRadius riêng), không phải nguồn phát quyết định.
    /// </summary>
    public readonly struct NoiseEvent
    {
        public readonly Vector3 Position;
        public readonly float Loudness;   // 1 = chặt cây; >1 to hơn (súng); <1 nhỏ (đi bộ)
        public readonly Transform Source; // có thể null

        public NoiseEvent(Vector3 position, float loudness, Transform source = null)
        {
            Position = position;
            Loudness = loudness;
            Source = source;
        }
    }

    [CreateAssetMenu(fileName = "Ch_Noise", menuName = "The Forest/Core/Events/Noise Channel")]
    public class NoiseEventChannelSO : EventChannelSO<NoiseEvent> { }
}
