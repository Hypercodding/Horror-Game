using System;
using HollowLaws.Game.Player;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace HollowLaws.Game.Office
{
    /// <summary>
    /// "Leave the case?": what the back button does inside a Tomorrow's Files stage. The first press opens this card
    /// (solo, the stage pauses: time scale 0 and the audio held), a second press or KEEP PLAYING closes it, LEAVE THE CASE
    /// goes back to the office (solo: StorySession.Abandon, nothing new is saved; online: leaves the room first, the crew
    /// carries on). Its own overlay canvas above the HUD, built in code; registered with BackStack at priority 100, so a
    /// settings screen (200) or a stage card (150) closes before it opens. Presentation and navigation only.
    /// </summary>
    public sealed class LeaveCaseDialog : MonoBehaviour
    {
        private static readonly Color Paper = new Color(0.89f, 0.86f, 0.78f);
        private static readonly Color Ink = new Color(0.08f, 0.06f, 0.03f);

        private GameObject _shade;
        private Text _body;
        private Action _leave;
        private Func<bool> _back;
        private float _timeScaleBefore = 1f;
        private bool _paused;

        public bool IsOpen => _shade != null && _shade.activeSelf;
        /// <summary>Opened (true) or closed (false): a stage that keeps its own clock can hold it here.</summary>
        public event Action<bool> Shown;

        /// <summary>
        /// Build the card under <paramref name="parent"/> (the stage HUD's object, so it goes with the scene).
        /// <paramref name="leave"/> defaults to <see cref="LeaveToOffice"/>.
        /// </summary>
        public static LeaveCaseDialog Create(Transform parent, Font font, Action leave = null)
        {
            var go = new GameObject("LeaveCaseDialog", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 60;                                   // over the HUD and the stage's cards
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            if (FindAnyObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var d = go.AddComponent<LeaveCaseDialog>();
            d._leave = leave ?? LeaveToOffice;
            d.Build((RectTransform)go.transform, font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            return d;
        }

        /// <summary>The default LEAVE: online, out of the room first (the crew is told); then back to the office.</summary>
        public static void LeaveToOffice()
        {
            if (HollowLaws.Game.Online.NetService.InOnlineCase) HollowLaws.Game.Online.NetService.Instance.LeaveRoom();
            HollowLaws.Game.Story.StorySession.Abandon();
        }

        private static bool Online => HollowLaws.Game.Story.StorySession.Online || HollowLaws.Game.Online.NetService.InOnlineCase;

        private void Build(RectTransform root, Font font)
        {
            var rounded = HudSprites.RoundedRect(96, 28);
            var shade = Ui.Img("Shade", root, null, new Color(0, 0, 0, 0.72f), stretch: true);
            shade.GetComponent<Image>().raycastTarget = true;           // nothing behind it takes a tap while it shows
            _shade = shade.gameObject;
            var card = Ui.Img("Card", shade, rounded, new Color(0.07f, 0.08f, 0.09f, 0.97f), sliced: true);
            Ui.Anchor(card, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1000, 520));
            var bar = Ui.Img("Bar", card, null, WardenHud.Amber);
            bar.anchorMin = new Vector2(0, 1); bar.anchorMax = new Vector2(1, 1);
            bar.offsetMin = new Vector2(40, -6); bar.offsetMax = new Vector2(-40, -2);
            var title = Ui.Label("Title", card, font, UiText.LeaveTitle, 52, TextAnchor.UpperLeft, Paper);
            Ui.Anchor((RectTransform)title.transform, new Vector2(0, 1), new Vector2(500, -90), new Vector2(880, 70));
            _body = Ui.Label("Body", card, font, "", 32, TextAnchor.UpperLeft, new Color(1, 1, 1, 0.85f));
            Ui.Anchor((RectTransform)_body.transform, new Vector2(0, 1), new Vector2(500, -230), new Vector2(880, 160));
            _body.horizontalOverflow = HorizontalWrapMode.Wrap;
            _body.lineSpacing = 1.15f;
            Button(card, UiText.LeaveGo, false, new Vector2(-230, 90), Leave, font, rounded);
            Button(card, UiText.LeaveStay, true, new Vector2(230, 90), Close, font, rounded);
            _shade.SetActive(false);
        }

        private static void Button(RectTransform card, string text, bool primary, Vector2 pos, Action go, Font font, Sprite rounded)
        {
            var b = Ui.Img(text, card, rounded, primary ? WardenHud.Amber : new Color(1, 1, 1, 0.1f), sliced: true);
            Ui.Anchor(b, new Vector2(0.5f, 0f), pos, new Vector2(420, 100));
            var l = Ui.Label("Label", b, font, text, 34, TextAnchor.MiddleCenter, primary ? Ink : Paper);
            Ui.Stretch((RectTransform)l.transform);
            Ui.AddButton(b, go);
        }

        private void OnEnable()
        {
            if (_back == null) _back = OnBack;
            BackStack.Push(_back, 100);
        }

        private void OnDisable()
        {
            BackStack.Remove(_back);
            Resume();
        }

        private bool OnBack()
        {
            if (IsOpen) Close(); else Open();
            return true;
        }

        public void Open()
        {
            if (_shade == null || IsOpen) return;
            _body.text = Online ? UiText.LeaveBodyOnline : UiText.LeaveBodySolo;
            _shade.SetActive(true);
            if (!Online && !_paused)
            {
                // solo: the stage holds still behind the card (StoryStage steps on Time.deltaTime)
                _paused = true;
                _timeScaleBefore = Time.timeScale;
                Time.timeScale = 0f;
                AudioListener.pause = true;
            }
            Shown?.Invoke(true);
        }

        public void Close()
        {
            if (_shade == null || !IsOpen) return;
            _shade.SetActive(false);
            Resume();
            Shown?.Invoke(false);
        }

        private void Resume()
        {
            if (!_paused) return;
            _paused = false;
            Time.timeScale = _timeScaleBefore > 0f ? _timeScaleBefore : 1f;
            AudioListener.pause = false;
        }

        private void Leave()
        {
            Resume();                                                   // the office must not open frozen
            if (_shade != null) _shade.SetActive(false);
            BackStack.Remove(_back);
            _leave?.Invoke();
        }
    }
}
