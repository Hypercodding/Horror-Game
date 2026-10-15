using HollowLaws.Sim.Data;

namespace HollowLaws.Net.Tests
{
    /// <summary>Loads data/ once for all tests.</summary>
    public static class NetTestContent
    {
        private static Content? _content;
        public static Content Get() => _content ??= ContentLoader.Load();
    }
}
