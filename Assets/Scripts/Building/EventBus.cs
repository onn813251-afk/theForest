using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheForest.Building.Core
{
    /// <summary>
    /// Generic, allocation-free, re-entrant-safe event bus.
    /// Uses 'in' parameter to avoid struct copy on Raise().
    /// Auto-resets on domain reload via RuntimeInitializeOnLoadMethod.
    /// Each TEvent is a separate static class — zero cross-contamination.
    /// </summary>
    public static class EventBus<TEvent> where TEvent : struct
    {
        static readonly List<Action<TEvent>> _handlers  = new(8);
        static readonly List<Action<TEvent>> _toAdd     = new(4);
        static readonly List<Action<TEvent>> _toRemove  = new(4);
        static bool _busy;

        /// <summary>Register a handler. Safe to call while Raise() is executing.</summary>
        public static void Subscribe(Action<TEvent> h)
        {
            if (h == null) return;
            if (_busy) { if (!_toAdd.Contains(h)) _toAdd.Add(h); return; }
            if (!_handlers.Contains(h)) _handlers.Add(h);
        }

        /// <summary>Unregister a handler. Safe to call while Raise() is executing.</summary>
        public static void Unsubscribe(Action<TEvent> h)
        {
            if (h == null) return;
            if (_busy) { if (!_toRemove.Contains(h)) _toRemove.Add(h); return; }
            _handlers.Remove(h);
        }

        /// <summary>
        /// Raise event to all subscribers.
        /// 'in' keyword avoids struct copy — pass large structs without penalty.
        /// Exceptions in one handler do not cancel remaining handlers.
        /// </summary>
        public static void Raise(in TEvent e)
        {
            _busy = true;
            for (int i = 0, n = _handlers.Count; i < n; i++)
            {
                try   { _handlers[i](e); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
            _busy = false;

            // Apply deferred mutation
            foreach (var h in _toRemove) _handlers.Remove(h);
            _toRemove.Clear();
            foreach (var h in _toAdd) { if (!_handlers.Contains(h)) _handlers.Add(h); }
            _toAdd.Clear();
        }

        public static int SubscriberCount => _handlers.Count;

        /// <summary>Called automatically on domain reload (Enter Play Mode, build, etc.).</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void DomainReset()
        {
            _handlers.Clear();
            _toAdd.Clear();
            _toRemove.Clear();
            _busy = false;
        }
    }
}
