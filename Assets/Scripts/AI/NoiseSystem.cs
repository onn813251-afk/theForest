using System.Collections.Generic;
using UnityEngine;

namespace TheForest.AI
{
    /// <summary>
    /// Bus tiếng động đơn giản: player gọi EmitNoise khi sprint/chặt cây/bắn,
    /// mọi CannibalAI đã đăng ký sẽ tự kiểm tra có nghe thấy không.
    /// </summary>
    public static class NoiseSystem
    {
        private static readonly List<CannibalAI> _listeners = new List<CannibalAI>();

        private static readonly List<AnimalAI> _animals = new List<AnimalAI>();

        public static void Register(CannibalAI ai)
        {
            if (ai != null && !_listeners.Contains(ai)) _listeners.Add(ai);
        }
        public static void Unregister(CannibalAI ai) => _listeners.Remove(ai);

        /// <summary>loudness: 1 = bình thường (chặt cây), &gt;1 to hơn, &lt;1 nhỏ (đi bộ).</summary>
        public static void EmitNoise(Vector3 position, float loudness = 1f)
        {
            for (int i = _listeners.Count - 1; i >= 0; i--)
            {
                if (_listeners[i] == null) { _listeners.RemoveAt(i); continue; }
                _listeners[i].HearNoise(position, loudness);
                if (_animals[i] == null) { _animals.RemoveAt(i); continue; }
                _animals[i].HearNoise(position, loudness);
            }
        }
        public static void RegisterAnimal(AnimalAI a)
        { if (a != null && !_animals.Contains(a)) _animals.Add(a); }
        public static void UnregisterAnimal(AnimalAI a) => _animals.Remove(a);


    }
}