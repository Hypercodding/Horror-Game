using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowLaws.Game.Player
{
    /// <summary>Polls the back key once a frame (no allocation) and hands presses to <see cref="BackStack"/>.</summary>
    public sealed class BackKey : MonoBehaviour
    {
        private static BackKey _instance;

        public static void Ensure()
        {
            if (_instance != null || !Application.isPlaying) return;
            var go = new GameObject("BackKey");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<BackKey>();
        }

        private void Update()
        {
            var k = Keyboard.current;
            if (k != null && k.escapeKey.wasPressedThisFrame) BackStack.Press();
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }
    }
}
