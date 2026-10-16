using HollowLaws.Game.Story;
using UnityEngine;

namespace HollowLaws.Game.Echo
{
    /// <summary>
    /// Puts the Echo's presentation on a Tomorrow's Files stage (research/31 §6, P4) without touching the stage's own code:
    /// when a StoryStage appears it gets <see cref="EchoAudio"/>, <see cref="EchoView"/> and <see cref="EchoFixtures"/>.
    /// They read the story sim (the scene match's Echo, its events, the fixtures) and never write it; actions go through
    /// StoryStage.Command like every other story action. Lives across scene loads; one static check a frame.
    /// </summary>
    public sealed class EchoInstaller : MonoBehaviour
    {
        private static EchoInstaller _instance;
        private StoryStage _done;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (_instance != null) return;
            var go = new GameObject("EchoInstaller");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<EchoInstaller>();
        }

        private void Update()
        {
            var s = StoryStage.Instance;
            if (s == null || s == _done || s.Match == null) return;
            _done = s;
            if (s.Match.Tomorrow == null || s.GetComponent<EchoView>() != null) return;       // Today has no monster
            s.gameObject.AddComponent<EchoAudio>().stage = s;
            s.gameObject.AddComponent<EchoView>().stage = s;
            s.gameObject.AddComponent<EchoFixtures>().stage = s;
            Debug.Log("[Echo] presentation on the Tomorrow stage");
        }
    }
}
