namespace HollowLaws.Game.Maps
{
    /// <summary>Addressable keys of the map scenes. Each map is its own bundle (research/27 Day 30, docs/delivery.md).</summary>
    public static class MapKeys
    {
        /// <summary>What players get: Saltmarsh Sanatorium, case 01 (the full map with the case loop).</summary>
        public const string Playable = "map.saltmarsh";
        /// <summary>Look test 02: the single corridor (kept for comparison and the capture test).</summary>
        public const string LookTest = "map.looktest_corridor";
        /// <summary>The grey-box touch-controls sandbox (self-tests use it: its layout is what they expect).</summary>
        public const string Sandbox = "map.touch_corridor";
        /// <summary>The home screen: the Warden's office.</summary>
        public const string Office = "map.office";
        public const string Benchmark = "map.dark_corridor";
    }
}
