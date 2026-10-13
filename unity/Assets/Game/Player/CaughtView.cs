using System.Collections;
using HollowLaws.Game.Sim;
using HollowLaws.Sim.Model;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Player
{
    /// <summary>
    /// When the sim reports the Matron's hit on the local player: the view jolts, the screen goes black, and the hunt
    /// restarts from the start of the corridor with a new seed. Presentation only (the sim decides the hit).
    /// </summary>
    public sealed class CaughtView : MonoBehaviour
    {
        public SimRunner runner;
        public LocalPlayerFeed player;
        public WardenInput input;
        public Transform shake;
        public Vector3 spawn = new Vector3(-0.3f, 0.05f, 1.6f);
        public float blackSeconds = 2.5f;

        private Image _black;
        private bool _busy;
        private ulong _seed = 1;

        private void Start()
        {
            var go = new GameObject("CaughtOverlay", typeof(Canvas), typeof(Image));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            _black = go.GetComponent<Image>();
            _black.color = new Color(0, 0, 0, 0);
            _black.raycastTarget = false;
            if (runner != null) runner.EventRaised += OnSimEvent;
        }

        private void OnDestroy()
        {
            if (runner != null) runner.EventRaised -= OnSimEvent;
        }

        private void OnSimEvent(SimEvent e)
        {
            if (_busy || e.Kind != "attack_hit" || e.Detail == null || !e.Detail.EndsWith(" " + runner.LocalPlayerId)) return;
            StartCoroutine(Taken());
        }

        private IEnumerator Taken()
        {
            _busy = true;
            if (input != null) input.enabled = false;
            Vector3 home = shake != null ? shake.localPosition : Vector3.zero;
            for (float t = 0; t < 0.6f; t += Time.deltaTime)
            {
                if (shake != null) shake.localPosition = home + Random.insideUnitSphere * 0.05f * (1 - t / 0.6f);
                _black.color = new Color(0, 0, 0, Mathf.Clamp01(t / 0.5f));
                yield return null;
            }
            if (shake != null) shake.localPosition = home;
            _black.color = Color.black;
            yield return new WaitForSeconds(blackSeconds);
            runner.Restart(++_seed);
            if (player != null) player.Respawn(spawn, 0f);
            if (input != null) input.enabled = true;
            for (float t = 0; t < 1.2f; t += Time.deltaTime)
            {
                _black.color = new Color(0, 0, 0, 1 - t / 1.2f);
                yield return null;
            }
            _black.color = new Color(0, 0, 0, 0);
            _busy = false;
        }
    }
}
