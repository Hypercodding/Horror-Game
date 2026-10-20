using System;
using System.Collections.Generic;
using HollowLaws.Sim.Core;

namespace HollowLaws.Sim.Story
{
    public sealed class StoryOptions
    {
        public ulong Seed = 1;
        public string ScenarioId = "scenario.case1_kitchen_2b";
        /// <summary>Run on another map than the case's own (tests use a fixture with the same room ids).</summary>
        public string? MapId;
        /// <summary>Which session: <see cref="Stage.Tomorrow"/>, or the living session (Today, running on into the Deadline).</summary>
        public Stage Stage = Stage.Tomorrow;
        /// <summary>Human players (p1..pN); bots take the ids after them.</summary>
        public int Humans;
        public int Bots = 2;
        /// <summary>What the bots try in the living session, in order (intervention ids), shared round-robin between bots.</summary>
        public List<string> BotPlan = new List<string>();
        /// <summary>Tomorrow bots go home once the Echo is woken ("understood too much") instead of reading every clue.</summary>
        public bool BotsLeaveWhenUnderstood;
        /// <summary>Tomorrow bots: 0 read clues and never run (P1), 1 run from the Echo (by the stairs: it cannot follow),
        /// 2 also learn its Laws (what they see it do, Law clues they find), 3 also use them (docs/tomorrow/echo.md).</summary>
        public int BotSkill;
    }

    /// <summary>A Warden in the living session (Today / Deadline). In Tomorrow the Wardens are the inner Match's players.</summary>
    public sealed class StoryPlayer
    {
        public string Id { get; }
        public int Index { get; }
        public bool IsBot;
        public Vec2 Pos;
        public Vec2 PrevPos;
        public float Facing;
        public bool Crouching;
        public bool Sprinting;
        /// <summary>0..1 loudness only (CLAUDE.md rule 5).</summary>
        public float VoiceLevel;
        /// <summary>Story items carried (e.g. story.contact_sheets). Sorted when written.</summary>
        public List<string> Carrying { get; } = new List<string>();
        /// <summary>D-21: the app went to the background or the link dropped. Out of play until <see cref="StoryMatch.Return"/>
        /// or the hold (<see cref="AwayUntilTick"/>) runs out.</summary>
        public bool Away;
        public int AwayUntilTick = -1;
        /// <summary>D-21: gone for good (LEAVE, quit, or the hold ran out). Never replaced, never back.</summary>
        public bool Left;
        /// <summary>Back from away, or just put somewhere by the story: nobody perceives them before this tick.</summary>
        public int UnseenUntilTick;
        /// <summary>Inputs are ignored before this tick (the time jump put them somewhere; the phone has to follow first).</summary>
        public int HoldInputUntilTick;
        /// <summary>The story minute this Warden asked to wait until (<see cref="StoryCommandKind.Wait"/>), or -1.</summary>
        public int WaitVote = -1;
        public int WaitVoteTick;
        /// <summary>The stuck nudge (StoryMatch.Hints): the tick the next nudge is due (-1: not started), and the nudges
        /// given since this Warden's last progress.</summary>
        public int HintDueTick = -1;
        public int HintsGiven;

        public StoryPlayer(string id, int index) { Id = id; Index = index; }
        public bool Carries(string item) => Carrying.Contains(item);
        /// <summary>In play: people can see, hear and catch them, and they count (D-21). Bots are always active.</summary>
        public bool Active => !Away && !Left;
    }

    /// <summary>A story item lying where a Warden dropped it (D-21: what an away or departed Warden carried).</summary>
    public sealed class DroppedItem
    {
        public string Item = "";
        public Vec2 Pos;
        public string By = "";
    }

    /// <summary>
    /// One of the people of Today (research/31 §7): follows a schedule, sees and hears the Wardens, keeps a trust score
    /// from -2 to +3, and can be moved by timeline events (Martin coming home, Harker in the hatch). No randomness.
    /// </summary>
    public sealed class PersonAgent
    {
        public const int MinTrust = -2, MaxTrust = 3;
        public PersonDef Def { get; }
        public int Index { get; }
        public string Id => Def.Id;

        public bool Offsite;
        public Vec2 Pos;
        public float Facing;
        public int Trust;
        /// <summary>A timeline event sent them here: it wins over the schedule from then on.</summary>
        public string? OverrideRoom;
        /// <summary>The schedule entry whose route is being walked, and how far along it they are.</summary>
        public int RouteEntry = -1;
        public int RouteStep;
        /// <summary>A Warden holding them in conversation (an engage intervention): they stand still.</summary>
        public string? EngagedBy;
        public int HuntStep;
        public string? HuntTarget;
        /// <summary>Bit i: they perceive player i this tick (edge-triggered notice).</summary>
        public int Perceiving;
        /// <summary>Bit i: on_notice rule i (with once) has fired.</summary>
        public int NoticeFired;
        /// <summary>Walking route (waypoints) toward <see cref="PathGoal"/>; written in snapshots so restores walk the same way.</summary>
        public List<Vec2> Path { get; } = new List<Vec2>();
        public int PathStep;
        public Vec2 PathGoal;
        public bool HasPath;
        public int RepathTick;

        public PersonAgent(PersonDef def, int index)
        {
            Def = def;
            Index = index;
            Trust = Math.Max(MinTrust, Math.Min(MaxTrust, def.Trust));
        }

        public bool Perceives(int playerIndex) => (Perceiving & (1 << playerIndex)) != 0;
    }

    /// <summary>A Warden holding a person in conversation (kind: engage).</summary>
    public sealed class Engagement
    {
        public int Intervention;
        public string PlayerId = "";
        public int Person;
    }

    /// <summary>An intervention someone made (in order; the case file lists them).</summary>
    public struct InterventionRecord
    {
        public string Id;
        public string PlayerId;
        public int Tick;
    }
}
