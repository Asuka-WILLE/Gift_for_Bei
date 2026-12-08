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

        private static readonly Stack<List<Delegate>> SnapshotPool = new Stack<List<Delegate>>(4);

        private static List<Delegate> RentSnapshot(List<Delegate> source)
        {
            var snapshot = SnapshotPool.Count > 0 ? SnapshotPool.Pop() : new List<Delegate>(source.Count);
            snapshot.Clear();
            snapshot.AddRange(source);
            return snapshot;
        }

        private static void ReturnSnapshot(List<Delegate> snapshot)
        {
            snapshot.Clear();
            if (SnapshotPool.Count < 16)
            {
                SnapshotPool.Push(snapshot);
            }
        }

        public static void Publish<TEvent>(TEvent evt) where TEvent : struct
        {
            var type = typeof(TEvent);
            if (!Subscribers.TryGetValue(type, out var list) || list.Count == 0) return;

            var snapshot = RentSnapshot(list);
            try
            {
                for (int i = 0; i < snapshot.Count; i++)
                {
                    if (!(snapshot[i] is Action<TEvent> action)) continue;

                    if (action.Target is UnityEngine.Object unityTarget && unityTarget == null)
                    {
                        RemoveDelegateReference(list, action);
                        continue;
                    }

                    // Skip delegates that were unsubscribed earlier during this Publish wave.
                    if (!ContainsDelegateReference(list, action)) continue;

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
            finally
            {
                ReturnSnapshot(snapshot);
            }

            if (list.Count == 0 && Subscribers.TryGetValue(type, out var current) && ReferenceEquals(current, list))
            {
                Subscribers.Remove(type);
            }
        }

        private static bool ContainsDelegateReference(List<Delegate> list, Delegate target)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (ReferenceEquals(list[i], target) || Equals(list[i], target)) return true;
            }
            return false;
        }

        private static void RemoveDelegateReference(List<Delegate> list, Delegate target)
        {
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(list[i], target) || Equals(list[i], target))
                {
                    list.RemoveAt(i);
                }
            }
        }

        public static void ClearAll()
        {
            Subscribers.Clear();
        }
    }
}
