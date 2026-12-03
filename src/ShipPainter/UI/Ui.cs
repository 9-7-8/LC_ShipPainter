using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ShipPainter
{
    /// <summary>Small helpers for building uGUI from code, taken from Suit Tailor
    /// (dark panels, orange-red terminal accents, like the game's own menus).</summary>
    internal static class Ui
    {
        public static TMP_FontAsset Font;
        public static readonly Color Panel = new Color(0.05f, 0.05f, 0.06f, 0.92f);
        public static readonly Color Field = new Color(0.12f, 0.12f, 0.13f, 1f);
        public static readonly Color Btn = new Color(0.22f, 0.10f, 0.08f, 1f);
        public static readonly Color BtnOn = new Color(0.85f, 0.32f, 0.12f, 1f);
        public static readonly Color TextCol = new Color(1f, 0.55f, 0.35f, 1f);
        public static readonly Color TextBright = new Color(1f, 0.85f, 0.75f, 1f);

        public static RectTransform Rect(string name, Transform parent, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        /// <summary>A rectangle placed by its top-left corner, which is easier for laying out rows.</summary>
        public static RectTransform TL(string name, Transform parent, float left, float top, float w, float h)
        {
            var rt = Rect(name, parent, 0, 0, w, h);
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = new Vector2(left, -top);
            return rt;
        }

        public static Image Box(RectTransform rt, Color c)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = c;
            return img;
        }

        public static TextMeshProUGUI Text(Transform parent, string text, float size, TextAlignmentOptions align = TextAlignmentOptions.Center, Color? col = null)
        {
            var rt = Rect("Text", parent, 0, 0, 0, 0);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.sizeDelta = Vector2.zero;
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            if (Font != null) t.font = Font;
            t.text = text; t.fontSize = size; t.alignment = align; t.color = col ?? TextBright;
            t.enableWordWrapping = false; t.overflowMode = TextOverflowModes.Ellipsis;
            t.raycastTarget = false;
            t.margin = new Vector4(6, 0, 6, 0);
            return t;
        }

        public static UiButton Button(RectTransform rt, string label, UnityAction onClick, float size = 15)
        {
            var img = Box(rt, Btn);
            var b = rt.gameObject.AddComponent<Button>();
            var cb = b.colors;
            cb.normalColor = Color.white; cb.highlightedColor = new Color(1.35f, 1.35f, 1.35f); cb.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            cb.colorMultiplier = 1.4f;
            b.colors = cb;
            b.targetGraphic = img;
            b.onClick.AddListener(onClick);
            var t = Text(rt, label, size);
            return new UiButton { Button = b, Image = img, Label = t };
        }

        public static TMP_InputField Input(RectTransform rt, string placeholder, int limit, Action<string> onChange)
        {
            Box(rt, Field);
            var area = Rect("Text Area", rt, 0, 0, 0, 0);
            area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one; area.sizeDelta = new Vector2(-12, -4);
            area.gameObject.AddComponent<RectMask2D>();
            var ph = Text(area, placeholder, 15, TextAlignmentOptions.Left, new Color(1, 1, 1, 0.3f));
            ph.margin = Vector4.zero;
            var tx = Text(area, "", 15, TextAlignmentOptions.Left);
            tx.margin = Vector4.zero;
            tx.raycastTarget = true;
            var f = rt.gameObject.AddComponent<TMP_InputField>();
            f.textViewport = area; f.textComponent = tx; f.placeholder = ph;
            f.fontAsset = Font; f.pointSize = 15;
            f.characterLimit = limit;
            f.lineType = TMP_InputField.LineType.SingleLine;
            f.caretColor = TextBright; f.selectionColor = new Color(0.85f, 0.32f, 0.12f, 0.5f);
            f.onValueChanged.AddListener(s => onChange?.Invoke(s));
            return f;
        }

        public static Slider Slider(RectTransform rt, float min, float max, bool whole, Action<float> onChange)
        {
            var bg = Rect("Background", rt, 0, 0, 0, 8);
            bg.anchorMin = new Vector2(0, 0.5f); bg.anchorMax = new Vector2(1, 0.5f); bg.sizeDelta = new Vector2(0, 8);
            Box(bg, Field);
            var fillArea = Rect("Fill Area", rt, 0, 0, 0, 8);
            fillArea.anchorMin = new Vector2(0, 0.5f); fillArea.anchorMax = new Vector2(1, 0.5f); fillArea.sizeDelta = new Vector2(-16, 8);
            var fill = Rect("Fill", fillArea, 0, 0, 0, 0);
            fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0, 1); fill.sizeDelta = Vector2.zero;
            Box(fill, Btn);
            var handleArea = Rect("Handle Slide Area", rt, 0, 0, 0, 0);
            handleArea.anchorMin = Vector2.zero; handleArea.anchorMax = Vector2.one; handleArea.sizeDelta = new Vector2(-16, 0);
            var handle = Rect("Handle", handleArea, 0, 0, 16, 0);
            handle.anchorMin = new Vector2(0, 0); handle.anchorMax = new Vector2(0, 1); handle.sizeDelta = new Vector2(16, 0);
            var hImg = Box(handle, BtnOn);
            var s = rt.gameObject.AddComponent<Slider>();
            s.fillRect = fill; s.handleRect = handle; s.targetGraphic = hImg;
            s.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            s.minValue = min; s.maxValue = max; s.wholeNumbers = whole;
            s.onValueChanged.AddListener(v => onChange?.Invoke(v));
            return s;
        }

        public static void SetOn(UiButton b, bool on)
        {
            b.Image.color = on ? BtnOn : Btn;
            b.Label.color = on ? Color.white : TextBright;
        }
    }
}
