using System;
using UnityEngine;
using UnityEngine.UI;

namespace HollowLaws.Game.Player
{
    /// <summary>Tiny code-built UI kit shared by the HUD parts (no prefabs; CLAUDE.md rule 1).</summary>
    public static class Ui
    {
        public static RectTransform Img(string name, Transform parent, Sprite sprite, Color color, bool stretch = false, float inset = -1f, bool sliced = false)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sliced) img.type = Image.Type.Sliced;
            img.preserveAspect = sprite != null && inset >= 0f;
            var r = (RectTransform)go.transform;
            if (stretch) Stretch(r);
            if (inset >= 0f)
            {
                r.anchorMin = new Vector2(inset, inset);
                r.anchorMax = new Vector2(1 - inset, 1 - inset);
                r.offsetMin = r.offsetMax = Vector2.zero;
            }
            return r;
        }

        public static Text Label(string name, Transform parent, Font font, string text, int size, TextAnchor align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<Text>();
            t.font = font; t.text = text; t.fontSize = size; t.alignment = align; t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        public static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        public static void Anchor(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = anchor;
            r.anchoredPosition = pos;
            r.sizeDelta = size;
        }

        public static void AddButton(RectTransform r, Action onClick)
        {
            r.GetComponent<Image>().raycastTarget = true;
            var b = r.gameObject.AddComponent<Button>();
            var colors = b.colors;
            colors.pressedColor = WardenHud.Amber;
            colors.highlightedColor = Color.white;
            b.colors = colors;
            b.onClick.AddListener(() => onClick());
        }
    }
}
