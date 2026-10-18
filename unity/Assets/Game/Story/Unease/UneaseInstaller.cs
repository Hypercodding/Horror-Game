using UnityEngine;

namespace HollowLaws.Game.Story.Unease
{
    /// <summary>
    /// Puts the unease presenter on every Tomorrow stage whose story schedules incidents (StoryMatch.Unease, from
    /// data/scenarios/&lt;case&gt;_unease.yaml), without touching the stage's code (as EchoInstaller). Lives across scene
    /// loads; one static check a frame.
    /// </summary>
    public sealed class UneaseInstaller : MonoBehaviour
    {
        private static UneaseInstaller _instance;
        private StoryStage _done;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (_instance != null) return;
            var go = new GameObject("UneaseInstaller");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<UneaseInstaller>();
        }

        private void Update()
        {
            var s = StoryStage.Instance;
            if (s == null || s == _done || s.Match == null) return;
            _done = s;
            Install(s);
        }

        /// <summary>Adds the presenter (tests call it directly). False on a stage without incidents (Today, or no file).</summary>
        public static bool Install(StoryStage s)
        {
            if (s.GetComponent<UneasePresenter>() != null) return true;
            if (s.Match.Tomorrow == null || s.Match.Unease == null) return false;
            s.gameObject.AddComponent<UneasePresenter>().stage = s;
            Debug.Log("[Unease] presenter on the Tomorrow stage: " + s.Match.Unease.Def.Incidents.Count + " incidents");
            return true;
        }
    }
}
