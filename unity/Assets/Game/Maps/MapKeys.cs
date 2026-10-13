namespace HollowLaws.Game.Maps
{
    /// <summary>Addressable keys of the map scenes. Each map is its own bundle (research/27 Day 30, docs/delivery.md).</summary>
    public static class MapKeys
    {
        /// <summary>What players get: look test 02, the corridor built from the Blender kit.</summary>
        public const string Playable = "map.looktest_corridor";
        /// <summary>The grey-box touch-controls sandbox (self-tests use it: its layout is what they expect).</summary>
        public const string Sandbox = "map.touch_corridor";
        /// <summary>The home screen: the Warden's office.</summary>
        public const string Office = "map.office";
        public const string Benchmark = "map.dark_corridor";
    }
}
