using System;
using System.Collections.Generic;
using UnityEngine;

namespace HollowLaws.Game.Player
{
    /// <summary>
    /// The Android back button (and Escape on a keyboard), in one place. Screens register a handler; one press asks the
    /// handlers in order (highest priority first, then the latest registered) until one says it used the press. A
    /// handler returns false when it has nothing open to close, so the press falls through to the next one.
    /// The new Input System reports Android's back key as <c>Keyboard.escapeKey</c> (activeInputHandler is the
    /// new system only, so KeyCode.Escape would never fire).
    ///
    /// Priorities in use: 200 a settings screen over a stage (closes it), 150 a card or modal a stage shows,
    /// 100 a screen's own "leave?" or the office's panels, 0 a fallback that opens a pause screen.
    /// </summary>
    public static class BackStack
    {
        private struct Entry { public Func<bool> Handler; public int Priority; public int Order; }

        private static readonly List<Entry> Entries = new List<Entry>();
        private static Func<bool>[] _snapshot = new Func<bool>[8];
        private static int _order;

        /// <summary>Register (or re-register) a handler. Keep the delegate in a field so <see cref="Remove"/> finds it.</summary>
        public static void Push(Func<bool> handler, int priority = 100)
        {
            if (handler == null) return;
            Remove(handler);
            var e = new Entry { Handler = handler, Priority = priority, Order = ++_order };
            int at = 0;
            while (at < Entries.Count && (Entries[at].Priority > priority || (Entries[at].Priority == priority && Entries[at].Order > e.Order))) at++;
            Entries.Insert(at, e);
            BackKey.Ensure();
        }

        public static void Remove(Func<bool> handler)
        {
            for (int i = Entries.Count - 1; i >= 0; i--)
                if (Entries[i].Handler == handler) Entries.RemoveAt(i);
        }

        /// <summary>One back press (the key, or a test). True when something used it.</summary>
        public static bool Press()
        {
            int n = Entries.Count;
            if (_snapshot.Length < n) _snapshot = new Func<bool>[n * 2];
            for (int i = 0; i < n; i++) _snapshot[i] = Entries[i].Handler;      // a handler may add or remove handlers
            bool used = false;
            for (int i = 0; i < n && !used; i++)
            {
                try { used = _snapshot[i](); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
            Array.Clear(_snapshot, 0, n);
            return used;
        }

        public static int Count => Entries.Count;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Entries.Clear();
            _order = 0;
        }
    }
}
