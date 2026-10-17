using UnityEngine;

namespace HollowLaws.Game.Player
{
    /// <summary>
    /// Where every HUD part may sit, in canvas units (the canvas is always 1080 tall: CanvasScaler matches height, so a
    /// 16:9 phone is 1920 wide and a 21:9 one 2520), origin bottom-left. One place for the geometry so nothing lands on a
    /// thumb control on any aspect ratio or behind a camera cutout (owner QA 2026-10-16: "How to play" sat on the sprint
    /// chevron, the tutorial card hid the task counts). Pure maths over plain numbers: the EditMode test sweeps aspects,
    /// cutouts and joystick settings through the same functions the HUD uses.
    /// </summary>
    public static class HudLayout
    {
        public const float H = 1080f;
        public const float Gap = 16f;

        /// <summary>What the layout depends on: canvas width, the cutout insets left/right (canvas units), the stick settings.</summary>
        public struct Frame
        {
            public float W, SafeLeft, SafeRight, StickSize, SprintPull;
            public Frame(float w, float safeLeft, float safeRight, float stickSize, float sprintPull)
            { W = w; SafeLeft = safeLeft; SafeRight = safeRight; StickSize = stickSize; SprintPull = sprintPull; }
            public static Frame Default(float w) => new Frame(w, 0f, 0f, 0.13f, 1.65f);
        }

        /// <summary>The live frame (WardenHud refreshes it every frame) and the case panel's rect while it shows (else empty).</summary>
        public static Frame Current = Frame.Default(1920f);
        /// <summary>Captures and tests only: pretend the screen has a cutout of (left, right) canvas units.</summary>
        public static Vector2? CutoutOverride;
        public static Rect PanelShown;

        public static Rect Centred(float cx, float cy, float w, float h) => new Rect(cx - w * 0.5f, cy - h * 0.5f, w, h);

        // ------------------------------------------------------------ the fixed controls

        /// <summary>Round buttons at the top corners sit 80 from the (safe) edge; this is how far the safe edge moves them.</summary>
        public static float EdgeShift(Frame f, float anchorX) => anchorX <= 0.01f ? f.SafeLeft : anchorX >= 0.99f ? -f.SafeRight : 0f;

        public static Rect TasksButton(Frame f) => Centred(80f + f.SafeLeft, H - 80f, 96f, 96f);
        /// <summary>Case board, map and settings (top right).</summary>
        public static Rect TopRightButtons(Frame f) => Rect.MinMaxRect(f.W - f.SafeRight - 360f, H - 128f, f.W - f.SafeRight - 32f, H - 32f);
        public static Rect Crouch(Frame f) => Centred(f.W - f.SafeRight - 170f, 170f, 150f, 150f);
        /// <summary>LEAVE (right, low): the one world action with a fixed place (you are inside the wardrobe).</summary>
        public static Rect HideButton(Frame f) => Centred(f.W - f.SafeRight - 330f, H * 0.5f - 170f, 150f, 150f);
        /// <summary>The torch switch over crouch (WardenHud: anchor bottom right, (-170, 360), 120 across) on maps with a torch.</summary>
        public static Rect TorchButton(Frame f) => Centred(f.W - f.SafeRight - 170f, 360f, 120f, 120f);

        /// <summary>The bottom of the lowest card hanging from the top that a world prompt must stay under (the tutorial
        /// card while it shows), else the top edge. Set by the card's owner.</summary>
        public static float TopCardBottom = H;

        /// <summary>The middle band (canvas units) that world prompts (OPEN, READ, HIDE, POUR SALT...) are kept in, by their
        /// centre: right of the stick and its sprint chevron, left of LEAVE and crouch, under the top buttons and any top
        /// card, above the radio line.</summary>
        public const float PromptHalf = 75f;
        public static Rect PromptBand(Frame f, float topCardBottom)
        {
            float xMin = StickColumn(f).xMax + Gap + PromptHalf;
            float xMax = HideButton(f).xMin - Gap - PromptHalf;
            if (xMax < xMin) xMin = xMax = (xMin + xMax) * 0.5f;
            float yMin = H * 0.28f;
            float yMax = Mathf.Max(yMin, Mathf.Min(H * 0.8f, topCardBottom - Gap - PromptHalf));
            return Rect.MinMaxRect(xMin, yMin, xMax, yMax);
        }

        /// <summary>The joystick at rest (StickMath.Home, in canvas units, moved off a left cutout).</summary>
        public static Vector2 StickHome(Frame f) => new Vector2(f.SafeLeft + H * (f.StickSize + 0.11f), H * (f.StickSize + 0.10f));
        public static Rect Stick(Frame f) { float r = f.StickSize * H; var c = StickHome(f); return Centred(c.x, c.y, 2f * r, 2f * r); }
        /// <summary>The SPRINT chevron above the stick (drag into it to sprint).</summary>
        public static Rect SprintMarker(Frame f)
        {
            float r = f.StickSize * H; var c = StickHome(f);
            float s = 2f * r * 0.42f;
            return Centred(c.x, c.y + r * f.SprintPull, s, s);
        }
        /// <summary>The stick and its sprint marker together.</summary>
        public static Rect StickColumn(Frame f)
        {
            var a = Stick(f); var b = SprintMarker(f);
            return Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
        }

        // ------------------------------------------------------------ the case panel

