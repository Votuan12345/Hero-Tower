using System;
using System.Collections.Generic;

namespace HeroTower.Core
{
    public static class EventBus<T> where T : struct
    {
        // Đổi List sang HashSet
        private static readonly HashSet<Action<T>> handlers = new();
        private static readonly HashSet<Action<T>> handlersToAdd = new();
        private static readonly HashSet<Action<T>> handlersToRemove = new();

        private static int raiseCount;

        private static bool IsRaising => raiseCount > 0;

        public static void Subscribe(Action<T> handler)
        {
            if (handler == null)
                return;

            if (IsRaising)
            {
                handlersToAdd.Add(handler);
                return;
            }
            
            handlers.Add(handler);
        }

        public static void Unsubscribe(Action<T> handler)
        {
            if (handler == null)
                return;

            if (IsRaising)
            {
                handlersToRemove.Add(handler);
                return;
            }
            
            handlers.Remove(handler);
        }

        public static void Raise(T evt)
        {
            raiseCount++;
            
            foreach (var handler in handlers)
                handler.Invoke(evt);

            raiseCount--;

            if (!IsRaising)
                Flush();
        }

        private static void Flush()
        {
            foreach (var handler in handlersToRemove)
                handlers.Remove(handler);

            handlersToRemove.Clear();
            
            foreach (var handler in handlersToAdd)
                handlers.Add(handler);  

            handlersToAdd.Clear();
        }

        public static void Clear()
        {
            handlers.Clear();
            handlersToAdd.Clear();
            handlersToRemove.Clear();
        }
    }
}