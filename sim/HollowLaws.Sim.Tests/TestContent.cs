using HollowLaws.Sim.Data;

namespace HollowLaws.Sim.Tests
{
    /// <summary>Loads data/ once for all tests.</summary>
    public static class TestContent
    {
        private static Content? _content;
        public static Content Get() => _content ??= ContentLoader.Load();
    }
}
