namespace HollowLaws.Sim.World
{
    /// <summary>
    /// Who is walking, for maps whose doors and vertical links are typed (Harrow Court): the players, the townspeople of
    /// Tomorrow's Files (people) and the Echo. Stairs are for players and people; the Echo travels the building's shafts.
    /// Maps without typed doors (Saltmarsh) let everyone through, so nothing changes there.
    /// </summary>
    public enum Walker { Player, Person, Echo }

    public static class Walkers
    {
        private static readonly string[] Names = { "player", "person", "echo" };

        /// <summary>The data name ("player", "person", "echo").</summary>
        public static string Name(Walker w) => Names[(int)w];
    }
}
