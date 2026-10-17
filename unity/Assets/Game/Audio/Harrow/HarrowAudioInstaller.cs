using HollowLaws.Game.Story;
using UnityEngine;

namespace HollowLaws.Game.Audio.Harrow
{
    /// <summary>
    /// Puts Harrow Court's sound on every Tomorrow's Files stage whose map has a soundscape (data/audio), without touching
    /// the stage's code (as EchoInstaller): <see cref="HarrowAmbience"/> (beds, zones, positional loops, one-shots),
    /// <see cref="HarrowCueAudio"/> (the case's sounds, the stage stingers), <see cref="HarrowFootsteps"/> (steps by
    /// surface) and <see cref="HarrowHuntMusic"/> (the music while Harker hunts). They read the story and never
    /// write it. Lives across scene loads; one static check a frame.
    /// </summary>
    public sealed class HarrowAudioInstaller : MonoBehaviour
    {
        private static HarrowAudioInstaller _instance;
        private StoryStage _done;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (_instance != null) return;
            var go = new GameObject("HarrowAudioInstaller");
            DontDestroyOnLoad(go);
            _instance = go.AddComponent<HarrowAudioInstaller>();
        }

        private void Update()
        {
            var s = StoryStage.Instance;
            if (s == null || s == _done || s.Match == null) return;
            _done = s;
            Install(s);
        }

        /// <summary>Adds the four presenters to a stage (tests call it directly). False when the map has no soundscape.</summary>
        public static bool Install(StoryStage s)
        {
            if (s.GetComponent<HarrowAmbience>() != null) return true;
            if (HarrowSounds.For(s.Match.Map.Def.Id) == null) return false;
            s.gameObject.AddComponent<HarrowAmbience>().stage = s;
            s.gameObject.AddComponent<HarrowCueAudio>().stage = s;
            s.gameObject.AddComponent<HarrowFootsteps>().stage = s;
            s.gameObject.AddComponent<HarrowHuntMusic>().stage = s;
            Debug.Log("[HarrowAudio] sound on the " + s.Match.Stage + " stage");
            return true;
        }
    }
}
