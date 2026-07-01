using UnityEngine;
using UnityEngine.Events;
using Companion.Data;

namespace Companion.Events
{
    public class VoidEventListener : MonoBehaviour
    {
        [SerializeField] private VoidEventChannelSO channel;
        [SerializeField] private UnityEvent response;
        private void OnEnable() { if (channel) channel.Register(OnRaised); }
        private void OnDisable() { if (channel) channel.Unregister(OnRaised); }
        private void OnRaised() => response?.Invoke();
    }

    public class CompanionStateListener : MonoBehaviour
    {
        [SerializeField] private CompanionStateChannelSO channel;
        [SerializeField] private UnityEvent<CompanionState> response;
        private void OnEnable() { if (channel) channel.Register(OnRaised); }
        private void OnDisable() { if (channel) channel.Unregister(OnRaised); }
        private void OnRaised(CompanionState s) => response?.Invoke(s);
    }

    public class CompanionDiedListener : MonoBehaviour
    {
        [SerializeField] private CompanionDiedChannelSO channel;
        [SerializeField] private UnityEvent<int, bool> response;
        private void OnEnable() { if (channel) channel.Register(OnRaised); }
        private void OnDisable() { if (channel) channel.Unregister(OnRaised); }
        private void OnRaised(int id, bool byPlayer) => response?.Invoke(id, byPlayer);
    }
}
