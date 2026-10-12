using System;
using System.Collections.Generic;
using System.IO;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace HollowLaws.Sim.Data
{
    /// <summary>All game content loaded from the data/ folder.</summary>
    public sealed class Content
    {
        public Dictionary<string, LawDef> Laws { get; } = new Dictionary<string, LawDef>();
        public Dictionary<string, BodyDef> Bodies { get; } = new Dictionary<string, BodyDef>();
        public Dictionary<string, ItemDef> Items { get; } = new Dictionary<string, ItemDef>();
        public Dictionary<string, MapDef> Maps { get; } = new Dictionary<string, MapDef>();
        public Dictionary<string, DirectorDef> Directors { get; } = new Dictionary<string, DirectorDef>();
        public Dictionary<string, PuzzleDef> Puzzles { get; } = new Dictionary<string, PuzzleDef>();
    }

    public static class ContentLoader
    {
        private static readonly IDeserializer Yaml = new DeserializerBuilder()
            .WithNamingConvention(UnderscoredNamingConvention.Instance)
            .IgnoreUnmatchedProperties()
            .Build();

        /// <summary>Find the repo's data/ folder by walking up from a start directory.</summary>
        public static string FindDataDir(string? start = null)
        {
            var dir = new DirectoryInfo(start ?? AppContext.BaseDirectory);
            while (dir != null)
            {
                var candidate = Path.Combine(dir.FullName, "data");
                if (Directory.Exists(Path.Combine(candidate, "laws"))) return candidate;
                dir = dir.Parent;
            }
            throw new DirectoryNotFoundException("Could not find data/laws above " + (start ?? AppContext.BaseDirectory));
        }

        public static Content Load(string? dataDir = null)
        {
            dataDir ??= FindDataDir();
            var c = new Content();
            LoadFolder(Path.Combine(dataDir, "laws"), c.Laws, (LawDef d) => d.Id);
            LoadFolder(Path.Combine(dataDir, "bodies"), c.Bodies, (BodyDef d) => d.Id);
            LoadFolder(Path.Combine(dataDir, "items"), c.Items, (ItemDef d) => d.Id);
            LoadFolder(Path.Combine(dataDir, "maps"), c.Maps, (MapDef d) => d.Id);
            LoadFolder(Path.Combine(dataDir, "director"), c.Directors, (DirectorDef d) => d.Id);
            LoadFolder(Path.Combine(dataDir, "puzzles"), c.Puzzles, (PuzzleDef d) => d.Id);
            foreach (var law in c.Laws.Values)
                foreach (var t in law.Tests)
                    MarkTargetSpecified(law, t);
            return c;
        }

        private static void LoadFolder<T>(string dir, Dictionary<string, T> into, Func<T, string> id)
        {
            if (!Directory.Exists(dir)) return;
            foreach (var file in Directory.GetFiles(dir, "*.yaml"))
            {
                var doc = Yaml.Deserialize<T>(File.ReadAllText(file));
                if (doc != null) into[id(doc)] = doc;
            }
        }

        // `target: null` in YAML means "expect no target"; distinguish it from "not specified".
        private static void MarkTargetSpecified(LawDef law, ScenarioDef t)
        {
            if (t.Expect.Target != null) t.Expect.TargetSpecified = true;
        }
    }
}
