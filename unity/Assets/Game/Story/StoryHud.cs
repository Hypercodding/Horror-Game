using System.Collections.Generic;
using System.Globalization;
using HollowLaws.Game.Audio.Voice;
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
    /// choices; trust shows only as a subtle word), the clue card, toasts, and the end-of-stage card; in Today a WAIT button
    /// (let the clock run on, StoryCommandKind.Wait) and toasts for the D-21 seats (away, back, left, a dropped item).
    /// Built in code like the rest of the HUD; it reads the story and sends actions through <see cref="StoryStage.Command"/>.
    /// Text changes only when what it shows changed, and the objective and the prompts' candidates are rebuilt only when
    /// the story's state changes (<see cref="Signature"/>: the minute, the stage, a new event, who is in which room and in
    /// reach), so a steady frame allocates nothing (audit L1).
    /// Spoken lines carry their voice id (data: <c>id</c>): a person's line is said by their recorded voice from their head
    /// as its subtitle shows (<see cref="VoicePlayer"/>), the dialogue card's line as the card opens and the reply as the
    /// choice is made; the subtitle stays for the recording and is hidden when the player turns Subtitles off (the card
    /// keeps its words). A line with no recording (the player's own) is text only.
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
        private HollowLaws.Game.Office.LeaveCaseDialog _leaveDialog;
        private System.Func<bool> _backCard;
        private Text _jumpSub, _jumpHead;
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
        private StoryNotebook _notebook;
        /// <summary>A stuck nudge for this Warden waiting for the cards to close: lead index, level, source; -1: none.</summary>
        private int _hintLead = -1, _hintLevel;
        private string _hintSource;
        private int _engageMinute = -1;
        private int _clockMinute = -1;
        private VoicePlayer _voice;
        /// <summary>The spoken line showing (or being said, subtitles off) holds the queue until then.</summary>
        private float _sayUntil;

        // WAIT (Today): a round clock button bottom right, a caption under it ("WAIT", online "WAITING 1/3"), a small choice
        private RectTransform _wait, _waitChoice;
        private CanvasGroup _waitGroup;
        private Text _waitCaption;
        private bool _waitAllowed;
        private int _shownAsks = -1, _shownNeeded = -1;
        private bool _shownMine;
        private float _waitChoiceUntil;
        public const float WaitSize = 110f, WaitCaptionH = 30f;

        // the state the objective and the prompt candidates were built for (rebuilt only when it changes)
        private int _signature;
        private bool _built;
        private string _obj = "", _nextLine = "";

        /// <summary>What the HUD shows (tests and screenshots read them).</summary>
        public string ClockText => _clock != null ? _clock.text : "";
        public string ObjectiveText => _objective != null ? _objective.text : "";
        public string NextText => _next != null ? _next.text : "";
        public string ToastText => _toast != null && _toastGroup.alpha > 0.05f ? _toast.text : "";
        public string TitleText => _titleText != null ? _titleText.text : "";
        public bool TitleShowing => _title != null && _title.alpha > 0.05f;
        public bool CardOpen => _modal != null && _modal.gameObject.activeSelf;
        /// <summary>Any card is up: a dialogue or clue card, or the notebook (no prompts, no nudge over it).</summary>
        public bool AnyCard => CardOpen || (_notebook != null && _notebook.IsOpen);
        /// <summary>Today's notebook (tests open it).</summary>
        public StoryNotebook Notebook => _notebook;

        /// <summary>A dialogue card is up on this phone (the first-person hands lower out of its way).</summary>
        public static bool CardUp { get; private set; }
        public string CardText => CardOpen ? _cardHead.text + "|" + _cardBody.text : "";
        public bool EndShowing => _end != null && _end.gameObject.activeSelf;
        /// <summary>The WAIT button shows (Today) and the story would take an ask to wait from this Warden now.</summary>
        public bool WaitShown => _wait != null && _wait.gameObject.activeSelf;
        public bool WaitAllowed => WaitShown && _waitAllowed;
        public string WaitCaption => _waitCaption != null ? _waitCaption.text : "";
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

        /// <summary>One thing a prompt can offer (READ a clue, TALK to someone, an intervention, PICK UP): its key, label
        /// and action are made once and reused, so showing it every frame allocates nothing.</summary>
        private sealed class Spec
        {
            public string Key;
            public string Label;
            public System.Action Do;
            public string Why;            // the "why not yet" the label was built for (act prompts)
            public string Item;           // PICK UP: the story item
        }

        private enum CandKind : byte { Clue, Release, Engage, Talk, Act, Dropped }

        /// <summary>A prompt that may show while the story's state holds (its place on screen is checked every frame).</summary>
        private struct Cand
        {
            public CandKind Kind;
            public Spec Spec;
            public int Index;             // person index (Release/Engage/Talk), intervention index (Act)
            public Vector3 World;         // Clue, Dropped: where it is
            public Vec2 Sim;              // Dropped: where it lies
        }

        private readonly List<Cand> _cands = new List<Cand>(16);
        private Spec[] _clueSpecs, _talkSpecs, _ivSpecs, _releaseSpecs;
        private readonly Dictionary<string, Spec> _pickSpecs = new Dictionary<string, Spec>();

        private void Start()
        {
            if (font == null) font = stage.hud != null && stage.hud.font != null ? stage.hud.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _rounded = HudSprites.RoundedRect(96, 28);
            if (!TryGetComponent(out _voice)) _voice = gameObject.AddComponent<VoicePlayer>();
            Build();
            var hunt = gameObject.AddComponent<StoryHuntLines>();
            hunt.stage = stage;
            hunt.hud = this;
            stage.EventRaised += OnEvent;
            var m = stage.Match;
            // a stage opens under plain black until its floors are in (emulator QA 2026-10-18: Today's title faded up over
            // the bare stair core, the street and residents standing in the air while the levels streamed)
            if (HollowLaws.Game.Harrow.HarrowStreamer.Instance != null && !HollowLaws.Game.Harrow.HarrowStreamer.Instance.Ready)
            {
                _jumpHead.text = ""; _jumpSub.text = "";
                _jump.alpha = 1f;
                _jumpUntil = Time.unscaledTime + 0.3f;
            }
            ShowTitle(m);
        }

        private void OnDestroy()
        {
            if (stage != null) stage.EventRaised -= OnEvent;
            CardUp = false;
            if (_backCard != null) HollowLaws.Game.Player.BackStack.Remove(_backCard);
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
            _next.resizeTextForBestFit = true;                  // a lead's NEXT line names the place and the time
            _next.resizeTextMinSize = 18;
            _next.resizeTextMaxSize = 24;
            _next.verticalOverflow = VerticalWrapMode.Truncate;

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

            BuildWait();

            // Today's notebook: a button at the end of the task card, and its card (StoryNotebook)
            _notebook = gameObject.AddComponent<StoryNotebook>();
            _notebook.stage = stage;
            _notebook.font = font;
            _notebook.Build(_canvas, _objCard, _rounded);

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
            var jh = _jumpHead = Ui.Label("Head", jump, font, "THAT NIGHT", 64, TextAnchor.MiddleCenter, Paper);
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

            // Android back (audit M3): a dialogue card closes first, else the "leave the case?" dialog
            _leaveDialog = HollowLaws.Game.Office.LeaveCaseDialog.Create(transform, font);
            _backCard = () => { if (!CardOpen) return false; CloseCard(); return true; };
            HollowLaws.Game.Player.BackStack.Push(_backCard, 150);
        }

        /// <summary>WAIT: right of the toasts, left of crouch, under the torch and LEAVE slots (<see cref="WaitRect"/>).</summary>
        private void BuildWait()
        {
            var f = HudLayout.Current;
            // anchored bottom right; WardenHud moves it off a right cutout as it does crouch (WaitRect is the same place)
            var pos = new Vector2(-WaitFromRight, WaitCentreY);
            var icon = WaitIcon();
            if (stage.hud != null) _wait = stage.hud.RoundButton("Wait", _canvas, new Vector2(1, 0), pos, WaitSize, icon, OnWaitTapped);
            else
            {
                _wait = Ui.Img("Wait", _canvas, HudSprites.Disc(256, 0f), WardenHud.Glass);
                Ui.Anchor(_wait, new Vector2(1, 0), pos + new Vector2(HudLayout.EdgeShift(f, 1f), 0f), Vector2.one * WaitSize);
                if (icon != null) Ui.Img("Icon", _wait, icon, Color.white, inset: 0.25f);
                Ui.AddButton(_wait, OnWaitTapped);
            }
            if (icon == null)
            {
                // the icon did not import: the word instead of a white square
                var ic = _wait.Find("Icon");
                if (ic != null) ic.gameObject.SetActive(false);
                var w = Ui.Label("Word", _wait, font, "WAIT", 26, TextAnchor.MiddleCenter, Paper);
                Ui.Stretch((RectTransform)w.transform);
                w.raycastTarget = false;
            }
            _waitGroup = _wait.gameObject.AddComponent<CanvasGroup>();
            _waitCaption = Ui.Label("Caption", _wait, font, "WAIT", 22, TextAnchor.MiddleCenter, Paper);
            Ui.Anchor((RectTransform)_waitCaption.transform, new Vector2(0.5f, 0f), new Vector2(0, -WaitCaptionH * 0.5f - 4f), new Vector2(170, WaitCaptionH));
            _waitCaption.raycastTarget = false;
            _waitCaption.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
            _wait.gameObject.SetActive(false);

            // the choice: how long (the sim clamps to 30 minutes and to the end of Today)
            _waitChoice = Ui.Img("WaitChoice", _canvas, _rounded, new Color(0.05f, 0.06f, 0.07f, 0.85f), sliced: true);
            Ui.Anchor(_waitChoice, new Vector2(0.5f, 0f), Vector2.zero, new Vector2(WaitChoiceW, WaitChoiceH));   // HudLayout.Apply places it
            _waitChoice.GetComponent<Image>().raycastTarget = true;
            Register(_waitChoice);
            string[] args = { "+15", "+30" };
            string[] labels = { "+15 MIN", "+30 MIN" };
            for (int i = 0; i < 2; i++)
            {
                var b = Ui.Img("Choice" + i, _waitChoice, _rounded, WardenHud.Amber, sliced: true);
                Ui.Anchor(b, new Vector2(0.5f, 0.5f), new Vector2(i == 0 ? -70f : 70f, 0f), new Vector2(130, 62));
                var l = Ui.Label("Label", b, font, labels[i], 28, TextAnchor.MiddleCenter, Ink);
                Ui.Stretch((RectTransform)l.transform);
                l.raycastTarget = false;
                string arg = args[i];
                Ui.AddButton(b, () => { RequestWait(arg); CloseWaitChoice(); });
            }
            _waitChoice.gameObject.SetActive(false);
        }

        public const float WaitChoiceW = 290f, WaitChoiceH = 90f;

        /// <summary>The WAIT button's place (canvas units, origin bottom left): left of crouch, below the torch and LEAVE
        /// slots, right of the bottom-centre toasts (which keep clear of it: <see cref="WaitObstacle"/>).</summary>
        public static Rect WaitRect(HudLayout.Frame f) => HudLayout.Centred(f.W - f.SafeRight - WaitFromRight, WaitCentreY, WaitSize, WaitSize);
        public const float WaitFromRight = 360f, WaitCentreY = 30f + WaitCaptionH + WaitSize * 0.5f;

        /// <summary>The button and its caption together (what a bottom card must keep clear of).</summary>
        public static Rect WaitObstacle(HudLayout.Frame f)
        {
            var b = WaitRect(f);
            return Rect.MinMaxRect(b.center.x - 85f, b.yMin - WaitCaptionH - 8f, b.center.x + 85f, b.yMax);
        }

        /// <summary>The choice card (+15 MIN | +30 MIN) just above the button: left of crouch, under the torch and LEAVE.</summary>
        public static Rect WaitChoiceRect(HudLayout.Frame f)
        {
            var b = WaitRect(f);
            return HudLayout.Centred(b.center.x - 55f, b.yMax + HudLayout.Gap + WaitChoiceH * 0.5f, WaitChoiceW, WaitChoiceH);
        }

        private static Sprite _waitSprite;

        /// <summary>The clock icon (tools/hl/icons.py wait_clock -> Resources/UI/ic_wait.png), made a sprite once.</summary>
        private static Sprite WaitIcon()
        {
            if (_waitSprite != null) return _waitSprite;
            var tex = Resources.Load<Texture2D>("UI/ic_wait");
            if (tex == null) return null;
            _waitSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            return _waitSprite;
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
            // the bottom-centre strip between the stick and the crouch button: never under the interaction prompt (owner QA 2026-10-17),
            // and clear of WAIT in Today
            bool waitSlot = m.Stage == Stage.Today;
            HudLayout.Apply(_toastCard, waitSlot ? HudLayout.FitCentre(f, 32f, 96f, 900f, WaitObstacle(f)) : HudLayout.FitBottom(f, 64f, 64f, 900f), f);
            if (m.Minute != _clockMinute || _shownClock == null)
            {
                _clockMinute = m.Minute;
                string c = m.Stage == Stage.Tomorrow ? "TOMORROW  ·  " + m.Clock : m.Stage == Stage.Deadline ? "DEADLINE  ·  " + m.Clock : "TODAY  ·  " + m.Clock;
                if (c != _shownClock) { _shownClock = c; _clock.text = c; _clock.color = m.Stage == Stage.Deadline ? Red : Paper; }
            }
            var me = PlayerPos();
            int sig = Signature(m, me);
            if (!_built || sig != _signature)
            {
                _built = true;
                _signature = sig;
                Objectives(m, out _obj, out _nextLine);
                BuildCandidates(m);
            }
            if (!ReferenceEquals(_obj, _shownObjective)) { _shownObjective = _obj; _objective.text = _obj; }
            if (!ReferenceEquals(_nextLine, _shownNext)) { _shownNext = _nextLine; _next.text = _nextLine; }

            // the title waits for the black card to lift, so the two never print over each other (shot 21: THE DEADLINE on THAT NIGHT)
            if (_jump.alpha > 0.05f && _titleUntil > Time.unscaledTime) _titleUntil = Mathf.Max(_titleUntil, Time.unscaledTime + 4f);
            _title.alpha = _jump.alpha > 0.05f ? 0f : Mathf.MoveTowards(_title.alpha, Time.unscaledTime < _titleUntil ? 1f : 0f, Time.unscaledDeltaTime * 1.2f);
            CardUp = AnyCard;
            // a resumed save or a guest joining after the jump never sees time_jump: follow the sim's light (idempotent)
            if (m.Light == "night" && HollowLaws.Game.Harrow.HarrowRuntime.Instance != null && HollowLaws.Game.Harrow.HarrowRuntime.Instance.GoNight())
                _jumpUntil = Time.unscaledTime + 0.5f;       // QA H5: the swap after a resume or a late join happens under black too
            bool streaming = HollowLaws.Game.Harrow.HarrowStreamer.Instance != null && !HollowLaws.Game.Harrow.HarrowStreamer.Instance.Ready;
            if (_jump.alpha > 0f || Time.unscaledTime < _jumpUntil)
                _jump.alpha = Time.unscaledTime < _jumpUntil || streaming ? 1f : Mathf.MoveTowards(_jump.alpha, 0f, Time.unscaledDeltaTime * 0.5f);
            _jump.blocksRaycasts = _jump.alpha > 0.05f;
            _toastGroup.alpha = Mathf.MoveTowards(_toastGroup.alpha, Time.unscaledTime < _toastUntil ? 1f : 0f, Time.unscaledDeltaTime * 3f);

            _notebook.Tick(m, _signature, !stage.Ended && _jump.alpha < 0.05f && !CardOpen);
            if (stage.Ended) { ShowEnd(stage.EndProgress, m); HidePrompts(); _leave.gameObject.SetActive(false); UpdateWait(m, false); return; }
            UpdateWait(m, !AnyCard && _jump.alpha < 0.05f);
            if (_hintLead >= 0 && !AnyCard && _jump.alpha < 0.05f) ShowHint(m);
            if (m.Minute != _engageMinute) { _engageMinute = m.Minute; EngageLines(m); }
            if (AnyCard || _waitChoice.gameObject.activeSelf) { HidePrompts(); return; }
            UpdatePrompts(m, me);
            bool atExit = m.Tomorrow != null && m.Tomorrow.RoomOf(PlayerPos()).Id == m.Scenario.Def.Stages.Tomorrow.ExitRoom;
            if (_leave.gameObject.activeSelf != atExit) _leave.gameObject.SetActive(atExit);
        }

        private Vec2 PlayerPos() => stage.PlayerPos(stage.LocalId, out var p) ? p : default;

        /// <summary>The objective and the NEXT line, in plain words, from the story's state (only when <see cref="Signature"/>
        /// changed: the sim's checks build strings).</summary>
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
            // Today and the Deadline: the notebook (StoryMatch.Leads) says what is most urgent, where and by when
            m.RankLeads(_ranked);
            int known = 0;
            for (int i = 0; i < m.Leads.Leads.Count; i++) if (m.LeadKnown(i)) known++;
            obj = m.Stage == Stage.Deadline ? "The deadline: stop what happens at 23:20." : "Change what happens tonight.";
            if (known > 0) obj += _ranked.Count == 0 ? "   ·   notebook: nothing left to do" : "   ·   " + _ranked.Count + " lead" + (_ranked.Count == 1 ? "" : "s") + " open";
            // something you can do right here comes first (the prompt is on it)
            string here = null;
            foreach (var iv in m.Scenario.Def.Interventions)
                if (iv.Kind == "act" && m.WhyNot(stage.LocalId, iv.Id) == null) { here = iv.Name; break; }
            string lead = _ranked.Count > 0 ? m.LeadNextLine(_ranked[0]) : null;
            next = here != null ? "NEXT  ·  Here: " + here
                : lead != null ? "NEXT  ·  " + lead
                : known == 0 ? "NEXT  ·  You brought nothing back from the scene. Ask the porter about the residents."
                : m.Stage == Stage.Deadline ? "NEXT  ·  Nothing more in the notebook. Be where you're needed at 23:20."
                : "NEXT  ·  Nothing more in the notebook. WAIT for tonight, or keep watch.";
        }

        private readonly List<int> _ranked = new List<int>(8);

        // ---------------------------------------------------------------- prompts

        private void HidePrompts()
        {
            foreach (var p in _prompts) if (p.Shown) { p.Shown = false; p.Rect.gameObject.SetActive(false); }
        }

        private int _used;

        /// <summary>
        /// What the objective and the prompts depend on, as one number (no allocation): the stage, the story minute, the
        /// count of story events (flags, clues, trust, conversations, interventions, dropped items all come with one), the
        /// room you are in, and per person their room, whether they are here at all, their trust, and whether they are within
        /// talking range and each engage's range of you. Positions on screen are checked every frame; the sim's rules only
        /// when this changes.
        /// </summary>
        private int Signature(StoryMatch m, Vec2 me)
        {
            unchecked
            {
                int h = (int)m.Stage * 7919 + m.Minute;
                h = h * 31 + (stage.Net != null ? stage.Net.StoryEvents.Count : m.Events.Count);
                h = h * 31 + m.Map.NearestRoom(me).Index;
                h = h * 31 + me.Floor;
                if (!m.Living) return h;
                var defs = m.Scenario.Def.Interventions;
                foreach (var a in m.People)
                {
                    h = h * 31 + (a.Offsite ? 1 : 2);
                    if (a.Offsite) continue;
                    h = h * 31 + m.Map.NearestRoom(a.Pos).Index;
                    h = h * 31 + a.Trust;
                    float d = a.Pos.Floor == me.Floor ? Vec2.Distance(a.Pos, me) : float.MaxValue;
                    int bits = d <= StoryMatch.TalkRangeM ? 1 : 0;
                    for (int i = 0, k = 1; i < defs.Count; i++)
                        if (defs[i].Kind == "engage" && defs[i].Person == a.Id) { k <<= 1; if (d <= defs[i].RangeM) bits |= k; }
                    h = h * 31 + bits;
                }
                return h;
            }
        }

        /// <summary>Which prompts may show while the story's state holds (the sim's rules, run only on a change).</summary>
        private void BuildCandidates(StoryMatch m)
        {
            _cands.Clear();
            var def = m.Scenario.Def;
            if (_clueSpecs == null || _clueSpecs.Length != def.Clues.Count) _clueSpecs = new Spec[def.Clues.Count];
            if (_talkSpecs == null || _talkSpecs.Length != def.People.Count) _talkSpecs = new Spec[def.People.Count];
            if (_ivSpecs == null || _ivSpecs.Length != def.Interventions.Count) { _ivSpecs = new Spec[def.Interventions.Count]; _releaseSpecs = new Spec[def.Interventions.Count]; }
            if (m.Tomorrow != null)
            {
                // the case's clues: a marker in their room (StoryMarkers); READ when you face it close by
                for (int ci = 0; ci < def.Clues.Count; ci++)
                {
                    var c = def.Clues[ci];
                    if (m.Progress.Clues.Contains(c.Id) || !StoryMarkers.ClueSpot(m, c.Id, out var at)) continue;
                    var spec = _clueSpecs[ci];
                    if (spec == null)
                    {
                        string id = c.Id;
                        spec = _clueSpecs[ci] = new Spec { Key = "read " + id, Label = "READ", Do = () => stage.Command(new StoryCommand(StoryCommandKind.InspectClue, stage.LocalId, id)) };
                    }
                    _cands.Add(new Cand { Kind = CandKind.Clue, Spec = spec, World = stage.ToUnity(at, 0.9f) });
                }
                return;
            }
            var sp = m.PlayerById(stage.LocalId);
            // people: TALK when they have a line for you; KEEP TALKING when an engage intervention is possible
            for (int pi = 0; pi < m.People.Count; pi++)
            {
                var a = m.People[pi];
                if (a.Offsite) continue;
                int held = HeldIndex(m, pi);
                if (held >= 0)
                {
                    var rs = _releaseSpecs[held];
                    if (rs == null)
                    {
                        string ivId = def.Interventions[held].Id;
                        rs = _releaseSpecs[held] = new Spec { Key = "release " + a.Id, Label = "LET " + First(a.Def.Name) + " GO", Do = () => stage.Command(new StoryCommand(StoryCommandKind.Release, stage.LocalId, ivId)) };
                    }
                    _cands.Add(new Cand { Kind = CandKind.Release, Spec = rs, Index = pi });
                    continue;
                }
                for (int ii = 0; ii < def.Interventions.Count; ii++)
                {
                    var iv = def.Interventions[ii];
                    if (iv.Kind != "engage" || iv.Person != a.Id || m.WhyNot(stage.LocalId, iv.Id) != null) continue;
                    var es = _ivSpecs[ii];
                    if (es == null)
                    {
                        string ivId = iv.Id;
                        es = _ivSpecs[ii] = new Spec { Key = "engage " + iv.Id, Label = iv.Name.ToUpperInvariant(), Do = () => stage.Command(new StoryCommand(StoryCommandKind.Intervene, stage.LocalId, ivId)) };
                    }
                    _cands.Add(new Cand { Kind = CandKind.Engage, Spec = es, Index = pi });
                }
                if (sp != null && m.CurrentLine(a) != null && m.CanTalk(sp, a))
                {
                    var ts = _talkSpecs[pi];
                    if (ts == null)
                    {
                        string pid = a.Id;
                        ts = _talkSpecs[pi] = new Spec { Key = "talk " + pid, Label = "TALK  ·  " + First(a.Def.Name).ToUpperInvariant(), Do = () => OpenDialogue(pid) };
                    }
                    _cands.Add(new Cand { Kind = CandKind.Talk, Spec = ts, Index = pi });
                }
            }
            // interventions where they are done: a marker (StoryMarkers); the prompt says what, or why not yet
            for (int ii = 0; ii < def.Interventions.Count; ii++)
            {
                var iv = def.Interventions[ii];
                if (iv.Kind != "act") continue;
                var why = m.WhyNot(stage.LocalId, iv.Id);
                if (why != null && (why.StartsWith("you don't know", System.StringComparison.Ordinal) || why == "already done" || why == "not here")) continue;
                var s = _ivSpecs[ii];
                if (s == null)
                {
                    string ivId = iv.Id;
                    s = _ivSpecs[ii] = new Spec
                    {
                        Key = "do " + ivId, Label = iv.Name.ToUpperInvariant(),
                        Do = () =>
                        {
                            var w = stage.WhyNot(ivId);
                            if (w != null) Toast(w);
                            else stage.Command(new StoryCommand(StoryCommandKind.Intervene, stage.LocalId, ivId));
                        },
                    };
                }
                if (s.Why != why)
                {
                    s.Why = why;
                    s.Label = why == null ? iv.Name.ToUpperInvariant() : iv.Name.ToUpperInvariant() + "\n<size=20>" + why + "</size>";
                }
                _cands.Add(new Cand { Kind = CandKind.Act, Spec = s, Index = ii });
            }
            // D-21: what an away Warden dropped, where it lies
            foreach (var d in m.Dropped)
            {
                if (!_pickSpecs.TryGetValue(d.Item, out var ps))
                {
                    string item = d.Item;
                    ps = new Spec { Key = "pick " + item, Item = item, Label = "PICK UP  ·  " + ItemName(item).ToUpperInvariant(), Do = () => stage.Command(new StoryCommand(StoryCommandKind.PickUp, stage.LocalId, item)) };
                    _pickSpecs[item] = ps;
                }
                _cands.Add(new Cand { Kind = CandKind.Dropped, Spec = ps, Sim = d.Pos, World = stage.ToUnity(d.Pos, 0.25f) });
            }
        }

        /// <summary>The prompts this frame: each candidate that is on your floor, in reach and faced (no allocation).</summary>
        private void UpdatePrompts(StoryMatch m, Vec2 me)
        {
            _used = 0;
            var cam = stage.playerCamera;
            for (int i = 0; i < _cands.Count; i++)
            {
                var c = _cands[i];
                switch (c.Kind)
                {
                    case CandKind.Clue:
                        if (WorldPrompt.Sees(cam, c.World, 2.6f, 42f)) Use(c.Spec, c.World);
                        break;
                    case CandKind.Release:
                    case CandKind.Engage:
                    case CandKind.Talk:
                    {
                        if (c.Index >= m.People.Count) break;
                        var a = m.People[c.Index];
                        if (a.Offsite || a.Pos.Floor != me.Floor || Vec2.Distance(a.Pos, me) > 3.2f) break;
                        var head = stage.ToUnity(a.Pos, 1.55f);
                        if (!WorldPrompt.Sees(cam, head, 3.6f, 50f, 1.0f)) break;
                        // the label sits at chest height, never over the face (emulator QA 2026-10-18: TALK covered Irene's face)
                        Use(c.Spec, c.Kind == CandKind.Engage ? head + Vector3.up * 0.3f : stage.ToUnity(a.Pos, 1.05f));
                        break;
                    }
                    case CandKind.Act:
                    {
                        if (!StoryMarkers.InterventionSpot(m, m.Scenario.Def.Interventions[c.Index].Id, me, out var at)) break;
                        var world = stage.ToUnity(at, 1.0f);
                        if (WorldPrompt.Sees(cam, world, 3.2f, 45f)) Use(c.Spec, world);
                        break;
                    }
                    case CandKind.Dropped:
                        if (c.Sim.Floor != me.Floor || Vec2.Distance(c.Sim, me) > StoryMatch.PickUpRangeM) break;
                        if (WorldPrompt.Sees(cam, c.World, StoryMatch.PickUpRangeM + 1.2f, 60f, 0.8f)) Use(c.Spec, c.World);
                        break;
                }
            }
            for (int i = _used; i < _prompts.Count; i++)
                if (_prompts[i].Shown) { _prompts[i].Shown = false; _prompts[i].Rect.gameObject.SetActive(false); }
        }

        /// <summary>A story item's words ("story.contact_sheets" -> "contact sheets").</summary>
        private static string ItemName(string item)
        {
            if (string.IsNullOrEmpty(item)) return "";
            int dot = item.IndexOf('.');
            return (dot >= 0 ? item.Substring(dot + 1) : item).Replace('_', ' ');
        }

        private static string First(string name) { int s = name.IndexOf(' '); return s > 0 ? name.Substring(0, s) : name; }

        /// <summary>The engage intervention (its index) this Warden holds with a person, or -1.</summary>
        private int HeldIndex(StoryMatch m, int personIndex)
        {
            foreach (var e in m.Engagements)
                if (e.PlayerId == stage.LocalId && e.Person == personIndex) return e.Intervention;
            return -1;
        }

        private void Use(Spec spec, Vector3 world)
        {
            if (_used >= _prompts.Count) return;
            var p = _prompts[_used];
            if (!p.Shown) { p.Shown = true; p.Rect.gameObject.SetActive(true); }
            if (!ReferenceEquals(p.Key, spec.Key) || !ReferenceEquals(p.Label.text, spec.Label)) { p.Key = spec.Key; p.Label.text = spec.Label; }
            p.Do = spec.Do;
            var avoid = _used > 0 ? _prompts[_used - 1].Rect : null;
            if (!WorldPrompt.Place(p.Rect, stage.playerCamera, world, avoid)) { p.Shown = false; p.Rect.gameObject.SetActive(false); return; }
            _used++;
        }

        // ---------------------------------------------------------------- WAIT

        /// <summary>WAIT shows in Today (not under a card, not in the jump's black); bright when the story would take an ask
        /// from this Warden now (<see cref="StoryMatch.WhyNotWait(string)"/>), dim otherwise. Online its caption counts the
        /// asks ("WAITING 1/3"). No allocation unless the count changed.</summary>
        private void UpdateWait(StoryMatch m, bool canShow)
        {
            bool show = canShow && m.Stage == Stage.Today && !m.Finished;
            if (_wait.gameObject.activeSelf != show) _wait.gameObject.SetActive(show);
            if (!show) { if (_waitChoice.gameObject.activeSelf) CloseWaitChoice(); return; }
            _waitAllowed = m.WhyNotWait(stage.LocalId) == null;
            float alpha = _waitAllowed ? 1f : 0.4f;
            if (Mathf.Abs(_waitGroup.alpha - alpha) > 0.01f) _waitGroup.alpha = alpha;
            int asks = m.WaitAsks, needed = m.WaitAsksNeeded;
            var me = m.PlayerById(stage.LocalId);
            bool mine = me != null && me.WaitVote >= 0;
            if (asks != _shownAsks || needed != _shownNeeded || mine != _shownMine)
            {
                _shownAsks = asks; _shownNeeded = needed; _shownMine = mine;
                _waitCaption.text = asks > 0 && needed > 1 ? "WAITING " + asks + "/" + needed : "WAIT";
                _waitCaption.color = mine ? WardenHud.Amber : Paper;
            }
            if (_waitChoice.gameObject.activeSelf)
            {
                if (!_waitAllowed || Time.unscaledTime > _waitChoiceUntil) CloseWaitChoice();
                else HudLayout.Apply(_waitChoice, WaitChoiceRect(HudLayout.Current), HudLayout.Current);
            }
        }

        private void OnWaitTapped()
        {
            var m = stage.Match;
            if (m == null) return;
            var me = m.PlayerById(stage.LocalId);
            if (me != null && me.WaitVote >= 0)
            {
                // asked already (online, waiting for the others): a second tap takes the ask back
                stage.Command(new StoryCommand(StoryCommandKind.Wait, stage.LocalId, null));
                Toast("You don't want to wait any more.", 2f);
                return;
            }
            var why = m.WhyNotWait(stage.LocalId);
            if (why != null) { Toast("You can't wait now: " + why + ".", 2.5f); return; }
            if (_waitChoice.gameObject.activeSelf) { CloseWaitChoice(); return; }
            _waitChoice.gameObject.SetActive(true);
            _waitChoiceUntil = Time.unscaledTime + 6f;
            HudLayout.Apply(_waitChoice, WaitChoiceRect(HudLayout.Current), HudLayout.Current);
        }

        private void CloseWaitChoice() => _waitChoice.gameObject.SetActive(false);

        /// <summary>Ask the story to let the clock run on ("+15", "+30" or "HH:MM"; the sim clamps it). Solo it runs at once;
        /// online when every Warden in play has asked.</summary>
        public void RequestWait(string arg)
        {
            var m = stage.Match;
            if (m == null) return;
            var why = m.WhyNotWait(stage.LocalId);
            if (why != null) { Toast("You can't wait now: " + why + ".", 2.5f); return; }
            stage.Command(new StoryCommand(StoryCommandKind.Wait, stage.LocalId, arg));
            if (stage.Online && m.WaitAsksNeeded > 1) Toast("You want to wait. The others have to agree.", 2.5f);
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
            _cardBody.text = "“" + line.Line + "”";            // what they do (line.Action) is played, never printed
            float said = Voice(line.Id, personId, VoiceKind.InPerson);   // the card's words are always shown
            if (actors != null) actors.BeginTalk(personId, line.Beat, said > 0f);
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
                // their answer follows at once, in their voice (it cuts what is left of their line), before anything queued
                float said = string.IsNullOrEmpty(reply) ? 0f : SayNow(First(a.Def.Name), reply, line.Id + "." + line.Choices[i].Id, a.Id, VoiceKind.InPerson);
                if (actors != null) actors.EndTalk(said > 0f ? said + 0.2f : string.IsNullOrEmpty(reply) ? 0.5f : Mathf.Clamp(reply.Length * 0.06f, 2.2f, 5f), said > 0f);
                _talkingTo = null;                                   // answered: closing the card must not cut the reply
            }
            CloseCard();
        }

        public void CloseCard()
        {
            if (_talkingTo != null)
            {
                if (actors != null) actors.EndTalk(0.6f);                         // walked off without answering
                if (_voice != null) _voice.Stop(_talkingTo);                      // and their line stops with the card
            }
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
                    if (m.Scenario.Def.Understood.Count > 0) foreach (var l in m.Scenario.Def.Understood) Say(l.Who, l.Text, l.Id, PersonNamed(m, l.Who));
                    else Toast("The street door buzzes. Someone is climbing the stairs.", 5f);
                    break;
                case "echo": Say("", "(" + Caption(m, e.Detail) + ")"); break;
                case "timeline": if (e.Detail != null && e.Detail.Contains(".")) Say("", "(" + Caption(m, e.Detail) + ")"); break;
                case "intervention":
                    Toast((e.Actor == stage.LocalId ? "Done: " : NameOf(e.Actor) + ": ") + InterventionName(m, e.Detail));
                    int ii = m.Scenario.InterventionIndex(e.Detail ?? "");
                    if (ii >= 0 && e.Actor == stage.LocalId) foreach (var l in m.Scenario.Def.Interventions[ii].Lines) if (l.At == null) Say(l.Who, l.Text, l.Id, PersonNamed(m, l.Who));
                    break;
                case "engage":
                    Toast(e.Actor == stage.LocalId ? "You keep them talking. Stay close." : NameOf(e.Actor) + " is keeping someone talking.");
                    if (e.Actor == stage.LocalId) EngageLines(m);          // this minute's line too, not only the next one's
                    break;
                case "lead": LeadEvent(m, e); break;
                case "hint":
                    // a stuck nudge for this Warden only (online every phone sees it); shown when no card is up
                    if (e.Actor == stage.LocalId && e.Detail != null)
                    {
                        var hp = e.Detail.Split(' ');
                        int li = hp.Length == 3 ? m.Leads.LeadIndex(hp[0]) : -1;
                        if (li >= 0 && int.TryParse(hp[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var lv)) { _hintLead = li; _hintLevel = lv; _hintSource = hp[2]; }
                    }
                    break;
                case "engage_end":
                    if (e.Actor == stage.LocalId)
                    {
                        // ended early (walked away, the jump): the release line if the case has one
                        int ri = m.Scenario.InterventionIndex((e.Detail ?? "").Split(' ')[0]);
                        var rel = ri >= 0 ? m.Scenario.Def.Interventions[ri].ReleaseLine : null;
                        if (rel != null && e.Detail != null && !e.Detail.EndsWith(" window")) Say(rel.Who, rel.Text, rel.Id, PersonNamed(m, rel.Who));
                        else Toast("The conversation ends.");
                    }
                    break;
                case "time_jump":
                    // "18:00 23:10": the card says where the clock lands (QA H8: no hard-coded hours)
                    var hop = (e.Detail ?? "").Split(' ');
                    _jumpHead.text = "THAT NIGHT";
                    _jumpSub.text = (hop.Length > 1 ? hop[1] : m.Clock) + "  ·  the Deadline";
                    _jumpUntil = Time.unscaledTime + 3f;          // cut to black now; hold at least 3 s
                    _jump.alpha = 1f;
                    if (CardOpen) CloseCard();                    // QA H7: a Today line's choices must not survive the jump
                    HidePrompts();
                    CloseWaitChoice();
                    if (actors != null) actors.SnapAt(e.Tick);   // everyone is somewhere else five hours later
                    if (HollowLaws.Game.Harrow.HarrowRuntime.Instance != null) HollowLaws.Game.Harrow.HarrowRuntime.Instance.GoNight();
                    break;
                case "trust":
                    if (e.Actor != null && m.Scenario.HasPerson(e.Actor) && e.Detail != null)
                    {
                        // a subtle word, never a number (research/31 §7: trust is felt, not counted)
                        var parts = e.Detail.Split(' ');
                        if (parts.Length >= 3 && int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var from)
                            && int.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var to))
                            Say("", First(m.Person(e.Actor).Def.Name) + (to > from ? " seems to warm to you." : " goes cold."));   // after their reply
                    }
                    break;
                case "noticed":
                    if (e.Detail != null && e.Detail.StartsWith(stage.LocalId + " ") && m.Scenario.HasPerson(e.Actor))
                    {
                        var who = m.Person(e.Actor);
                        string room = e.Detail.Substring(stage.LocalId.Length + 1);
                        string says = null, sayId = null;
                        foreach (var rule in who.Def.OnNotice) if (rule.Says != null && rule.Rooms.Contains(room)) { says = rule.Says; sayId = rule.Id; break; }
                        if (says != null) Say(First(who.Def.Name), says, sayId, who.Id);
                        else Toast(First(who.Def.Name) + " has seen you.", 2.5f);
                    }
                    break;
                // D-21 seats: who stepped away, came back, left; what they dropped and who has it now
                case "away":
                    if (e.Actor != stage.LocalId)
                        Say("", NameOf(e.Actor) + (e.Detail == "disconnected" ? " lost the connection. Their place is kept for now." : " stepped away. Their place is kept for now."));
                    break;
                case "returned": Say("", e.Actor == stage.LocalId ? "You are back." : NameOf(e.Actor) + " is back."); break;
                case "left":
                    if (e.Actor != stage.LocalId) Say("", NameOf(e.Actor) + (e.Detail == "hold_expired" ? " did not come back." : " has left the case."));
                    break;
                case "dropped":
                {
                    // "story.contact_sheets room.laundry"
                    var d = (e.Detail ?? "").Split(' ');
                    string what = ItemName(d[0]), where = d.Length > 1 ? RoomName(m, d[1]) : "";
                    Say("", NameOf(e.Actor) + " dropped the " + what + (where.Length > 0 ? " in " + where : "") + ".");
                    break;
                }
                case "picked_up": Say("", (e.Actor == stage.LocalId ? "You have the " : NameOf(e.Actor) + " has the ") + ItemName(e.Detail) + "."); break;
                case "recovered":
                {
                    var d = (e.Detail ?? "").Split(' ');
                    string who = e.Actor != null && m.Scenario.HasPerson(e.Actor) ? First(m.Person(e.Actor).Def.Name) : "Someone";
                    Say("", who + " has the " + ItemName(d[0]) + " back.");
                    break;
                }
                // WAIT: someone asks, the clock runs, it stops (why)
                case "wait_ask":
                    if (e.Actor != stage.LocalId && e.Detail != null && e.Detail != "none" && e.Detail != "lapsed")
                        Toast(NameOf(e.Actor) + " wants to wait until " + e.Detail + ". Tap WAIT to agree.", 3f);
                    else if (e.Actor == stage.LocalId && e.Detail == "lapsed") Toast("Nobody else wanted to wait.", 2.5f);
                    break;
                case "wait_start": CloseWaitChoice(); break;
                case "wait_end":
                    if (actors != null) actors.SnapAt(e.Tick);   // people moved a long way in one frame
                    WaitEnded(m, e.Detail);
                    break;
                case "stage": if (e.Detail == "deadline") { ShowTitle(m); if (stage.SavePointWritten || !stage.Online) Toast("Saved. The file can be resumed at 23:10.", 3f + Mathf.Max(0f, _jumpUntil - Time.unscaledTime) + 2f); } break;
            }
        }

        /// <summary>A lead's step opened, was done or was missed ("open 0", "done 1", "failed 0"): say so, in words.</summary>
        private void LeadEvent(StoryMatch m, SimEvent e)
        {
            int li = m.Leads.LeadIndex(e.Actor ?? "");
            if (li < 0 || e.Detail == null) return;
            int sp = e.Detail.IndexOf(' ');
            if (sp < 0 || !int.TryParse(e.Detail.Substring(sp + 1), NumberStyles.Integer, CultureInfo.InvariantCulture, out var si)) return;
            var lead = m.Leads.Leads[li];
            if (si < 0 || si >= lead.Steps.Count) return;
            var step = lead.Steps[si];
            switch (e.Detail.Substring(0, sp))
            {
                case "open": Say("", "NOTEBOOK  ·  Now: " + step.Text + " \u2014 " + (m.StepWindow(m.Leads.First[li] + si) is int w && w >= 0 ? m.Leads.Steps[m.Leads.First[li] + si].Windows[w].Place : step.Place)); break;
                case "done": Say("", "NOTEBOOK  ·  Done: " + step.DoneText); break;
                case "failed": Say("", "NOTEBOOK  ·  Too late: " + step.FailedText); break;
            }
        }

        /// <summary>The porter's nudge, now no card is up: in person, or by the lobby phone and up the stairwell.</summary>
        private void ShowHint(StoryMatch m)
        {
            var line = m.Leads.Hint(_hintLead, _hintSource, _hintLevel);
            _hintLead = -1;
            if (line == null) return;
            var stuck = m.Leads.Def;
            string who = stuck != null && m.Scenario.HasPerson(stuck.Stuck.Person) ? First(m.Person(stuck.Stuck.Person).Def.Name) : "";
            if (_hintSource == "phone")
            {
                // the ring is heard from the lobby, through the floors (HarrowCueAudio muffles it by distance)
                var cues = stage.GetComponent<HollowLaws.Game.Audio.Harrow.HarrowCueAudio>();
                if (cues != null && stuck != null && !string.IsNullOrEmpty(stuck.Stuck.PhoneCue)) cues.PlayCue(stuck.Stuck.PhoneCue);
                // the ring is the cue above; then Ade himself calls it up the stairwell, from where he stands (no stage text)
                Say(who + ", below", line.Text, line.Id, stuck != null ? stuck.Stuck.Person : null);
            }
            else Say(who, line.Text, line.Id, stuck != null ? stuck.Stuck.Person : null);
        }

        /// <summary>While this Warden keeps someone talking (an engage), what they say at each story minute.</summary>
        private void EngageLines(StoryMatch m)
        {
            foreach (var en in m.Engagements)
            {
                if (en.PlayerId != stage.LocalId) continue;
                var iv = m.Scenario.Def.Interventions[en.Intervention];
                string clock = m.Clock;
                foreach (var l in iv.Lines) if (l.At == clock) Say(l.Who, l.Text, l.Id, PersonNamed(m, l.Who));
            }
        }

        /// <summary>"15:30 reached", "15:22 noticed person.irene_vale", "hunting person.x", "caught", "engage", "away".</summary>
        private void WaitEnded(StoryMatch m, string detail)
        {
            if (string.IsNullOrEmpty(detail)) return;
            int sp = detail.IndexOf(' ');
            string at = sp > 0 ? detail.Substring(0, sp) : detail, why = sp > 0 ? detail.Substring(sp + 1) : "";
            string person = null;
            int ps = why.IndexOf(' ');
            if (ps > 0)
            {
                var id = why.Substring(ps + 1);
                if (m.Scenario.HasPerson(id)) person = First(m.Person(id).Def.Name);
                why = why.Substring(0, ps);
            }
            switch (why)
            {
                case "time_jump": return;                                     // the jump's own black card says it
                case "reached": Toast("You wait. It is " + at + ".", 3f); break;
                case "noticed": Toast((person ?? "Someone") + " has seen you. It is " + at + ".", 3.5f); break;
                case "hunting": Toast("Someone is looking for you. It is " + at + ".", 3.5f); break;
                case "caught": Toast("The wait is over: someone was caught. It is " + at + ".", 3.5f); break;
                case "engage": Toast("Someone is talking to someone. It is " + at + ".", 3f); break;
                case "away": Toast("A Warden stepped away. The wait stops at " + at + ".", 3f); break;
                default: Toast("The wait stops at " + at + ".", 3f); break;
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

        /// <summary>A subtitle waiting its turn, and the voice that says it (id null: words only).</summary>
        private struct Spoken
        {
            public string Text, Id, Speaker;
            public VoiceKind Kind;
        }

        private readonly Queue<Spoken> _subtitles = new Queue<Spoken>();

        /// <summary>A spoken line or a sound as a subtitle, queued after the ones showing. lineId: its voice (data `id`), said
        /// by speaker (a person id: from their head; Telephone: down a line) when its turn comes.</summary>
        public void Say(string who, string text, string lineId = null, string speaker = null, VoiceKind kind = VoiceKind.InPerson)
        {
            if (string.IsNullOrEmpty(text)) return;
            _subtitles.Enqueue(new Spoken { Text = string.IsNullOrEmpty(who) ? text : who + ":  " + text, Id = lineId, Speaker = speaker, Kind = kind });
        }

        private void LateUpdate()
        {
            float now = Time.unscaledTime;
            if (_subtitles.Count == 0 || now < _toastUntil - 0.2f || now < _sayUntil - 0.2f) return;
            var l = _subtitles.Dequeue();
            Show(l.Text, l.Id, l.Speaker, l.Kind);
        }

        /// <summary>Say a line now, past the queue (a reply to the choice just made); its seconds of recording, or 0.</summary>
        private float SayNow(string who, string text, string lineId, string speaker, VoiceKind kind) =>
            Show(string.IsNullOrEmpty(who) ? text : who + ":  " + text, lineId, speaker, kind);

        /// <summary>The voice (if recorded) and the subtitle (unless Subtitles is off and the voice says it); returns the
        /// recording's seconds, 0 for words only.</summary>
        private float Show(string text, string lineId, string speaker, VoiceKind kind)
        {
            float said = Voice(lineId, speaker, kind);
            float seconds = said > 0f ? Mathf.Max(said + 0.3f, 2f) : Mathf.Clamp(text.Length * 0.06f, 2.2f, 5f);
            if (said <= 0f || VoiceSettings.Subtitles) Toast(text, seconds);
            _sayUntil = Time.unscaledTime + seconds;
            return said;
        }

        /// <summary>Play a line's recording from its speaker (their body's head; a stand-in's root), 0 when it has none.</summary>
        private float Voice(string lineId, string speaker, VoiceKind kind)
        {
            if (_voice == null || string.IsNullOrEmpty(lineId)) return 0f;
            var view = actors != null && kind == VoiceKind.InPerson ? actors.ViewOf(speaker) : null;
            Transform at = null;
            if (view == null && actors != null && kind == VoiceKind.InPerson && speaker != null) at = actors.BodyOf(speaker, out _);
            return _voice.Play(lineId, speaker ?? "", kind, view, at);
        }

        /// <summary>The person a line's `who` names ("Irene Vale" -> person.irene_vale), or null ("You", a sound).</summary>
        private static string PersonNamed(StoryMatch m, string who)
        {
            if (string.IsNullOrEmpty(who)) return null;
            foreach (var p in m.Scenario.Def.People) if (p.Name == who) return p.Id;
            return null;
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
