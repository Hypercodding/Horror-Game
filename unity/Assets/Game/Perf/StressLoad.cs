using System.Diagnostics;
using UnityEngine;

namespace HollowLaws.Game.Perf
{
    /// <summary>Test-only artificial load: busy-waits this many milliseconds every frame (launch argument -stress N).</summary>
    public sealed class StressLoad : MonoBehaviour
    {
        public int milliseconds;
        private readonly Stopwatch _watch = new Stopwatch();

        private void Update()
        {
            _watch.Restart();
            while (_watch.ElapsedMilliseconds < milliseconds) { }
        }
    }
}
