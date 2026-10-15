using System;
using HollowLaws.Game.Player;
using HollowLaws.Net;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Office
{
    /// <summary>
    /// The WARDEN ROOM (owner, after the first online test: "users should be able to select a character and change their
    /// name"): the staff locker room next to the office, your Warden under the tube light on a turntable. Arrows or a flick
    /// change who goes in tonight (the tube stutters, a locker bangs), a drag turns them, a uniform tint, and the name your
    /// crew sees on the rota (validated as you type; the phone's keyboard). SAVE keeps it on this phone (PlayerProfile);
    /// going back keeps a valid change too. Built in code with the HUD's kit; presentation only.
    /// </summary>
    public sealed class WardenRoom : MonoBehaviour
    {
        private static readonly Color Paper = new Color(0.89f, 0.86f, 0.78f);
        private static readonly Color Ink = new Color(0.08f, 0.06f, 0.03f);
        private static readonly Color Faint = new Color(1f, 1f, 1f, 0.42f);
        private static readonly Color Warn = new Color(0.94f, 0.42f, 0.32f);

        private OfficeMenu _menu;
        private WardenStage _stage;
        private PlayerProfile _profile;
        private int _character, _tint;

        private Text _count, _title, _bio, _tintName, _nameError, _nameCount, _saveLabel, _status;
        private readonly Text[] _tabs = new Text[WardenLooks.Characters];
        private readonly RectTransform[] _tabLines = new RectTransform[WardenLooks.Characters];
        private readonly Image[] _swatchRings = new Image[WardenLooks.Tints];
        private readonly Image[] _swatchCloth = new Image[WardenLooks.Tints];
        private InputField _name;
        private RectTransform _save;
        private GameObject _saveRing;
        private CanvasGroup _info;
        private float _infoFade = 1f;

        /// <summary>The character on the turntable now (tests).</summary>
        public int Character => _character;
        public int Tint => _tint;
        /// <summary>The name as typed (tests).</summary>
        public string TypedName => _name != null ? _name.text : "";
        /// <summary>The message under the name box (tests).</summary>
        public string NameError => _nameError != null ? _nameError.text : "";
        public bool HasStage => _stage != null;

        public static WardenRoom Attach(OfficeMenu menu, RectTransform panel, WardenStage stage)
        {
            var w = panel.gameObject.AddComponent<WardenRoom>();
            w._menu = menu;
            w._stage = stage;
            w.Build(panel);
            return w;
        }

        // ---------------------------------------------------------------- opening and closing

        /// <summary>The screen opens: load the profile, put the Warden on the turntable.</summary>
        public void Open()
        {
            _profile = PlayerProfile.Load();
            _character = _profile.character;
            _tint = _profile.tint;
            _name.SetTextWithoutNotify(_profile.name);
            _status.text = "";
            if (_stage != null)
            {
                _stage.InUse = true;
                _stage.Show(_character, _tint);
                _stage.ResetSpin();
            }
            Refresh(false);
        }

        /// <summary>The screen closes (back): a valid change is kept, as the player would expect.</summary>
        public void Close()
        {
            if (Dirty && Valid) Save();
            if (_stage != null) { _stage.InUse = false; _stage.HideAll(); }
        }

        // ---------------------------------------------------------------- actions

        public void Next() => Select((_character + 1) % WardenLooks.Characters);
        public void Previous() => Select((_character + WardenLooks.Characters - 1) % WardenLooks.Characters);

        public void Select(int character)
        {
            character = WardenLooks.ClampCharacter(character);
            if (character == _character) return;
            _character = character;
            if (_stage != null)
            {
                _stage.Swap();
                _stage.Show(_character, _tint);
                _stage.ResetSpin();
            }
            _infoFade = 0f;                                   // the text fades in with the new Warden
            _status.text = "";
            Refresh(true);
        }

        public void SelectTint(int tint)
        {
            _tint = WardenLooks.ClampTint(tint);
            if (_stage != null) _stage.Show(_character, _tint);
            _status.text = "";
            Refresh(true);
        }

        /// <summary>Type a name (tests; the keyboard path goes through the field).</summary>
        public void TypeName(string name) => _name.text = name;

        public bool Valid => PlayerNames.Check(_name.text, out _) == NameProblem.None;
        public bool Dirty => _profile != null && (_character != _profile.character || _tint != _profile.tint || Clean() != _profile.name);

        private string Clean()
        {
            PlayerNames.Check(_name.text, out var clean);
            return clean;
        }

        public void Save()
        {
            if (!Valid) { Refresh(true); return; }
            _profile.name = Clean();
            _profile.character = _character;
            _profile.tint = _tint;
            _profile.Save();                                  // NetService hears of it (a lobby sees it at once)
            _name.SetTextWithoutNotify(_profile.name);
            _status.text = $"On the rota as {_profile.name.ToUpperInvariant()}.";
            HollowLaws.Game.Presentation.TeamIdentity.Invalidate();
            Refresh(false);
        }

        // ---------------------------------------------------------------- showing it

        private void Refresh(bool editing)
        {
            _count.text = $"{_character + 1:00}  /  {WardenLooks.Characters:00}";
            _title.text = WardenLooks.Titles[_character];
            _bio.text = WardenLooks.Bios[_character];
            _tintName.text = WardenLooks.TintNames[_tint];
            for (int i = 0; i < _tabs.Length; i++)
            {
                bool on = i == _character;
                _tabs[i].color = on ? Paper : Faint;
                _tabLines[i].gameObject.SetActive(on);
            }
            for (int i = 0; i < _swatchRings.Length; i++)
            {
                _swatchRings[i].enabled = i == _tint;
                _swatchCloth[i].color = Cloth(_character, i);
            }
            var problem = PlayerNames.Check(_name.text, out var clean);
            _nameError.text = problem == NameProblem.None ? "Your crew sees this on name tags and the radio." : PlayerNames.Explain(problem);
            _nameError.color = problem == NameProblem.None ? Faint : Warn;
            _nameCount.text = $"{Mathf.Min(clean.Length, 99)} / {PlayerNames.MaxLength}";
            bool dirty = Dirty;
            // saved: a quiet "on shift" plate; changed: the amber SAVE (dimmed while the name is not valid)
            _saveLabel.text = dirty ? "SAVE" : "ON SHIFT";
            _saveLabel.color = dirty ? Ink : WardenHud.Amber;
            _save.GetComponent<Image>().color = dirty ? WardenHud.Amber : new Color(0.03f, 0.035f, 0.04f, 0.85f);
            _saveRing.SetActive(!dirty);
            Enable(_save, dirty && problem == NameProblem.None);
            if (!dirty) _save.GetComponent<CanvasGroup>().alpha = 1f;
        }

        private void Update()
        {
            if (_infoFade < 1f)
            {
                _infoFade = Mathf.MoveTowards(_infoFade, 1f, Time.unscaledDeltaTime * 3.2f);
                _info.alpha = Mathf.SmoothStep(0.15f, 1f, _infoFade);
            }
        }

        private static void Enable(RectTransform button, bool on)
        {
            var b = button.GetComponent<Button>();
            if (b != null) b.interactable = on;
            if (!button.TryGetComponent<CanvasGroup>(out var g)) g = button.gameObject.AddComponent<CanvasGroup>();
            g.alpha = on ? 1f : 0.45f;
        }

        // ---------------------------------------------------------------- building

        private void Build(RectTransform panel)
        {
            var font = _menu.font;
            var bold = _menu.fontBold;
            var rounded = _menu.RoundedSprite;

            // a drag anywhere left of the panel turns the Warden; a flick changes who it is
            var drag = Ui.Img("TurnArea", panel, null, new Color(0, 0, 0, 0));
            drag.anchorMin = new Vector2(0f, 0.12f); drag.anchorMax = new Vector2(0.6f, 0.86f);
            drag.offsetMin = drag.offsetMax = Vector2.zero;
            drag.GetComponent<Image>().raycastTarget = true;
            var surface = drag.gameObject.AddComponent<DragSurface>();
            surface.Dragged = dx => { if (_stage != null) _stage.Spin(-dx * 0.35f); };
            surface.Flicked = dir => { if (dir < 0) Next(); else Previous(); };

            // shade: the room stays visible on the left, the text sits on darkness on the right and at the bottom
            var right = Ui.Img("ShadeRight", panel, HudSprites.Ramp(256, true, 1.4f), new Color(0.01f, 0.012f, 0.014f, 0.93f));
            right.anchorMin = new Vector2(0.42f, 0f); right.anchorMax = new Vector2(1f, 1f);
            right.offsetMin = right.offsetMax = Vector2.zero;
            var bottom = Ui.Img("ShadeBottom", panel, HudSprites.Ramp(128, false, 1.8f), new Color(0, 0, 0, 0.75f));
            bottom.anchorMin = new Vector2(0f, 0f); bottom.anchorMax = new Vector2(1f, 0.28f);
            bottom.offsetMin = bottom.offsetMax = Vector2.zero;
            var top = Ui.Img("ShadeTop", panel, HudSprites.Ramp(128, false, 1.8f), new Color(0, 0, 0, 0.6f));
            top.anchorMin = new Vector2(0f, 0.72f); top.anchorMax = new Vector2(1f, 1f);
            top.offsetMin = top.offsetMax = Vector2.zero;
            top.localScale = new Vector3(1f, -1f, 1f);
            foreach (var r in new[] { right, bottom, top }) r.SetAsFirstSibling();
            drag.SetAsFirstSibling();

            // the info column on the right
            var info = new GameObject("Info", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>();
            info.SetParent(panel, false);
            info.anchorMin = info.anchorMax = new Vector2(1f, 0.5f);
            info.pivot = new Vector2(1f, 0.5f);
            info.anchoredPosition = new Vector2(-110f, -10f);
            info.sizeDelta = new Vector2(760f, 900f);
            _info = info.GetComponent<CanvasGroup>();

            Text L(string name, Font f, string text, int size, Color c, float y, float h, TextAnchor a = TextAnchor.UpperLeft)
            {
                var t = Ui.Label(name, info, f, text, size, a, c);
                var rt = (RectTransform)t.transform;
                rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(0.5f, 1f);
                rt.anchoredPosition = new Vector2(0f, y);
                rt.sizeDelta = new Vector2(0f, h);
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                return t;
            }

            var kicker = L("Kicker", bold, "WHO GOES IN TONIGHT", 24, WardenHud.Amber, -40f, 34f);
            _count = L("Count", font, "", 24, Faint, -40f, 34f, TextAnchor.UpperRight);
            _title = L("Title", bold, "", 84, Paper, -82f, 100f);
            _title.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -3);
            _bio = L("Bio", font, "", 30, new Color(1f, 1f, 1f, 0.78f), -192f, 170f);
            _bio.lineSpacing = 1.12f;
            Rule(info, -382f);

            L("UniformLabel", bold, "UNIFORM", 24, WardenHud.Amber, -410f, 34f);
            _tintName = L("TintName", font, "", 24, Faint, -410f, 34f, TextAnchor.UpperRight);
            for (int i = 0; i < WardenLooks.Tints; i++)
            {
                int k = i;
                var ring = Ui.Img("Swatch" + i, info, _menu.DiscSprite, WardenHud.Amber);
                ring.anchorMin = ring.anchorMax = new Vector2(0f, 1f);
                ring.anchoredPosition = new Vector2(40f + i * 92f, -490f);
                ring.sizeDelta = new Vector2(72f, 72f);
                _swatchRings[i] = ring.GetComponent<Image>();
                var gap = Ui.Img("Gap", ring, _menu.DiscSprite, new Color(0.02f, 0.02f, 0.025f, 1f), inset: 0.07f);
                var chip = Ui.Img("Cloth", ring, _menu.DiscSprite, Cloth(0, i), inset: 0.14f);
                _swatchCloth[i] = chip.GetComponent<Image>();
                var hit = Ui.Img("Hit" + i, info, null, new Color(0, 0, 0, 0));
                hit.anchorMin = hit.anchorMax = new Vector2(0f, 1f);
                hit.anchoredPosition = ring.anchoredPosition;
                hit.sizeDelta = new Vector2(88f, 88f);
                Ui.AddButton(hit, () => SelectTint(k));
                _ = gap; _ = chip;
            }
            Rule(info, -560f);

            L("NameLabel", bold, "NAME ON THE ROTA", 24, WardenHud.Amber, -588f, 34f);
            _nameCount = L("NameCount", font, "", 24, Faint, -588f, 34f, TextAnchor.UpperRight);
            var box = Ui.Img("NameBox", info, rounded, new Color(0f, 0f, 0f, 0.62f), sliced: true);
            box.anchorMin = new Vector2(0f, 1f); box.anchorMax = new Vector2(1f, 1f);
            box.pivot = new Vector2(0.5f, 1f);
            box.anchoredPosition = new Vector2(0f, -630f);
            box.sizeDelta = new Vector2(0f, 104f);
            box.GetComponent<Image>().raycastTarget = true;
            var edge = Ui.Img("Edge", box, null, new Color(WardenHud.Amber.r, WardenHud.Amber.g, WardenHud.Amber.b, 0.85f));
            edge.anchorMin = new Vector2(0f, 0f); edge.anchorMax = new Vector2(1f, 0f);
            edge.offsetMin = new Vector2(18f, 0f); edge.offsetMax = new Vector2(-18f, 3f);
            var text = Ui.Label("Text", box, bold, "", 50, TextAnchor.MiddleLeft, Paper);
            var trt = (RectTransform)text.transform;
            Ui.Stretch(trt);
            trt.offsetMin = new Vector2(30f, 0f); trt.offsetMax = new Vector2(-30f, 0f);
            text.supportRichText = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            var hint = Ui.Label("Placeholder", box, font, "Your name", 50, TextAnchor.MiddleLeft, new Color(1f, 1f, 1f, 0.22f));
            var hrt = (RectTransform)hint.transform;
            Ui.Stretch(hrt);
            hrt.offsetMin = new Vector2(30f, 0f);
            _name = box.gameObject.AddComponent<InputField>();
            _name.textComponent = text;
            _name.placeholder = hint;
            _name.characterLimit = PlayerNames.MaxLength + 4;            // a little slack so a pasted space can be trimmed
            _name.lineType = InputField.LineType.SingleLine;
            _name.keyboardType = TouchScreenKeyboardType.Default;
            _name.caretColor = WardenHud.Amber;
            _name.selectionColor = new Color(WardenHud.Amber.r, WardenHud.Amber.g, WardenHud.Amber.b, 0.35f);
            _name.onValidateInput += (s, i, c) => PlayerNames.Allowed(c) ? c : '\0';
            _name.onValueChanged.AddListener(_ => { _status.text = ""; Refresh(true); });
            _nameError = L("NameError", font, "", 24, Faint, -744f, 34f);

            var save = Ui.Img("Save", info, rounded, WardenHud.Amber, sliced: true);
            save.anchorMin = save.anchorMax = new Vector2(0f, 1f);
            save.pivot = new Vector2(0f, 1f);
            save.anchoredPosition = new Vector2(0f, -800f);
            save.sizeDelta = new Vector2(380f, 100f);
            _saveLabel = Ui.Label("Label", save, bold, "SAVE", 40, TextAnchor.MiddleCenter, Ink);
            Ui.Stretch((RectTransform)_saveLabel.transform);
            Ui.AddButton(save, Save);
            _save = save;
            var plate = Ui.Img("Ring", save, HudSprites.RoundedOutline(96, 28, 3f), new Color(WardenHud.Amber.r, WardenHud.Amber.g, WardenHud.Amber.b, 0.5f), sliced: true);
            Ui.Stretch(plate);
            _saveRing = plate.gameObject;
            _status = Ui.Label("Status", info, font, "", 26, TextAnchor.MiddleLeft, WardenHud.Amber);
            var srt = (RectTransform)_status.transform;
            srt.anchorMin = srt.anchorMax = new Vector2(0f, 1f);
            srt.pivot = new Vector2(0f, 1f);
            srt.anchoredPosition = new Vector2(410f, -800f);
            srt.sizeDelta = new Vector2(360f, 100f);
            _status.horizontalOverflow = HorizontalWrapMode.Wrap;
            _ = kicker;

            // under the Warden: who is who, and the arrows either side
            var tabs = new GameObject("Tabs", typeof(RectTransform)).GetComponent<RectTransform>();
            tabs.SetParent(panel, false);
            tabs.anchorMin = tabs.anchorMax = new Vector2(0.34f, 0f);
            tabs.anchoredPosition = new Vector2(0f, 96f);
            tabs.sizeDelta = new Vector2(780f, 70f);
            for (int i = 0; i < WardenLooks.Characters; i++)
            {
                int k = i;
                var t = Ui.Label("Tab" + i, tabs, bold, ShortTitle(i), 28, TextAnchor.MiddleCenter, Faint);
                var rt = (RectTransform)t.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2((i - 1) * 250f, 6f);
                rt.sizeDelta = new Vector2(240f, 60f);
                t.raycastTarget = true;
                var b = t.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => Select(k));
                _tabs[i] = t;
                var line = Ui.Img("Line", rt, null, WardenHud.Amber);
                line.anchorMin = new Vector2(0.28f, 0f); line.anchorMax = new Vector2(0.72f, 0f);
                line.offsetMin = new Vector2(0f, -4f); line.offsetMax = new Vector2(0f, -1f);
                _tabLines[i] = line;
            }
            Arrow(panel, -1, new Vector2(-330f, 40f), Previous);
            Arrow(panel, 1, new Vector2(330f, 40f), Next);
            var turn = Ui.Label("TurnHint", tabs, font, "DRAG TO TURN", 20, TextAnchor.MiddleCenter, new Color(1f, 1f, 1f, 0.3f));
            var turnRt = (RectTransform)turn.transform;
            turnRt.anchorMin = turnRt.anchorMax = new Vector2(0.5f, 0.5f);
            turnRt.anchoredPosition = new Vector2(0f, -40f);
            turnRt.sizeDelta = new Vector2(400f, 30f);

            if (_stage == null)
            {
                var none = Ui.Label("NoStage", panel, font, "The locker room is not in this scene.", 28, TextAnchor.MiddleCenter, Faint);
                Ui.Anchor((RectTransform)none.transform, new Vector2(0.34f, 0.5f), Vector2.zero, new Vector2(700f, 60f));
            }
        }

        private void Arrow(RectTransform panel, int dir, Vector2 pos, Action go)
        {
            var disc = Ui.Img(dir < 0 ? "Previous" : "Next", panel, _menu.DiscSprite, new Color(0.03f, 0.035f, 0.04f, 0.6f));
            disc.anchorMin = disc.anchorMax = new Vector2(0.34f, 0.5f);
            disc.anchoredPosition = pos;
            disc.sizeDelta = new Vector2(104f, 104f);
            var ring = Ui.Img("Ring", disc, HudSprites.Disc(128, 0.04f), new Color(1f, 1f, 1f, 0.35f), inset: 0f);
            var icon = Ui.Img("Icon", disc, _menu.icBack, WardenHud.Line, inset: 0.3f);
            if (dir > 0) icon.localScale = new Vector3(-1f, 1f, 1f);
            Ui.AddButton(disc, go);
            _ = ring;
        }

        private static void Rule(RectTransform parent, float y)
        {
            var r = Ui.Img("Rule", parent, null, new Color(1f, 1f, 1f, 0.12f));
            r.anchorMin = new Vector2(0f, 1f); r.anchorMax = new Vector2(1f, 1f);
            r.pivot = new Vector2(0.5f, 1f);
            r.anchoredPosition = new Vector2(0f, y);
            r.sizeDelta = new Vector2(0f, 2f);
        }

        private static string ShortTitle(int i) => i == 0 ? "PORTER" : i == 1 ? "SISTER" : "SENIOR";

        /// <summary>The swatch colour: this Warden's worn uniform cloth (green, navy, brown) in that tint.</summary>
        private static Color Cloth(int character, int tint)
        {
            var c = PlayerProfile.TintColor(tint);
            var baseCloth = character == 1 ? new Color(0.22f, 0.27f, 0.36f) : character == 2 ? new Color(0.31f, 0.29f, 0.26f) : new Color(0.27f, 0.33f, 0.27f);
            return new Color(Mathf.Clamp01(baseCloth.r * c.r), Mathf.Clamp01(baseCloth.g * c.g), Mathf.Clamp01(baseCloth.b * c.b), 1f);
        }
    }
}
