#nullable enable
using System;
using System.Collections.Generic;

namespace HollowLaws.Net
{
    /// <summary>How a Warden looks to the others: which of the night-shift bodies, and a uniform tint. Two bytes on the wire.</summary>
    public struct WardenLook
    {
        public byte Character;
        public byte Tint;
        public WardenLook(int character, int tint) { Character = (byte)character; Tint = (byte)tint; }
        public override string ToString() => $"{WardenLooks.Ids[WardenLooks.ClampCharacter(Character)]}/{Tint}";
    }

    /// <summary>
    /// The night shift's bodies, in the order of the Warden prefabs (WardenSetup.Variants: SK_Warden, SK_WardenF,
    /// SK_WardenB) and the uniform tints. Presentation identity only: the sim never sees it (every Warden plays the same).
    /// </summary>
    public static class WardenLooks
    {
        public const int Characters = 3;
        public const int Tints = 5;

        public static readonly string[] Ids = { "warden.porter", "warden.sister", "warden.senior" };
        public static readonly string[] Titles = { "NIGHT PORTER", "WARD SISTER", "SENIOR WARDEN" };
        public static readonly string[] Bios =
        {
            "Six winters of nights at Saltmarsh. Knows which doors stick, which floorboards talk, and which rooms you never stand in with your back to the door.",
            "Trained on these wards before they shut them. Came back when the night calls started again. Steady hands, a quiet voice, and she never runs first.",
            "Thirty years on the night rota. Keeps the old rules inked on the back of his hand and says less every year. The others stay close to him.",
        };
        /// <summary>Female bodies (the AI fill-ins take a name that fits the body).</summary>
        public static readonly bool[] Female = { false, true, false };

        public static readonly string[] TintNames = { "ISSUE", "FADED", "SOOT", "SLATE", "OXBLOOD" };
        /// <summary>Multipliers on the uniform's albedo (linear-ish RGB, 0..1): subtle, worn cloth, never costume colours.</summary>
        public static readonly float[][] TintRgb =
        {
            new[] { 1.00f, 1.00f, 1.00f },
            new[] { 1.18f, 1.16f, 1.08f },
            new[] { 0.58f, 0.58f, 0.60f },
            new[] { 0.78f, 0.88f, 1.05f },
            new[] { 0.95f, 0.62f, 0.56f },
        };

        public static int ClampCharacter(int c) => c >= 0 && c < Characters ? c : 0;
        public static int ClampTint(int t) => t >= 0 && t < Tints ? t : 0;

        /// <summary>A look from the wire: anything out of range becomes the default.</summary>
        public static WardenLook Sanitize(byte character, byte tint) => new WardenLook(ClampCharacter(character), ClampTint(tint));
    }

    /// <summary>
    /// Who the AI fill-ins are: each takes a body no human chose (the least used one once all are taken) and a name from
    /// the night shift (Mara, Eli, Ruth, Tomas) that fits it, so the crew never shows two of the same Warden while a
    /// different one is free.
    /// </summary>
    public static class TeamLooks
    {
        public static readonly string[] BotNames = { "Mara", "Eli", "Ruth", "Tomas" };
        private static readonly bool[] BotFemale = { true, false, true, false };

        public struct Bot
        {
            public int Character;
            /// <summary>Index into <see cref="BotNames"/>.</summary>
            public int Name;
        }

        /// <summary>Looks and names for <paramref name="bots"/> AI Wardens alongside humans wearing <paramref name="humanCharacters"/>.</summary>
        public static void AssignBots(IReadOnlyList<int> humanCharacters, int bots, List<Bot> into)
        {
            into.Clear();
            Span<int> used = stackalloc int[WardenLooks.Characters];            // no garbage: the lobby asks 5x a second
            for (int i = 0; i < humanCharacters.Count; i++) used[WardenLooks.ClampCharacter(humanCharacters[i])]++;
            Span<bool> nameTaken = stackalloc bool[4];
            for (int k = 0; k < bots; k++)
            {
                int best = 0;
                for (int c = 1; c < used.Length; c++) if (used[c] < used[best]) best = c;
                used[best]++;
                bool female = WardenLooks.Female[best];
                int name = -1;
                for (int n = 0; n < BotNames.Length && name < 0; n++) if (!nameTaken[n] && BotFemale[n] == female) name = n;
                for (int n = 0; n < BotNames.Length && name < 0; n++) if (!nameTaken[n]) name = n;
                if (name < 0) name = k % BotNames.Length;
                nameTaken[name] = true;
                into.Add(new Bot { Character = best, Name = name });
            }
        }
    }
}
