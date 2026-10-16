using System;
using UnityEngine;

namespace HollowLaws.Game.Player
{
    /// <summary>
    /// The player's yes or no to voice chat (lead QA 2026-10-16: Android's "allow recording?" dialog at match start stayed
    /// over the game). The game asks first with its own card in a friends lobby ("your crew hears you; the Matron hears loud
    /// voices; nothing is recorded"), and only on ALLOW does it ask the OS. Declined or no microphone: voice is listen-only,
    /// no retries; Settings can ask again. Quick match with strangers keeps the microphone off by default (rule 12).
    /// </summary>
    public static class VoiceConsent
    {
        public const string Key = "hl.voice.consent.v1";
        public enum State { NotAsked = 0, Allowed = 1, Declined = 2 }

        public static State Current
        {
            get => (State)PlayerPrefs.GetInt(Key, 0);
            private set { PlayerPrefs.SetInt(Key, (int)value); PlayerPrefs.Save(); }
        }

        public static bool Asked => Current != State.NotAsked;
        public static bool Allowed => Current == State.Allowed;

        /// <summary>Raised when the answer changes (Settings, the lobby card).</summary>
        public static event Action Changed;

        /// <summary>ALLOW: remember it, then ask the OS (Android). <paramref name="done"/> gets whether the OS agreed.</summary>
        public static void Allow(Action<bool> done = null)
        {
            Current = State.Allowed;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
            {
                var cb = new UnityEngine.Android.PermissionCallbacks();
                cb.PermissionGranted += _ => { Changed?.Invoke(); done?.Invoke(true); };
                cb.PermissionDenied += _ => { Current = State.Declined; Changed?.Invoke(); done?.Invoke(false); };
#pragma warning disable CS0618
                cb.PermissionDeniedAndDontAskAgain += _ => { Current = State.Declined; Changed?.Invoke(); done?.Invoke(false); };
#pragma warning restore CS0618
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone, cb);
                return;
            }
#endif
            Changed?.Invoke();
            done?.Invoke(true);
        }

        /// <summary>NOT NOW, or switched off in Settings.</summary>
        public static void Decline()
        {
            Current = State.Declined;
            Changed?.Invoke();
        }

        /// <summary>Tests: forget the answer.</summary>
        public static void ResetForTests() { PlayerPrefs.DeleteKey(Key); Changed?.Invoke(); }
    }
}
