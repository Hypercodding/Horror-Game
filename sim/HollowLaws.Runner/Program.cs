using System;
using HollowLaws.Sim;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Data;
var c = ContentLoader.Load();
var m = new Match(c, new MatchOptions { Seed = 1 });
m.Run(SimTime.Seconds(30));
Console.WriteLine(m.Entity.State + " " + string.Join(",", m.Laws.ConvertAll(l => l.Def.Id)));
foreach (var e in m.Events) if (e.Actor == "entity" || e.Kind == "director") Console.WriteLine(e);
