using System;
using UnityEngine;

namespace TheForest.Core.Events
{
    /// <summary>
    /// Nền tảng SO Event Channel dùng chung toàn project (Hipple style, delegate-based).
    /// Mọi hệ thống publish/subscribe qua đây, KHÔNG gọi thẳng nhau (no Manager-to-Manager).
    /// </summary>
    public abstract class EventChannelSO<T> : ScriptableObject
    {
        private event Action<T> OnRaised;
        public void Raise(T payload) => OnRaised?.Invoke(payload);
        public void Register(Action<T> c) => OnRaised += c;
        public void Unregister(Action<T> c) => OnRaised -= c;
    }

    public abstract class EventChannelSO<T1, T2> : ScriptableObject
    {
        private event Action<T1, T2> OnRaised;
        public void Raise(T1 a, T2 b) => OnRaised?.Invoke(a, b);
        public void Register(Action<T1, T2> c) => OnRaised += c;
        public void Unregister(Action<T1, T2> c) => OnRaised -= c;
    }

    /// <summary>Kênh không tham số.</summary>
    public abstract class VoidEventChannelBaseSO : ScriptableObject
    {
        private event Action OnRaised;
        public void Raise() => OnRaised?.Invoke();
        public void Register(Action c) => OnRaised += c;
        public void Unregister(Action c) => OnRaised -= c;
    }
}
