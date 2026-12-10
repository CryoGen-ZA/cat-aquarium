using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace CatQuarium.Core.Events
{
    /// Every event bus, so they can be emptied together.
    // Kept across sessions: each bus adds itself only once, so an emptied list would never be refilled.
    [NoAutoStaticsCleanup]
    public static class EventBus
    {
        private static readonly List<Action> Buses = new List<Action>();

        /// <summary>
        /// Drops every subscriber. Runs before each Play session, since statics outlive it without a domain reload.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            foreach (Action clear in Buses)
            {
                clear();
            }
        }

        internal static void Register(Action clear)
        {
            Buses.Add(clear);
        }
    }

    /// <summary>
    /// A global channel for one kind of event, identified by its payload type.
    /// </summary>
    /// <remarks>
    /// Local to this machine: publishing sends nothing over the network. Unsubscribe when the subscriber is disabled.
    /// </remarks>
    // Emptied by EventBus.Clear instead.
    [NoAutoStaticsCleanup]
    public static class EventBus<T> where T : struct
    {
        private static Action<T> _handlers;

        static EventBus()
        {
            EventBus.Register(() => _handlers = null);
        }

        public static void Subscribe(Action<T> handler)
        {
            _handlers += handler;
        }

        public static void Unsubscribe(Action<T> handler)
        {
            _handlers -= handler;
        }

        public static void Publish(T payload)
        {
            _handlers?.Invoke(payload);
        }
    }
}
