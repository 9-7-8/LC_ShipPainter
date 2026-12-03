using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShipPainter
{
    /// <summary>Saturation/brightness square, hue bar and a hex box.</summary>
    internal class ColorPicker
    {
        public event Action<Color32> Changed;
        float h, s, v;
        readonly RawImage square;
        readonly Texture2D squareTex, hueTex;
        readonly RectTransform squareCursor, hueCursor;
        readonly TMP_InputField hex;
        readonly Image swatch;
        bool quiet;
        readonly System.Collections.Generic.List<GameObject> parts = new System.Collections.Generic.List<GameObject>();

        const int Tex = 64;

        public ColorPicker(Transform parent, float left, float top, float size)
        {
            // the square
            var sq = Ui.TL("SV", parent, left, top, size, size);
            square = sq.gameObject.AddComponent<RawImage>();
            squareTex = new Texture2D(Tex, Tex, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            square.texture = squareTex;
            sq.gameObject.AddComponent<Drag>().OnDrag = p => { s = Mathf.Clamp01(p.x); v = Mathf.Clamp01(p.y); Moved(); };
            squareCursor = Ui.Rect("Cursor", sq, 0, 0, 12, 12);
            squareCursor.anchorMin = squareCursor.anchorMax = Vector2.zero;
            Ui.Box(squareCursor, Color.white).raycastTarget = false;
            var inner = Ui.Rect("In", squareCursor, 0, 0, 8, 8); Ui.Box(inner, Color.black).raycastTarget = false;

            // the hue bar
            var hb = Ui.TL("Hue", parent, left + size + 10, top, 26, size);
            var hueImg = hb.gameObject.AddComponent<RawImage>();
            hueTex = new Texture2D(1, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 128; y++) hueTex.SetPixel(0, y, Color.HSVToRGB(y / 127f, 1, 1));
            hueTex.Apply();
            hueImg.texture = hueTex;
            hb.gameObject.AddComponent<Drag>().OnDrag = p => { h = Mathf.Clamp01(p.y) * 0.9999f; Paint(); Moved(); };
            hueCursor = Ui.Rect("Cursor", hb, 0, 0, 32, 5);
            hueCursor.anchorMin = hueCursor.anchorMax = new Vector2(0.5f, 0);
            Ui.Box(hueCursor, Color.white).raycastTarget = false;

            // swatch and hex box
            var sw = Ui.TL("Swatch", parent, left + size + 46, top, 110, 50);
            swatch = Ui.Box(sw, Color.white);
            var lbl = Ui.TL("HexLabel", parent, left + size + 46, top + 60, 110, 20);
            Ui.Text(lbl, "Hex", 13, TextAlignmentOptions.Left, Ui.TextCol);
            hex = Ui.Input(Ui.TL("Hex", parent, left + size + 46, top + 82, 110, 30), "#RRGGBB", 7, t =>
            {
                if (quiet) return;
                if (t.Length >= 6 && ColorUtility.TryParseHtmlString(t.StartsWith("#") ? t : "#" + t, out var c))
                {
                    Color.RGBToHSV(c, out h, out s, out v);
                    Paint(); Cursors(); swatch.color = c;
                    Changed?.Invoke(c);
                }
            });
            // a random colour: any hue, fairly strong and not too dark
            var rnd = Ui.Button(Ui.TL("Random", parent, left + size + 46, top + 120, 110, 30), "Random", () =>
            {
                var c = (Color32)Color.HSVToRGB(UnityEngine.Random.value, UnityEngine.Random.Range(0.45f, 1f), UnityEngine.Random.Range(0.35f, 1f));
                Set(c);
                Changed?.Invoke(c);
            }, 14);
            parts.Add(sq.gameObject); parts.Add(hb.gameObject); parts.Add(sw.gameObject); parts.Add(lbl.gameObject); parts.Add(hex.gameObject);
            parts.Add(rnd.Button.gameObject);
            Paint();
        }

        public void SetVisible(bool on) { foreach (var p in parts) p.SetActive(on); }

        public void Set(Color32 c)
        {
            Color.RGBToHSV(c, out var nh, out s, out v);
            if (s > 0.001f && v > 0.001f) h = nh;   // keep the hue when picking grey or black
            Paint(); Cursors(); ShowHex(c);
        }

        void Moved()
        {
            var c = (Color32)Color.HSVToRGB(h, s, v);
            Cursors(); ShowHex(c);
            Changed?.Invoke(c);
        }

        void ShowHex(Color32 c)
        {
            swatch.color = c;
            quiet = true; hex.text = "#" + ColorUtility.ToHtmlStringRGB((Color)c); quiet = false;
        }

        void Cursors()
        {
            var size = ((RectTransform)square.transform).rect.size;
            squareCursor.anchoredPosition = new Vector2(s * size.x, v * size.y);
            var hs = ((RectTransform)hueCursor.parent).rect.size;
            hueCursor.anchoredPosition = new Vector2(0, h * hs.y);
        }

        void Paint()
        {
            var px = new Color32[Tex * Tex];
            for (int y = 0; y < Tex; y++)
                for (int x = 0; x < Tex; x++)
                    px[y * Tex + x] = Color.HSVToRGB(h, x / (Tex - 1f), y / (Tex - 1f));
            squareTex.SetPixels32(px);
            squareTex.Apply();
        }

        /// <summary>Reports where in its rectangle the pointer is (0..1), on press and while dragging.</summary>
        class Drag : MonoBehaviour, IPointerDownHandler, IDragHandler
        {
            public Action<Vector2> OnDrag;
            public void OnPointerDown(PointerEventData e) => Report(e);
            void IDragHandler.OnDrag(PointerEventData e) => Report(e);
            void Report(PointerEventData e)
            {
                var rt = (RectTransform)transform;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, e.position, e.pressEventCamera, out var lp)) return;
                var r = rt.rect;
                OnDrag?.Invoke(new Vector2((lp.x - r.xMin) / r.width, (lp.y - r.yMin) / r.height));
            }
        }
    }
}
