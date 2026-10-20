namespace HollowLaws.Game.Audio.Voice
{
    /// <summary>How a spoken line is heard.</summary>
    public enum VoiceKind
    {
        /// <summary>A person in the building: from their head, mostly 3D, with a gentle fall-off so it stays intelligible.</summary>
        InPerson,
        /// <summary>Down a telephone line (the office phone, the voicemail, a message relayed by the lobby phone): 2D,
        /// band-limited to 300 Hz - 3.4 kHz with a little grit.</summary>
        Telephone,
    }
}