        public const float PanelW = 520f, PanelTop = 30f;

        /// <summary>The case panel of a given height: under the checklist button's row, right of it; dropped clear of the
        /// stick column (if it would reach down to the sprint marker it moves right of the stick instead).</summary>
        public static Rect Panel(Frame f, float height)
        {
            float x = 146f + f.SafeLeft;
            float top = H - PanelTop;
            var col = StickColumn(f);
            if (top - height < col.yMax + Gap && x < col.xMax + Gap) x = col.xMax + Gap;
            return new Rect(x, top - height, PanelW, height);
        }

        /// <summary>Clamps the x (canvas units) of an edge arrow with a label halfW wide (downed teammate off screen) so the
        /// label stays off the stick, the corner buttons, crouch and LEAVE, and the case panel when it shows.</summary>
        public static float ClampArrowX(Frame f, Rect panel, float x, float halfW)
        {
            float xMin = Mathf.Max(StickColumn(f).xMax, TasksButton(f).xMax);
            if (panel.width > 0f) xMin = Mathf.Max(xMin, panel.xMax);
            float xMax = Mathf.Min(Mathf.Min(HideButton(f).xMin, Crouch(f).xMin), Mathf.Min(TorchButton(f).xMin, TopRightButtons(f).xMin));
            xMin += Gap + halfW; xMax -= Gap + halfW;
            return xMax < xMin ? (xMin + xMax) * 0.5f : Mathf.Clamp(x, xMin, xMax);
        }

        // ------------------------------------------------------------ cards and lines in the free middle

        private static readonly Rect[] Obstacles = new Rect[9];

        /// <summary>
        /// A centred card (the NEXT ribbon, the tutorial card, toasts, the radio line, banners) between yMin and yMax: as
        /// wide as it wants up to the free span left by every control (and the case panel, if <paramref name="panel"/> is
        /// not empty) at that height, centred on the screen when it fits. Returns the rect; width 0 means no room.
        /// </summary>
        public static Rect FitCentre(Frame f, float yMin, float yMax, float wantW, Rect panel)
        {
            int n = 0;
            Obstacles[n++] = TasksButton(f);
            Obstacles[n++] = TopRightButtons(f);
            Obstacles[n++] = StickColumn(f);
            Obstacles[n++] = Crouch(f);
            Obstacles[n++] = HideButton(f);
            Obstacles[n++] = TorchButton(f);
            Obstacles[n++] = panel;
            float left = f.SafeLeft, right = f.W - f.SafeRight, mid = f.W * 0.5f;
            for (int i = 0; i < n; i++)
            {
                var o = Obstacles[i];
                if (o.width <= 0f || o.yMax <= yMin || o.yMin >= yMax) continue;
                if (o.center.x < mid) left = Mathf.Max(left, o.xMax + Gap);
                else right = Mathf.Min(right, o.xMin - Gap);
            }
            float w = Mathf.Max(0f, Mathf.Min(wantW, right - left));
            float cx = Mathf.Clamp(mid, left + w * 0.5f, right - w * 0.5f);
            return new Rect(cx - w * 0.5f, yMin, w, yMax - yMin);
        }

        /// <summary>A card hanging from the top (y measured down from the top edge, centre), placed in the free span.</summary>
        public static Rect FitTop(Frame f, float centreFromTop, float h, float wantW, Rect panel) =>
            FitCentre(f, H - centreFromTop - h * 0.5f, H - centreFromTop + h * 0.5f, wantW, panel);

        /// <summary>A card standing on the bottom (centre y from the bottom edge).</summary>
        public static Rect FitBottom(Frame f, float centreFromBottom, float h, float wantW) =>
            FitCentre(f, centreFromBottom - h * 0.5f, centreFromBottom + h * 0.5f, wantW, Rect.zero);

        /// <summary>Puts a card anchored top-centre (or bottom-centre) where <see cref="FitTop"/>/<see cref="FitBottom"/> say.
        /// Only writes when it moved (no layout rebuild every frame).</summary>
        public static void Apply(RectTransform r, Rect at, Frame f)
        {
            var pos = new Vector2(at.center.x - f.W * 0.5f, r.anchorMin.y > 0.5f ? at.center.y - H : at.center.y);
            if ((r.anchoredPosition - pos).sqrMagnitude > 0.25f) r.anchoredPosition = pos;
            if (Mathf.Abs(r.sizeDelta.x - at.width) > 0.5f) r.sizeDelta = new Vector2(at.width, r.sizeDelta.y);
        }

        // ------------------------------------------------------------ the fixed vertical slots (canvas units)

        /// <summary>Top centre, measured from the top edge (centre of each card).</summary>
        public const float RibbonY = 100f, RibbonH = 64f;
        public const float TutorialY = 150f, TutorialH = 132f;
        public static float ToastY(bool tutorial) => tutorial ? 262f : 190f;
        public const float ToastH = 70f;
        public static float NoticeY(bool tutorial) => tutorial ? 340f : 276f;
        public const float NoticeH = 66f;

        /// <summary>Bottom centre, measured from the bottom edge (centre).</summary>
        public const float StaminaY = 70f;
        public const float RadioY = 150f, RadioH = 64f;
        public const float ReviveY = 250f, ReviveH = 86f;
        public const float BindingY = 318f;           // the bar; its label sits 26 above it (to ~370)
    }
}
