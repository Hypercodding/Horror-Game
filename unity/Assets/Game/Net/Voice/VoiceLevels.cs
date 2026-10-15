#nullable enable
using System;

namespace HollowLaws.Net.Voice
{
    /// <summary>
    /// Where the master gets a player's voice loudness (research/12 §4 rule 10). Preferred: the master measures the voice
    /// stream it receives (a client cannot fake being quiet while the others hear it). Fusion + Photon Voice 2: the
    /// master's Speaker for that player; compute the RMS of each decoded frame in a callback, smooth it, keep only the
    /// number. Return false when there is no stream for the player (voice off, not connected, muted): the driver then
    /// falls back to the level the client reports in its input. Audio is never stored, recorded or passed on
    /// (CLAUDE.md rule 5): only <see cref="VoiceLevels.Quantise"/>d levels reach the sim.
    /// </summary>
    public interface IVoiceLevelSource
    {
        bool TryGetLevel(string playerId, out float level01);
    }

    /// <summary>
    /// The local microphone's loudness, for the client-reported fallback and the "you are loud" meter. Implemented by
    /// the Voice adapter (Photon Voice 2's Recorder level) or left absent: no voice means level 0 and the game runs on.
    /// </summary>
    public interface IMicLevel
    {
        bool Available { get; }
        /// <summary>0..1, already smoothed. Never audio.</summary>
        float Level01 { get; }
        /// <summary>True for one frame when on-device keyword spotting heard the entity's name (a flag only).</summary>
        bool SaidKeyword { get; }
    }

    /// <summary>The level as it crosses the network and enters the sim: 16 steps, so it carries loudness and nothing else.</summary>
    public static class VoiceLevels
    {
        public const int Steps = 15;

        public static byte Quantise(float level01)
        {
            if (float.IsNaN(level01)) return 0;
            float c = Math.Max(0f, Math.Min(1f, level01));
            return (byte)(int)Math.Round(c * Steps);
        }

        public static float Dequantise(byte q) => Math.Min((int)q, Steps) / (float)Steps;

        /// <summary>Round-trip a level to what the sim may see.</summary>
        public static float ForSim(float level01) => Dequantise(Quantise(level01));

        /// <summary>
        /// RMS of a block of samples, for adapters measuring a stream (reads the block and returns one number; the block
        /// is the caller's and is not kept). Mapped so normal talk is ~0.3-0.5 and a shout ~0.9.
        /// </summary>
        public static float LevelOf(float[] samples, int offset, int count)
        {
            if (count <= 0) return 0f;
            double sum = 0;
            for (int i = 0; i < count; i++) { float s = samples[offset + i]; sum += s * s; }
            float rms = (float)Math.Sqrt(sum / count);
            // about -50 dBFS -> 0, -6 dBFS -> 1
            float db = 20f * (float)Math.Log10(Math.Max(rms, 1e-6f));
            return Math.Max(0f, Math.Min(1f, (db + 50f) / 44f));
        }
    }

    /// <summary>No microphone (voice absent or declined): always silent. The game is fully playable this way.</summary>
    public sealed class NoMic : IMicLevel
    {
        public static readonly NoMic Instance = new NoMic();
        public bool Available => false;
        public float Level01 => 0f;
        public bool SaidKeyword => false;
    }
}

namespace HollowLaws.Net.Voice
{
    /// <summary>A room's voice as the game sees it (the Photon Voice adapter implements it; no Photon types leak).</summary>
    public interface IRoomVoice : IVoiceLevelSource, IMicLevel
    {
        /// <summary>Which Warden this phone's voice belongs to.</summary>
        void SetSeat(string playerId);
        /// <summary>Sending the microphone (push-to-talk / mute); the local meter keeps working.</summary>
        bool Transmitting { get; set; }
        /// <summary>Where a Warden's voice plays from (Unity world position).</summary>
        void PlaceSpeaker(string playerId, float x, float y, float z);
    }
}
