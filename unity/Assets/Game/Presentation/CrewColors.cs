using UnityEngine;

namespace HollowLaws.Game.Presentation
{
    /// <summary>One colour per seat (p1..p5), so a name in the crew list, on the radio and over a head reads as one person.
    /// Muted to sit with the amber HUD; distinct for common colour blindness (blue/orange/pink/teal/yellow).</summary>
    public static class CrewColors
    {
        private static readonly Color[] Seats =
        {
            new Color(0.91f, 0.64f, 0.24f),   // amber
            new Color(0.40f, 0.66f, 0.95f),   // blue
            new Color(0.93f, 0.48f, 0.62f),   // rose
            new Color(0.38f, 0.82f, 0.74f),   // teal
            new Color(0.92f, 0.86f, 0.42f),   // straw
        };

        public static Color Of(int playerIndex) => Seats[(playerIndex % Seats.Length + Seats.Length) % Seats.Length];
    }
}
