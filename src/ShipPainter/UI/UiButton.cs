using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShipPainter
{
    /// <summary>A button made by <see cref="Ui.Button"/>: the button, its background, its label and its frame.</summary>
    internal class UiButton
    {
        public Button Button; public Image Image; public TextMeshProUGUI Label; public Image[] Frame;
        /// <summary>Selected (the chosen row or tab).</summary>
        public bool On;
        internal bool Hover;

        /// <summary>The style book: selected or hovered = orange fill and black text; can't be used = 40% orange.</summary>
        public void Paint()
        {
            if (Button == null) return;
            bool live = Button.interactable;
            bool fill = live && (On || Hover);
            Image.color = fill ? Ui.Orange : Ui.Clear;
            Label.color = fill ? Color.black : live ? Ui.Orange : Ui.Disabled;
            if (Frame != null) foreach (var f in Frame) f.color = live ? Ui.Orange : Ui.Disabled;
        }
    }

    /// <summary>Hovering a button shows it as selected (the style book's "hovering selects"); it also repaints when the
    /// button is switched on or off for use.</summary>
    internal class UiHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        public UiButton B;
        bool live = true;
        public void OnPointerEnter(PointerEventData e) { B.Hover = true; B.Paint(); }
        public void OnPointerExit(PointerEventData e) { B.Hover = false; B.Paint(); }
        void OnDisable() { if (B != null && B.Hover) { B.Hover = false; B.Paint(); } }
        void LateUpdate()
        {
            if (B?.Button == null || B.Button.interactable == live) return;
            live = B.Button.interactable;
            B.Paint();
        }
    }
}
