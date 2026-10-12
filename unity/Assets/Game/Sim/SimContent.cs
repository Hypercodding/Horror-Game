using System.Collections.Generic;
using HollowLaws.Sim.Data;
using UnityEngine;

namespace HollowLaws.Game.Sim
{
    /// <summary>
    /// Loads game content from the YAML texts that scripts/sync_sim.sh bundles into Resources/HollowLawsData.
    /// Works on phones (no file system access). Adapter only: parsing and rules live in HollowLaws.Sim.
    /// </summary>
    public static class SimContent
    {
        public const string Root = "HollowLawsData";
        private static Content _cached;

        public static Content Load()
        {
            if (_cached != null) return _cached;
            var index = Resources.Load<TextAsset>(Root + "/index");
            if (index == null)
                throw new System.InvalidOperationException("Resources/HollowLawsData/index.txt missing - run scripts/sync_sim.sh");
            var files = new List<KeyValuePair<string, string>>();
            foreach (var line in index.text.Split('\n'))
            {
                var path = line.Trim();
                if (path.Length == 0) continue;
                var asset = Resources.Load<TextAsset>(Root + "/" + path.Substring(0, path.Length - ".yaml".Length));
                if (asset == null) throw new System.InvalidOperationException("missing bundled data file " + path);
                files.Add(new KeyValuePair<string, string>(path, asset.text));
            }
            _cached = ContentLoader.LoadFromTexts(files);
            return _cached;
        }
    }
}
