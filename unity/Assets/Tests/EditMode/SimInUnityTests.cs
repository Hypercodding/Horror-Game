using System.Globalization;
using HollowLaws.Game.Sim;
using HollowLaws.Sim;
using HollowLaws.Sim.Core;
using NUnit.Framework;
using UnityEngine;

namespace HollowLaws.Tests
{
    /// <summary>The rules engine runs inside Unity exactly as it does under .NET.</summary>
    public class SimInUnityTests
    {
        [Test]
        public void ContentLoadsFromBundledResources()
        {
            var c = SimContent.Load();
            Assert.AreEqual(15, c.Laws.Count);                  // Hollow Laws 12 + the Echo's 3
            Assert.IsTrue(c.Maps.ContainsKey("map.saltmarsh_slice"));
            Assert.IsTrue(c.Directors.Count > 0);
        }

        [Test]
        public void MatchFingerprintsMatchDotNet()
        {
            // scripts/sync_sim.sh writes "seed seconds fingerprint" lines computed by tools/run_match under .NET 8
            var reference = Resources.Load<TextAsset>(SimContent.Root + "/fingerprint");
            Assert.IsNotNull(reference, "run scripts/sync_sim.sh");
            int checkedLines = 0;
            foreach (var line in reference.text.Split('\n'))
            {
                var parts = line.Trim().Split(' ');
                if (parts.Length != 5) continue;
                var inv = CultureInfo.InvariantCulture;
                var m = new Match(SimContent.Load(), new MatchOptions { Seed = ulong.Parse(parts[0], inv) });
                m.Run(SimTime.Seconds(float.Parse(parts[1], inv)));
                if (parts[2] != m.EventFingerprint())
                    System.IO.File.WriteAllLines(System.IO.Path.Combine(Application.dataPath, "..", "..", "logs", $"unity_events_seed{parts[0]}.txt"),
                        System.Linq.Enumerable.Select(m.Events, e => $"{e.Tick} {e.Kind} {e.Actor}"));
                Assert.AreEqual(parts[2], m.EventFingerprint(), $"seed {parts[0]}: the match played out differently in Unity than in .NET (event log in logs/)");
                // positions: same within a millimetre (float intermediates differ between runtimes)
                Assert.AreEqual(float.Parse(parts[3], inv), m.Entity.Pos.X, 1e-3f, $"seed {parts[0]}: entity X");
                Assert.AreEqual(float.Parse(parts[4], inv), m.Entity.Pos.Y, 1e-3f, $"seed {parts[0]}: entity Y");
                checkedLines++;
            }
            Assert.Greater(checkedLines, 0);
        }

        [Test]
        public void SpaceConversionRoundTrips()
        {
            var v = new Vec2(12.5f, 3.25f, 1);
            var back = SimSpace.ToSim(SimSpace.ToUnity(v));
            Assert.AreEqual(v.X, back.X, 1e-5f);
            Assert.AreEqual(v.Y, back.Y, 1e-5f);
            Assert.AreEqual(v.Floor, back.Floor);
            // yaw 0 (Unity +Z, north) is sim facing +Y (pi/2); yaw 90 (east) is sim 0
            Assert.AreEqual(Mathf.PI / 2f, SimSpace.YawToFacing(0f), 1e-5f);
            Assert.AreEqual(0f, SimSpace.YawToFacing(90f), 1e-5f);
            Assert.AreEqual(37f, SimSpace.FacingToYaw(SimSpace.YawToFacing(37f)), 1e-3f);
        }
    }
}
