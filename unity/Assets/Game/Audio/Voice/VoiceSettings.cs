using HollowLaws.Game.Player;

namespace HollowLaws.Game.Audio.Voice
{
    /// <summary>
    /// The player's voice settings as the players read them: the Voices volume (0..1, under the master volume) and whether
    /// spoken lines also show as subtitles. Kept in <see cref="GameSettings"/> (PlayerPrefs); the settings hosts push
    /// them here on every change (ISettingsHost.ApplyVisualSettings), and the first read loads them.
    /// </summary>
    public static class VoiceSettings
    {
        private static bool _loaded;
        private static float _volume = 1f;
        private static bool _subtitles = true;

        public static float Volume { get { Load(); return _volume; } }
        public static bool Subtitles { get { Load(); return _subtitles; } }

        public static void Apply(GameSettings s)
        {
            if (s == null) return;
            _loaded = true;
            _volume = s.voiceVolume;
            _subtitles = s.subtitles;
        }

        private static void Load()
        {
            if (_loaded) return;
            _loaded = true;
            try { Apply(GameSettings.Load()); }
            catch (System.Exception) { /* no PlayerPrefs (a test off the main thread): the defaults */ }
        }
    }
}
