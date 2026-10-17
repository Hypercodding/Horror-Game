using System.Collections.Generic;
using System.Globalization;
using HollowLaws.Game.Player;
using HollowLaws.Sim.Core;
using HollowLaws.Sim.Model;
using HollowLaws.Sim.Story;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Story
{
    /// <summary>
    /// The mode's HUD (research/31 P3): the stage's title card, the story clock (15:00 to 18:00 in Today, a jump, 23:10 to 23:40 in the Deadline),
    /// the objective and NEXT lines, prompts on the things you can act on (WorldPrompt: on the thing, only when you face it,
    /// kept in the middle band, never under a thumb control), a short dialogue card (the person's line and two or three
    /// choices; trust shows only as a subtle word), the clue card, toasts, and the end-of-stage card. Built in code like the
    /// rest of the HUD; it reads the story and sends actions through <see cref="StoryStage.Command"/>. Text changes only when
    /// what it shows changed.
    /// </summary>
    public sealed class StoryHud : MonoBehaviour
    {
        public StoryStage stage;
        public StoryActors actors;
        public Font font;

        private static readonly Color Paper = new Color(0.89f, 0.86f, 0.78f);
        private static readonly Color Ink = new Color(0.08f, 0.06f, 0.03f);
        private static readonly Color Red = new Color(0.86f, 0.3f, 0.24f);

        private RectTransform _canvas;
        private Sprite _rounded;
        private CanvasGroup _title, _jump;
        private float _jumpUntil;
        private Text _jumpSub;
        private Text _titleText, _titleSub, _clock, _objective, _next, _toast;
        private RectTransform _clockCard, _objCard, _toastCard;
        private float _titleUntil, _toastUntil;
        private CanvasGroup _toastGroup;
        private readonly List<Prompt> _prompts = new List<Prompt>();
        private RectTransform _leave;
        private Text _leaveLabel;
        private RectTransform _modal, _cardBox;
        private Text _cardHead, _cardBody;
        private readonly List<(RectTransform rect, Text label)> _choices = new List<(RectTransform, Text)>();
        private string _talkingTo;
        private int _trustBefore;
        private RectTransform _end;
        private Text _endHead, _endBody;
        private string _shownClock, _shownObjective, _shownNext;
        private int _clockMinute = -1;

        /// <summary>What the HUD shows (tests and screenshots read them).</summary>
        public string ClockText => _clock != null ? _clock.text : "";
        public string ObjectiveText => _objective != null ? _objective.text : "";
        public string NextText => _next != null ? _next.text : "";
        public string ToastText => _toast != null && _toastGroup.alpha > 0.05f ? _toast.text : "";
        public string TitleText => _titleText != null ? _titleText.text : "";
        public bool TitleShowing => _title != null && _title.alpha > 0.05f;
        public bool CardOpen => _modal != null && _modal.gameObject.activeSelf;
        public string CardText => CardOpen ? _cardHead.text + "|" + _cardBody.text : "";
        public bool EndShowing => _end != null && _end.gameObject.activeSelf;
        /// <summary>The prompts showing now: "LABEL" each (tests).</summary>
        public IEnumerable<string> PromptLabels { get { foreach (var p in _prompts) if (p.Shown) yield return p.Label.text; } }

        private sealed class Prompt
        {
            public RectTransform Rect;
            public Text Label;
            public CanvasGroup Group;
            public System.Action Do;
            public bool Shown;
            public string Key;
        }

        private void Start()
        {
            if (font == null) font = stage.hud != null && stage.hud.font != null ? stage.hud.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _rounded = HudSprites.RoundedRect(96, 28);
            Build();
            stage.EventRaised += OnEvent;
            var m = stage.Match;
            ShowTitle(m);
        }

        private void OnDestroy()
        {
            if (stage != null) stage.EventRaised -= OnEvent;
        }

        // ---------------------------------------------------------------- building

        private void Build()
        {
            var go = new GameObject("StoryHud", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 30;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            s.referenceResolution = new Vector2(1920, 1080);
            s.matchWidthOrHeight = 1f;
            _canvas = (RectTransform)go.transform;

            // the clock and the objective: top centre, in the free span between the corner buttons
            _clockCard = Card("Clock", new Vector2(0.5f, 1f), 360, 74, new Color(0, 0, 0, 0.55f));
            _clock = Text(_clockCard, "", 40, TextAnchor.MiddleCenter, Paper);
            _objCard = Card("Objective", new Vector2(0.5f, 1f), 900, 92, new Color(0, 0, 0, 0.42f));
            _objective = Text(_objCard, "", 28, TextAnchor.UpperCenter, Paper);
            ((RectTransform)_objective.transform).offsetMax = new Vector2(-12, -8);
            _next = Text(_objCard, "", 24, TextAnchor.LowerCenter, WardenHud.Amber);
            ((RectTransform)_next.transform).offsetMin = new Vector2(12, 8);

            // the title card
            var title = new GameObject("Title", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            title.SetParent(_canvas, false);
            Ui.Anchor(title, new Vector2(0.5f, 0.62f), Vector2.zero, new Vector2(1500, 220));
            _title = title.GetComponent<CanvasGroup>();
            _title.blocksRaycasts = false;
            _titleText = Ui.Label("Head", title, font, "", 76, TextAnchor.MiddleCenter, Paper);
            Ui.Anchor((RectTransform)_titleText.transform, new Vector2(0.5f, 1f), new Vector2(0, -60), new Vector2(1500, 100));
            _titleText.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3, -3);
            _titleSub = Ui.Label("Sub", title, font, "", 32, TextAnchor.MiddleCenter, WardenHud.Amber);
            Ui.Anchor((RectTransform)_titleSub.transform, new Vector2(0.5f, 0f), new Vector2(0, 50), new Vector2(1500, 50));
            _title.alpha = 0f;

            // toasts (bottom centre, above the radio slot)
            _toastCard = Card("Toast", new Vector2(0.5f, 0f), 900, 64, new Color(0, 0, 0, 0.6f));
            _toastGroup = _toastCard.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.blocksRaycasts = false;
            _toast = Text(_toastCard, "", 28, TextAnchor.MiddleCenter, Paper);
            _toastGroup.alpha = 0f;

            for (int i = 0; i < 3; i++) _prompts.Add(MakePrompt(i));

            // LEAVE THE SCENE (Tomorrow, at the exit): a fixed button bottom centre
            _leave = Ui.Img("Leave", _canvas, _rounded, WardenHud.Amber, sliced: true);
            Ui.Anchor(_leave, new Vector2(0.5f, 0f), new Vector2(0, HudLayout.ReviveY), new Vector2(440, 92));
            _leaveLabel = Ui.Label("Label", _leave, font, "LEAVE THE SCENE", 34, TextAnchor.MiddleCenter, Ink);
            Ui.Stretch((RectTransform)_leaveLabel.transform);
            Ui.AddButton(_leave, () => stage.Command(new StoryCommand(StoryCommandKind.LeaveScene, stage.LocalId)));
            Register(_leave);
            _leave.gameObject.SetActive(false);

            // the modal card: a clue's text, or a person's line with choices
            _modal = Ui.Img("Modal", _canvas, null, new Color(0, 0, 0, 0.55f), stretch: true);
            _modal.GetComponent<Image>().raycastTarget = true;
            Register(_modal);
            _cardBox = Ui.Img("Card", _modal, _rounded, new Color(0.88f, 0.84f, 0.74f, 0.97f), sliced: true);
            Ui.Anchor(_cardBox, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1100, 560));
            _cardHead = Ui.Label("Head", _cardBox, font, "", 30, TextAnchor.UpperLeft, new Color(0.55f, 0.14f, 0.1f));
            Ui.Anchor((RectTransform)_cardHead.transform, new Vector2(0.5f, 1f), new Vector2(0, -50), new Vector2(980, 44));
            _cardBody = Ui.Label("Body", _cardBox, font, "", 36, TextAnchor.UpperLeft, Ink);
            Ui.Anchor((RectTransform)_cardBody.transform, new Vector2(0.5f, 1f), new Vector2(0, -170), new Vector2(980, 190));
            _cardBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            _cardBody.verticalOverflow = VerticalWrapMode.Truncate;
            _cardBody.resizeTextForBestFit = true;                    // a clue's document can run to ten lines
            _cardBody.resizeTextMinSize = 18;
            _cardBody.resizeTextMaxSize = 36;
            for (int i = 0; i < 3; i++)
            {
                var b = Ui.Img("Choice" + i, _cardBox, _rounded, new Color(0.1f, 0.08f, 0.06f, 0.92f), sliced: true);
                Ui.Anchor(b, new Vector2(0.5f, 0f), new Vector2(0, 230 - i * 86), new Vector2(980, 76));
                var l = Ui.Label("Label", b, font, "", 28, TextAnchor.MiddleLeft, Paper);
                Ui.Stretch((RectTransform)l.transform);
                ((RectTransform)l.transform).offsetMin = new Vector2(28, 0);
                int k = i;
                Ui.AddButton(b, () => Choose(k));
                _choices.Add((b, l));
            }
            _modal.gameObject.SetActive(false);

            // D-24: Today's time jump: a hard cut to black while the block's night streams in, then a slow fade up
            var jump = Ui.Img("TimeJump", _canvas, null, Color.black, stretch: true);
            _jump = jump.gameObject.AddComponent<CanvasGroup>();
            _jump.blocksRaycasts = true;                  // QA H7: nothing under the black card can be tapped
            var jh = Ui.Label("Head", jump, font, "THAT NIGHT", 64, TextAnchor.MiddleCenter, Paper);
            Ui.Anchor((RectTransform)jh.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1600, 90));
            _jumpSub = Ui.Label("Sub", jump, font, "", 32, TextAnchor.MiddleCenter, WardenHud.Amber);
            var js = _jumpSub;
            Ui.Anchor((RectTransform)js.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(1600, 50));
            _jump.alpha = 0f;

            // the end of the stage
            _end = Ui.Img("End", _canvas, null, new Color(0, 0, 0, 0.78f), stretch: true);
            _end.GetComponent<Image>().raycastTarget = true;
            Register(_end);
            _endHead = Ui.Label("Head", _end, font, "", 64, TextAnchor.MiddleCenter, Paper);
            Ui.Anchor((RectTransform)_endHead.transform, new Vector2(0.5f, 0.5f), new Vector2(0, 110), new Vector2(1600, 90));
            _endBody = Ui.Label("Body", _end, font, "", 32, TextAnchor.UpperCenter, WardenHud.Amber);
            Ui.Anchor((RectTransform)_endBody.transform, new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(1400, 200));
            _endBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            _end.gameObject.SetActive(false);
        }

        private RectTransform Card(string name, Vector2 anchor, float w, float h, Color color)
        {
            var r = Ui.Img(name, _canvas, _rounded, color, sliced: true);
            r.anchorMin = r.anchorMax = anchor;
            r.sizeDelta = new Vector2(w, h);
            r.GetComponent<Image>().raycastTarget = false;
            return r;
        }

        private Text Text(RectTransform parent, string s, int size, TextAnchor a, Color c)
        {
            var t = Ui.Label("Text", parent, font, s, size, a, c);
            Ui.Stretch((RectTransform)t.transform);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.raycastTarget = false;
            return t;
        }

        private Prompt MakePrompt(int i)
        {
            var r = Ui.Img("Prompt" + i, _canvas, _rounded, new Color(0.05f, 0.06f, 0.07f, 0.78f), sliced: true);
            r.sizeDelta = new Vector2(330, 84);
            var edge = Ui.Img("Edge", r, null, WardenHud.Amber);
            edge.anchorMin = new Vector2(0, 0); edge.anchorMax = new Vector2(0, 1);
            edge.offsetMin = new Vector2(10, 14); edge.offsetMax = new Vector2(16, -14);
            var l = Ui.Label("Label", r, font, "", 28, TextAnchor.MiddleCenter, Paper);
            Ui.Stretch((RectTransform)l.transform);
            ((RectTransform)l.transform).offsetMin = new Vector2(24, 0);
            var g = r.gameObject.AddComponent<CanvasGroup>();
            var p = new Prompt { Rect = r, Label = l, Group = g };
            Ui.AddButton(r, () => p.Do?.Invoke());
            Register(r);
            r.gameObject.SetActive(false);
            return p;
        }

        private void Register(RectTransform r)
        {
            if (stage.hud != null) stage.hud.RegisterButton(r);
        }

        // ---------------------------------------------------------------- the frame

        private void Update()
        {
            var m = stage.Match;
            if (m == null) return;
            var f = HudLayout.Current;
            HudLayout.Apply(_clockCard, HudLayout.FitTop(f, HudLayout.RibbonY, 74f, 360f, Rect.zero), f);
            HudLayout.Apply(_objCard, HudLayout.FitTop(f, HudLayout.RibbonY + 98f, 92f, 900f, Rect.zero), f);
            // the bottom-centre strip between the stick and the crouch button: never under the interaction prompt (owner QA 2026-10-17)
            HudLayout.Apply(_toastCard, HudLayout.FitBottom(f, 64f, 64f, 900f), f);
            if (m.Minute != _clockMinute || _shownClock == null)
            {
                _clockMinute = m.Minute;
                string c = m.Stage == Stage.Tomorrow ? "TOMORROW  ·  " + m.Clock : m.Stage == Stage.Deadline ? "DEADLINE  ·  " + m.Clock : "TODAY  ·  " + m.Clock;
                if (c != _shownClock) { _shownClock = c; _clock.text = c; _clock.color = m.Stage == Stage.Deadline ? Red : Paper; }
            }
            Objectives(m, out var obj, out var next);
            if (obj != _shownObjective) { _shownObjective = obj; _objective.text = obj; }
            if (next != _shownNext) { _shownNext = next; _next.text = next; }

            _title.alpha = Mathf.MoveTowards(_title.alpha, Time.unscaledTime < _titleUntil ? 1f : 0f, Time.unscaledDeltaTime * 1.2f);
            // a resumed save or a guest joining after the jump never sees time_jump: follow the sim's light (idempotent)
            if (m.Light == "night" && HollowLaws.Game.Harrow.HarrowRuntime.Instance != null && HollowLaws.Game.Harrow.HarrowRuntime.Instance.GoNight())
                _jumpUntil = Time.unscaledTime + 0.5f;       // QA H5: the swap after a resume or a late join happens under black too
            bool streaming = HollowLaws.Game.Harrow.HarrowStreamer.Instance != null && !HollowLaws.Game.Harrow.HarrowStreamer.Instance.Ready;
            if (_jump.alpha > 0f || Time.unscaledTime < _jumpUntil)
                _jump.alpha = Time.unscaledTime < _jumpUntil || streaming ? 1f : Mathf.MoveTowards(_jump.alpha, 0f, Time.unscaledDeltaTime * 0.5f);
            _jump.blocksRaycasts = _jump.alpha > 0.05f;
            _toastGroup.alpha = Mathf.MoveTowards(_toastGroup.alpha, Time.unscaledTime < _toastUntil ? 1f : 0f, Time.unscaledDeltaTime * 3f);

            if (stage.Ended) { ShowEnd(stage.EndProgress, m); HidePrompts(); _leave.gameObject.SetActive(false); return; }
            if (CardOpen) { HidePrompts(); return; }
            UpdatePrompts(m);
            bool atExit = m.Tomorrow != null && m.Tomorrow.RoomOf(PlayerPos()).Id == m.Scenario.Def.Stages.Tomorrow.ExitRoom;
            if (_leave.gameObject.activeSelf != atExit) _leave.gameObject.SetActive(atExit);
        }

        private Vec2 PlayerPos() => stage.PlayerPos(stage.LocalId, out var p) ? p : default;

        /// <summary>The objective and the NEXT line, in plain words, from the story's state.</summary>
        private void Objectives(StoryMatch m, out string obj, out string next)
        {
            if (m.Stage == Stage.Tomorrow)
            {
                int need = m.Scenario.Def.Stages.Tomorrow.UnderstoodAfterKeyClues, found = m.KeyCluesFound;
                obj = $"Read the scene: {Mathf.Min(found, need)} / {need} key clues   ·   {m.Progress.Clues.Count} of {m.Scenario.Def.Clues.Count} found";
                next = m.Understood ? "NEXT  ·  Someone is on the stairs. Leave by the lobby."
                    : found == 0 ? "NEXT  ·  Go up to the Vales' kitchen, 2B." : "NEXT  ·  Keep looking, or leave by the lobby with what you have.";
                return;
            }
            var done = m.Done.Count;
            obj = m.Stage == Stage.Deadline ? "The deadline: stop what happens at 23:20." : "Change what happens tonight before 23:40.";
            string doable = null;
            foreach (var iv in m.Scenario.Def.Interventions)
            {
                var why = m.WhyNot(stage.LocalId, iv.Id);
                if (why == null) { doable = iv.Name; break; }
            }
            next = doable != null ? "NEXT  ·  You can: " + doable
                : done > 0 ? $"NEXT  ·  {done} change{(done == 1 ? "" : "s")} made. What else does tomorrow need?"
                : "NEXT  ·  Talk to people. Go where tomorrow's clues point.";
        }

        // ---------------------------------------------------------------- prompts

        private void HidePrompts()
        {
            foreach (var p in _prompts) if (p.Shown) { p.Shown = false; p.Rect.gameObject.SetActive(false); }
        }

        private int _used;

        private void UpdatePrompts(StoryMatch m)
        {
            _used = 0;
            var cam = stage.playerCamera;
            var me = PlayerPos();
            if (m.Tomorrow != null)
            {
                // the case's clues: a marker in their room (StoryMarkers); READ when you face it close by
                foreach (var c in m.Scenario.Def.Clues)
                {
                    if (m.Progress.Clues.Contains(c.Id) || !StoryMarkers.ClueSpot(m, c.Id, out var at)) continue;
                    var world = stage.ToUnity(at, 0.9f);
                    if (!WorldPrompt.Sees(cam, world, 2.6f, 42f)) continue;
                    string id = c.Id;
                    Use("READ", world, "read " + id, () => stage.Command(new StoryCommand(StoryCommandKind.InspectClue, stage.LocalId, id)));
                }
            }
            else
            {
                // people: TALK when they have a line for you; KEEP TALKING when an engage intervention is possible
                foreach (var a in m.People)
                {
                    if (a.Offsite || a.Pos.Floor != me.Floor || Vec2.Distance(a.Pos, me) > 3.2f) continue;
                    var head = stage.ToUnity(a.Pos, 1.55f);
                    if (!WorldPrompt.Sees(cam, head, 3.6f, 50f, 1.0f)) continue;
                    var held = Held(m, a.Id);
                    if (held != null) { string ivId = held; Use("LET " + First(a.Def.Name) + " GO", head, "release " + a.Id, () => stage.Command(new StoryCommand(StoryCommandKind.Release, stage.LocalId, ivId))); continue; }
                    foreach (var iv in m.Scenario.Def.Interventions)
                        if (iv.Kind == "engage" && iv.Person == a.Id && m.WhyNot(stage.LocalId, iv.Id) == null)
                        {
                            string ivId = iv.Id;
                            Use(iv.Name.ToUpperInvariant(), head + Vector3.up * 0.3f, "engage " + iv.Id, () => stage.Command(new StoryCommand(StoryCommandKind.Intervene, stage.LocalId, ivId)));
                        }
                    if (m.CurrentLine(a) != null && m.PlayerById(stage.LocalId) is StoryPlayer sp && m.CanTalk(sp, a))
                    {
                        string pid = a.Id;
                        Use("TALK  ·  " + First(a.Def.Name).ToUpperInvariant(), head, "talk " + pid, () => OpenDialogue(pid));
                    }
                }
                // interventions where they are done: a marker (StoryMarkers); the prompt says what, or why not yet
                foreach (var iv in m.Scenario.Def.Interventions)
                {
                    if (iv.Kind != "act" || !StoryMarkers.InterventionSpot(m, iv.Id, me, out var at)) continue;
                    var world = stage.ToUnity(at, 1.0f);
                    if (!WorldPrompt.Sees(cam, world, 3.2f, 45f)) continue;
                    var why = m.WhyNot(stage.LocalId, iv.Id);
                    if (why != null && (why.StartsWith("you don't know") || why == "already done" || why == "not here")) continue;
                    string ivId = iv.Id;
                    string label = why == null ? iv.Name.ToUpperInvariant() : iv.Name.ToUpperInvariant() + "\n<size=20>" + why + "</size>";
                    Use(label, world, "do " + ivId, () =>
                    {
                        var w = stage.WhyNot(ivId);
                        if (w != null) Toast(w);
                        else stage.Command(new StoryCommand(StoryCommandKind.Intervene, stage.LocalId, ivId));
                    });
                }
            }
            for (int i = _used; i < _prompts.Count; i++)
                if (_prompts[i].Shown) { _prompts[i].Shown = false; _prompts[i].Rect.gameObject.SetActive(false); }
        }

        private static string First(string name) { int s = name.IndexOf(' '); return s > 0 ? name.Substring(0, s) : name; }

        /// <summary>The engage intervention this Warden holds with a person, if any.</summary>
        private string Held(StoryMatch m, string personId)
        {
            foreach (var e in m.Engagements)
                if (e.PlayerId == stage.LocalId && m.People[e.Person].Id == personId) return m.Scenario.Def.Interventions[e.Intervention].Id;
            return null;
        }

        private void Use(string label, Vector3 world, string key, System.Action act)
        {
            if (_used >= _prompts.Count) return;
            var p = _prompts[_used];
            if (!p.Shown) { p.Shown = true; p.Rect.gameObject.SetActive(true); }
            if (p.Key != key) { p.Key = key; p.Label.text = label; }
            else if (p.Label.text != label) p.Label.text = label;
            p.Do = act;
            var avoid = _used > 0 ? _prompts[_used - 1].Rect : null;
            if (!WorldPrompt.Place(p.Rect, stage.playerCamera, world, avoid)) { p.Shown = false; p.Rect.gameObject.SetActive(false); return; }
            _used++;
        }

        // ---------------------------------------------------------------- dialogue

        public void OpenDialogue(string personId)
        {
            var m = stage.Match;
            if (m == null || !m.Scenario.HasPerson(personId)) return;
            var a = m.Person(personId);
            var line = m.CurrentLine(a);
            if (line == null) return;
            _talkingTo = personId;
            _trustBefore = a.Trust;
            _modal.gameObject.SetActive(true);
            Ui.Anchor((RectTransform)_cardBody.transform, new Vector2(0.5f, 1f), new Vector2(0, -170), new Vector2(980, 190));
            _cardHead.text = a.Def.Name.ToUpperInvariant();
            _cardBody.text = (string.IsNullOrEmpty(line.Direction) ? "" : "<i>(" + line.Direction + ")</i>\n") + "“" + line.Line + "”";
            for (int i = 0; i < _choices.Count; i++)
            {
                bool on = i < line.Choices.Count;
                _choices[i].rect.gameObject.SetActive(on);
                if (on) _choices[i].label.text = line.Choices[i].Text;
            }
        }

        private void Choose(int i)
        {
            var m = stage.Match;
            if (_talkingTo == null) { CloseCard(); return; }
            var a = m.Person(_talkingTo);
            var line = m.CurrentLine(a);
            if (line != null && i < line.Choices.Count)
            {
                stage.Command(new StoryCommand(StoryCommandKind.Talk, stage.LocalId, a.Id, line.Choices[i].Id));
                var reply = line.Choices[i].Reply;
                if (!string.IsNullOrEmpty(reply)) Say(First(a.Def.Name), reply);
            }
            CloseCard();
        }

        public void CloseCard()
        {
            _modal.gameObject.SetActive(false);
            _talkingTo = null;
        }

        /// <summary>The clue's text (after READ), on paper, with a CLOSE choice.</summary>
        private void ShowClue(StoryMatch m, string clueId)
        {
            int ci = m.Scenario.ClueIndex(clueId);
            if (ci < 0) return;
            var c = m.Scenario.Def.Clues[ci];
            _talkingTo = null;
            _modal.gameObject.SetActive(true);
            var doc = c.Document;
            string hand = "";
            if (doc != null && doc.Hand != null)                                       // people exist as data in Tomorrow too
                foreach (var who in m.Scenario.Def.People) if (who.Id == doc.Hand) hand = "  ·  IN " + who.Name.ToUpperInvariant() + "'S HAND";
            _cardHead.text = (c.Key ? "KEY CLUE  ·  " : "CLUE  ·  ") + (doc != null ? doc.Title.ToUpperInvariant() : RoomName(m, c.Room).ToUpperInvariant()) + hand;
            _cardBody.text = doc != null && doc.Lines.Count > 0 ? string.Join("\n", doc.Lines) : c.Text;
            Ui.Anchor((RectTransform)_cardBody.transform, new Vector2(0.5f, 1f), new Vector2(0, -250), new Vector2(980, 340));
            for (int i = 0; i < _choices.Count; i++) _choices[i].rect.gameObject.SetActive(i == 2);
            _choices[2].label.text = "Photograph it and move on.";
        }

        private static string RoomName(StoryMatch m, string roomId) => m.Map.TryRoom(roomId, out var r) ? r.Def.Name : roomId;

        // ---------------------------------------------------------------- events

        private void OnEvent(SimEvent e)
        {
            var m = stage.Match;
            switch (e.Kind)
            {
                case "story_clue":
                    if (e.Actor == stage.LocalId) ShowClue(m, e.Detail);
                    else Toast(NameOf(e.Actor) + " found something.");
                    break;
                case "understood_too_much":
                    if (m.Scenario.Def.Understood.Count > 0) foreach (var l in m.Scenario.Def.Understood) Say(l.Who, l.Text);
                    else Toast("The street door buzzes. Someone is climbing the stairs.", 5f);
                    break;
                case "echo": Say("", "(" + Caption(m, e.Detail) + ")"); break;
                case "timeline": if (e.Detail != null && e.Detail.Contains(".")) Say("", "(" + Caption(m, e.Detail) + ")"); break;
                case "intervention":
                    Toast((e.Actor == stage.LocalId ? "Done: " : NameOf(e.Actor) + ": ") + InterventionName(m, e.Detail));
                    int ii = m.Scenario.InterventionIndex(e.Detail ?? "");
                    if (ii >= 0 && e.Actor == stage.LocalId) foreach (var l in m.Scenario.Def.Interventions[ii].Lines) if (l.At == null) Say(l.Who, l.Text);
                    break;
                case "engage": Toast(e.Actor == stage.LocalId ? "You keep them talking. Stay close." : NameOf(e.Actor) + " is keeping someone talking."); break;
                case "engage_end": if (e.Actor == stage.LocalId) Toast("The conversation ends."); break;
                case "time_jump":
                    // "18:00 23:10": the card says where the clock lands (QA H8: no hard-coded hours)
                    var hop = (e.Detail ?? "").Split(' ');
                    _jumpSub.text = (hop.Length > 1 ? hop[1] : m.Clock) + "  ·  the Deadline";
                    _jumpUntil = Time.unscaledTime + 3f;          // cut to black now; hold at least 3 s
                    _jump.alpha = 1f;
                    if (CardOpen) CloseCard();                    // QA H7: a Today line's choices must not survive the jump
                    HidePrompts();
                    if (HollowLaws.Game.Harrow.HarrowRuntime.Instance != null) HollowLaws.Game.Harrow.HarrowRuntime.Instance.GoNight();
                    break;
                case "trust":
                    if (e.Actor != null && m.Scenario.HasPerson(e.Actor) && e.Detail != null)
                    {
                        // a subtle word, never a number (research/31 §7: trust is felt, not counted)
                        var parts = e.Detail.Split(' ');
                        if (parts.Length >= 3 && int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var from)
                            && int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var to))
                            Toast(First(m.Person(e.Actor).Def.Name) + (to > from ? " seems to warm to you." : " goes cold."), 2.5f);
                    }
                    break;
                case "noticed":
                    if (e.Detail != null && e.Detail.StartsWith(stage.LocalId + " ") && m.Scenario.HasPerson(e.Actor))
                    {
                        var who = m.Person(e.Actor);
                        string room = e.Detail.Substring(stage.LocalId.Length + 1);
                        string says = null;
                        foreach (var rule in who.Def.OnNotice) if (rule.Says != null && rule.Rooms.Contains(room)) { says = rule.Says; break; }
                        if (says != null) Say(First(who.Def.Name), says);
                        else Toast(First(who.Def.Name) + " has seen you.", 2.5f);
                    }
                    break;
                case "stage": if (e.Detail == "deadline") { ShowTitle(m); if (stage.SavePointWritten || !stage.Online) Toast("Saved. The file can be resumed at 23:10.", 3f + Mathf.Max(0f, _jumpUntil - Time.unscaledTime) + 2f); } break;
            }
        }

        private string NameOf(string playerId)
        {
            var net = stage.Net;
            if (net != null) foreach (var s in net.Slots) if (s.PlayerId == playerId) return s.Name;
            return playerId;
        }

        private static string InterventionName(StoryMatch m, string id)
        {
            int i = m.Scenario.InterventionIndex(id ?? "");
            return i >= 0 ? m.Scenario.Def.Interventions[i].Name : id;
        }

        /// <summary>A presentation key's caption: the case's `cues` text, else the key in words ("sound.piano_starts" -> "piano starts").</summary>
        private static string Caption(StoryMatch m, string key)
        {
            if (string.IsNullOrEmpty(key)) return "";
            var cue = m.Scenario.Def.Cue(key);
            if (cue != null) return cue.Text.TrimEnd('.');
            int dot = key.IndexOf('.');
            var s = dot >= 0 ? key.Substring(dot + 1) : key;
            return s.Replace('_', ' ');
        }

        private readonly Queue<string> _subtitles = new Queue<string>();

        /// <summary>A spoken line or a sound as a subtitle, queued after the ones showing.</summary>
        public void Say(string who, string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            _subtitles.Enqueue(string.IsNullOrEmpty(who) ? text : who + ":  " + text);
        }

        private void LateUpdate()
        {
            if (_subtitles.Count == 0 || Time.unscaledTime < _toastUntil - 0.2f) return;
            var line = _subtitles.Dequeue();
            Toast(line, Mathf.Clamp(line.Length * 0.06f, 2.2f, 5f));
        }

        public void Toast(string text, float seconds = 3f)
        {
            _toast.text = text;
            _toastUntil = Time.unscaledTime + seconds;
        }

        private void ShowTitle(StoryMatch m)
        {
            var st = m.Scenario.Def.Stages;
            string head = m.Stage == Stage.Tomorrow ? "TOMORROW" : m.Stage == Stage.Deadline ? "THE DEADLINE" : "TODAY";
            string sub = m.Stage == Stage.Tomorrow ? st.Tomorrow.Label : m.Stage == Stage.Deadline ? st.Deadline.Label : st.Today.Label;
            _titleText.text = head;
            _titleSub.text = (m.Scenario.Def.Name + "  ·  " + sub).ToUpperInvariant();
            _titleUntil = Time.unscaledTime + 4f + Mathf.Max(0f, _jumpUntil - Time.unscaledTime);   // after the jump's black
        }

        private bool _endShown;

        private void ShowEnd(CaseProgress p, StoryMatch m)
        {
            if (_endShown || p == null) return;
            _endShown = true;
            CloseCard();
            _end.gameObject.SetActive(true);
            if (p.Stage == CaseStage.TomorrowDone && m.Stage == Stage.Tomorrow)
            {
                _endHead.text = "YOU LEAVE TOMORROW";
                _endBody.text = $"{p.Clues.Count} clue{(p.Clues.Count == 1 ? "" : "s")} in the file. Back to the desk.";
            }
            else
            {
                _endHead.text = "23:40";
                var o = p.OutcomeId != null ? CaseDesk.FindOutcome(m.Scenario.Def, p.OutcomeId) : null;
                _endBody.text = o != null ? "Tomorrow has changed. Back to the desk to read it." : "Back to the desk.";
            }
        }
    }
}
