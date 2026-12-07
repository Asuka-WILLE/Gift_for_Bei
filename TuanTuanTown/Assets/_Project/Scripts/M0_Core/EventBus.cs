using System;
using System.Collections.Generic;
using UnityEngine;

namespace TuanTuanTown.Core
{
    /// <summary>
    /// Lightweight, decoupled pub/sub EventBus for inter-module communication.
    /// Keeps M1_Camera, M2_TuanziVisual, M4_GridBuilding, and M6_EconomyProd completely decoupled.
    /// </summary>
    public static class EventBus
    {
        private static readonly Dictionary<Type, List<Delegate>> Subscribers = new Dictionary<Type, List<Delegate>>();

        public static void Subscribe<TEvent>(Action<TEvent> handler) where TEvent : struct
        {
            if (handler == null) return;
            var type = typeof(TEvent);
            if (!Subscribers.TryGetValue(type, out var list))
            {
                list = new List<Delegate>(4);
                Subscribers[type] = list;
            }

            if (!list.Contains(handler))
            {
                list.Add(handler);
            }
        }

        public static void Unsubscribe<TEvent>(Action<TEvent> handler) where TEvent : struct
        {
            if (handler == null) return;
            var type = typeof(TEvent);
            if (!Subscribers.TryGetValue(type, out var list)) return;

            list.Remove(handler);
            if (list.Count == 0)
            {
                Subscribers.Remove(type);
            }
        }

        public static void Publish<TEvent>(TEvent evt) where TEvent : struct
        {
            var type = typeof(TEvent);
            if (!Subscribers.TryGetValue(type, out var list) || list.Count == 0) return;

            // Iterate backwards over a lightweight copy only when needed; simple backwards loop handles self-unsub safely.
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (i < list.Count && list[i] is Action<TEvent> action)
                {
                    try
                    {
                        action.Invoke(evt);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogException(ex);
                    }
                }
            }
        }

        public static void ClearAll()
        {
            Subscribers.Clear();
        }
    }
}
