using System;
using System.Collections.Generic;
using UnityEngine;

namespace RegressionProtocol.Core
{
    /// <summary>
    /// Global, type-safe event bus. Systems publish structs (see GameEvents.cs)
    /// and other systems subscribe without referencing each other directly.
    /// Usage:
    ///   EventBus.Subscribe&lt;GateCleared&gt;(OnGateCleared);
    ///   EventBus.Publish(new GateCleared { GateId = "old_harbor_01" });
    ///   EventBus.Unsubscribe&lt;GateCleared&gt;(OnGateCleared);
    /// </summary>
    public static class EventBus
    {
        private static readonly Dictionary<Type, Delegate> Handlers = new Dictionary<Type, Delegate>();

        public static void Subscribe<T>(Action<T> handler) where T : struct
        {
            var type = typeof(T);
            Handlers.TryGetValue(type, out var existing);
            Handlers[type] = Delegate.Combine(existing, handler);
        }

        public static void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            var type = typeof(T);
            if (!Handlers.TryGetValue(type, out var existing)) return;

            var remaining = Delegate.Remove(existing, handler);
            if (remaining == null) Handlers.Remove(type);
            else Handlers[type] = remaining;
        }

        public static void Publish<T>(T evt) where T : struct
        {
            if (!Handlers.TryGetValue(typeof(T), out var existing)) return;

            // Invoke each handler separately so one failing listener does not block the rest.
            foreach (var d in existing.GetInvocationList())
            {
                try
                {
                    ((Action<T>)d).Invoke(evt);
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                }
            }
        }

        /// <summary>Removes every subscription. Called on regression and when entering Play Mode.</summary>
        public static void Clear()
        {
            Handlers.Clear();
        }

        // Enter Play Mode Options can skip domain reload, which would leave stale handlers behind.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Handlers.Clear();
        }
    }
}
