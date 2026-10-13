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
        public LookTestObjectives objectives;
        [Tooltip("The Matron's view (her head is where the camera snaps when she takes you).")]
        public Transform matron;
        public Camera playerCamera;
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
            var controller = player != null ? player.GetComponent<WardenController>() : null;
            if (controller != null) controller.enabled = false;           // nothing fights the camera during the scare
            Vector3 home = shake != null ? shake.localPosition : Vector3.zero;
            Transform head = null;
            if (matron != null)
                foreach (var t in matron.GetComponentsInChildren<Transform>())
                    if (t.name == "head") { head = t; break; }
            float fov0 = playerCamera != null ? playerCamera.fieldOfView : 60f;
            Quaternion from = shake != null ? shake.rotation : Quaternion.identity;
            // 1. the snap: the view is wrenched to her face and pulled in (0.18 s), held while she strikes, shaking
            for (float t = 0; t < 0.9f; t += Time.deltaTime)
            {
                if (shake != null && head != null)
                {
                    var target = Quaternion.LookRotation((head.position + Vector3.down * 0.05f) - shake.position, Vector3.up);
                    shake.rotation = Quaternion.Slerp(from, target, Mathf.SmoothStep(0f, 1f, t / 0.18f));
                    shake.localPosition = home + Random.insideUnitSphere * 0.035f * Mathf.Clamp01(1.2f - t);
                }
                if (playerCamera != null) playerCamera.fieldOfView = Mathf.Lerp(fov0, 38f, Mathf.SmoothStep(0f, 1f, t / 0.25f));
                _black.color = new Color(0, 0, 0, t < 0.55f ? 0f : Mathf.Clamp01((t - 0.55f) / 0.3f));
                yield return null;
            }
            if (playerCamera != null) playerCamera.fieldOfView = fov0;
            if (shake != null) shake.localRotation = Quaternion.identity;
            if (controller != null) controller.enabled = true;
            if (shake != null) shake.localPosition = home;
            _black.color = Color.black;
            yield return new WaitForSeconds(blackSeconds);
            runner.Restart(++_seed);
            if (objectives != null) objectives.ResetSurvival();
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
