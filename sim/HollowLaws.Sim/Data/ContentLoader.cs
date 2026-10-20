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
        public Dictionary<string, ControllerDef> Controllers { get; } = new Dictionary<string, ControllerDef>();
        /// <summary>Furniture footprints by map id.</summary>
        public Dictionary<string, ObstacleSetDef> Obstacles { get; } = new Dictionary<string, ObstacleSetDef>();
        /// <summary>Tomorrow's Files cases (data/scenarios/), run by Story.StoryMatch after Story.ScenarioLoader checks them.</summary>
        public Dictionary<string, Story.CaseDef> Scenarios { get; } = new Dictionary<string, Story.CaseDef>();
        /// <summary>The words of each case's office (calls, voicemails, papers): data/scenarios/*_text.yaml, by case id.</summary>
        public Dictionary<string, Story.StoryTextDef> StoryTexts { get; } = new Dictionary<string, Story.StoryTextDef>();
        /// <summary>The building's scripted unease in each case's Tomorrow: data/scenarios/*_unease.yaml, by case id.</summary>
        public Dictionary<string, Story.UneaseDef> Unease { get; } = new Dictionary<string, Story.UneaseDef>();
        /// <summary>Today's notebook of each case (leads, deadlines, stuck nudges): data/scenarios/*_leads.yaml, by case id.</summary>
        public Dictionary<string, Story.LeadsDef> Leads { get; } = new Dictionary<string, Story.LeadsDef>();
        /// <summary>What each map sounds like (data/audio/): presentation data the sim never reads for a rule.</summary>
        public Dictionary<string, SoundscapeDef> Soundscapes { get; } = new Dictionary<string, SoundscapeDef>();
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

        /// <summary>data/scenarios/&lt;case&gt;_text.yaml: a case's office text, not a case.</summary>
        public const string StoryTextSuffix = "_text.yaml";
        /// <summary>data/scenarios/&lt;case&gt;_unease.yaml: a case's Tomorrow incidents, not a case.</summary>
        public const string UneaseSuffix = "_unease.yaml";
        /// <summary>data/scenarios/&lt;case&gt;_leads.yaml: a case's Today notebook, not a case.</summary>
        public const string LeadsSuffix = "_leads.yaml";

        public static readonly string[] Folders = { "laws", "bodies", "items", "maps", "director", "puzzles", "controller", "obstacles", "scenarios", "audio" };

        /// <summary>Load data/ from disk (tools, tests, editor).</summary>
        public static Content Load(string? dataDir = null)
        {
            dataDir ??= FindDataDir();
            var files = new List<KeyValuePair<string, string>>();
            foreach (var folder in Folders)
            {
                var dir = Path.Combine(dataDir, folder);
                if (!Directory.Exists(dir)) continue;
                foreach (var file in Directory.GetFiles(dir, "*.yaml"))
                    files.Add(new KeyValuePair<string, string>(folder + "/" + Path.GetFileName(file), File.ReadAllText(file)));
            }
            return LoadFromTexts(files);
        }

        /// <summary>
        /// Load from (relative path, YAML text) pairs such as "laws/flees_bell.yaml". Used where there is no data/ folder
        /// (a phone build bundles the texts). Files are read in sorted path order so content never depends on the filesystem.
        /// </summary>
        public static Content LoadFromTexts(IEnumerable<KeyValuePair<string, string>> files)
        {
            var c = new Content();
            var sorted = new List<KeyValuePair<string, string>>(files);
            sorted.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
            foreach (var f in sorted)
            {
                string folder = f.Key.Replace('\\', '/').Split('/')[0];
                switch (folder)
                {
                    case "laws": Add(c.Laws, f.Value, (LawDef d) => d.Id); break;
                    case "bodies": Add(c.Bodies, f.Value, (BodyDef d) => d.Id); break;
                    case "items": Add(c.Items, f.Value, (ItemDef d) => d.Id); break;
                    case "maps": Add(c.Maps, f.Value, (MapDef d) => d.Id); break;
                    case "director": Add(c.Directors, f.Value, (DirectorDef d) => d.Id); break;
                    case "puzzles": Add(c.Puzzles, f.Value, (PuzzleDef d) => d.Id); break;
                    case "controller": Add(c.Controllers, f.Value, (ControllerDef d) => d.Id); break;
                    case "obstacles": Add(c.Obstacles, f.Value, (ObstacleSetDef d) => d.Map); break;
                    case "scenarios":
                        // a case's office text sits beside it as <case>_text.yaml (its own schema: story_text)
                        if (f.Key.EndsWith(StoryTextSuffix, StringComparison.Ordinal)) Add(c.StoryTexts, f.Value, (Story.StoryTextDef d) => d.CaseId);
                        else if (f.Key.EndsWith(UneaseSuffix, StringComparison.Ordinal)) Add(c.Unease, f.Value, (Story.UneaseDef d) => d.Case);
                        else if (f.Key.EndsWith(LeadsSuffix, StringComparison.Ordinal)) Add(c.Leads, f.Value, (Story.LeadsDef d) => d.Case);
                        else Add(c.Scenarios, f.Value, (Story.CaseDef d) => d.Id);
                        break;
                    case "audio": Add(c.Soundscapes, f.Value, (SoundscapeDef d) => d.Id); break;
                }
            }
            foreach (var law in c.Laws.Values)
                foreach (var t in law.Tests)
                    MarkTargetSpecified(law, t);
            return c;
        }

        private static void Add<T>(Dictionary<string, T> into, string yaml, Func<T, string> id)
        {
            var doc = Yaml.Deserialize<T>(yaml);
            if (doc != null) into[id(doc)] = doc;
        }

        // `target: null` in YAML means "expect no target"; distinguish it from "not specified".
        private static void MarkTargetSpecified(LawDef law, ScenarioDef t)
        {
            if (t.Expect.Target != null) t.Expect.TargetSpecified = true;
        }
    }
}
