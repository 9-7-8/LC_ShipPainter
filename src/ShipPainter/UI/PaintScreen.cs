using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ShipPainter
{
    /// <summary>The in-game painter: a "> Paint ship" button in the pause menu (put just above Quit, the way LethalConfig adds
    /// its own, so both fit), which opens a panel on the left. The menu's dark background is taken away while it's open, so the
    /// ship itself is the preview: every change shows on it straight away. Choices are saved to the settings file when the panel
    /// closes (not on every drag, which would write the file many times a second).</summary>
    internal static class PaintScreen
    {
        const float W = 440, H = 640;
        static readonly string[] RowLabels = { "Inside walls", "Floor", "Ceiling", "Outside", "Lights" };
        const int LightsRow = 4;

        static QuickMenuManager menu;
        static RectTransform root, panel;
        static readonly UiButton[] rows = new UiButton[RowLabels.Length];
        static readonly Image[] swatches = new Image[RowLabels.Length];
        static readonly TextMeshProUGUI[] swatchText = new TextMeshProUGUI[RowLabels.Length];
        static readonly UiButton[] lightTabs = new UiButton[7];   // 0 = all, 1..6
        static GameObject lightRow;
        static ColorPicker picker;
        static int row, light;    // light: 0 = all six, 1..6 = one
        static float bgAlpha = -1;
        static bool saveWas;
        static bool quiet;
        static TextMeshProUGUI hint, status;

        internal static bool IsOpen => root != null && root.gameObject.activeSelf;
        internal static GameObject Button { get; private set; }

        internal static void Build(QuickMenuManager qm)
        {
            menu = qm;
            var buttons = qm.mainButtonsPanel != null ? qm.mainButtonsPanel.transform : null;
            var quit = buttons != null ? buttons.Find("Quit") : null;
            if (quit == null) { Plugin.Log.LogWarning("The pause menu's Quit button wasn't found, so there's no Paint ship button (the settings still work)"); return; }
            Ui.Font = quit.GetComponentInChildren<TextMeshProUGUI>(true)?.font ?? Ui.Font;
            AddMenuButton(buttons, quit.gameObject);

            root = Ui.Rect("ShipPainterScreen", qm.menuContainer.transform, 0, 0, 0, 0);
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.sizeDelta = Vector2.zero;
            panel = Ui.Rect("Panel", root, 0, 0, W, H);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0, 0.5f);
            panel.anchoredPosition = new Vector2(30, 0);
            Ui.Box(panel, Ui.Panel);

            Ui.Text(Ui.TL("Title", panel, 14, 10, W - 28, 34), "Paint the ship", 24, TextAlignmentOptions.Left, Ui.TextCol);
            for (int i = 0; i < RowLabels.Length; i++)
            {
                int k = i;
                float top = 54 + i * 40;
                rows[i] = Ui.Button(Ui.TL("Row" + i, panel, 14, top, 280, 36), RowLabels[i], () => Select(k), 17);
                rows[i].Label.alignment = TextAlignmentOptions.Left;
                rows[i].Label.margin = new Vector4(12, 0, 6, 0);
                var sw = Ui.TL("Swatch" + i, panel, 302, top, W - 316, 36);
                swatches[i] = Ui.Box(sw, Color.gray);
                swatchText[i] = Ui.Text(sw, "", 14, TextAlignmentOptions.Center, Color.white);
            }
            lightRow = Ui.TL("Lights", panel, 14, 258, W - 28, 32).gameObject;
            for (int i = 0; i <= 6; i++)
            {
                int k = i;
                lightTabs[i] = Ui.Button(Ui.TL("Light" + i, lightRow.transform, i == 0 ? 0 : 66 + (i - 1) * 50, 0, i == 0 ? 60 : 46, 32), i == 0 ? "All" : i.ToString(), () => SelectLight(k), 16);
            }
            picker = new ColorPicker(panel, 14, 302, 170);
            picker.Changed += c => { if (!quiet) SetColour("#" + ColorUtility.ToHtmlStringRGB(c)); };
            Ui.Button(Ui.TL("Game", panel, 14, 486, 200, 34), "Game's colour", () => SetColour(""), 16);
            Ui.Button(Ui.TL("Back", panel, W - 134, 486, 120, 34), "Back", Back, 16);
            Ui.Button(Ui.TL("Copy", panel, 14, 528, 160, 34), "Copy code", Copy, 16);
            Ui.Button(Ui.TL("Paste", panel, 182, 528, 160, 34), "Paste code", Paste, 16);
            status = Ui.Text(Ui.TL("Status", panel, 14, 566, W - 28, 20), "", 13, TextAlignmentOptions.Left, Ui.TextBright);
            hint = Ui.Text(Ui.TL("Hint", panel, 14, 588, W - 28, 48), "", 13, TextAlignmentOptions.TopLeft, Ui.TextCol);
            hint.enableWordWrapping = true;
            root.gameObject.SetActive(false);
            Plugin.Log.LogInfo("Paint ship button added to the pause menu");
        }

        /// <summary>A copy of the Quit button, put just above it; the buttons above move up one place (as LethalConfig does).</summary>
        static void AddMenuButton(Transform buttons, GameObject quit)
        {
            var b = UnityEngine.Object.Instantiate(quit, buttons);
            b.name = "ShipPainter";
            var btn = b.GetComponent<Button>();
            btn.onClick = new Button.ButtonClickedEvent();
            btn.onClick.AddListener(Open);
            var label = b.GetComponentInChildren<TextMeshProUGUI>(true);
            if (label != null) label.text = "> Paint ship";
            var others = buttons.GetComponentsInChildren<Button>(true).Select(x => x.gameObject).Where(x => x != b).ToList();
            var ys = others.Select(x => ((RectTransform)x.transform).anchoredPosition.y).OrderBy(y => y).ToList();
            float step = ys.Zip(ys.Skip(1), (a, c) => Mathf.Abs(c - a)).Where(d => d > 1f).DefaultIfEmpty(40f).Min();
            foreach (var o in others.Where(x => x != quit)) ((RectTransform)o.transform).anchoredPosition += new Vector2(0, step);
            ((RectTransform)b.transform).anchoredPosition = ((RectTransform)quit.transform).anchoredPosition + new Vector2(0, step);
            Button = b;
        }

        internal static void Open()
        {
            if (root == null || menu == null) return;
            menu.mainButtonsPanel.SetActive(false);
            menu.playerListPanel?.SetActive(false);
            menu.debugMenuUI?.SetActive(false);
            if (menu.BGPanelTransparency != null) { bgAlpha = menu.BGPanelTransparency.alpha; menu.BGPanelTransparency.alpha = 0; }
            saveWas = Settings.File.SaveOnConfigSet;
            Settings.File.SaveOnConfigSet = false;
            // fit the panel to the screen's height
            var h = ((RectTransform)root.transform).rect.height;
            panel.localScale = Vector3.one * (h > 1 ? Mathf.Min(1.4f, h * 0.9f / H) : 1f);
            root.gameObject.SetActive(true);
            Painter.ApplyAll();   // a guest sees their own paint job while painting
            hint.text = HostPaint.Hosts != null && Settings.ShowHosts.Value
                ? "This lobby shows the host's paint job. While this is open you see your own, and only you; it's what everyone sees when you host."
                : "Look at what you want to paint before opening this. Changes show on the ship straight away.";
            status.text = "";
            Select(row);
        }

        /// <summary>Back to the pause menu's own buttons.</summary>
        static void Back()
        {
            Close();
            if (menu != null) menu.CloseQuickMenuPanels();
        }

        internal static void Close()
        {
            if (!IsOpen) return;
            root.gameObject.SetActive(false);
            if (menu != null && menu.BGPanelTransparency != null && bgAlpha >= 0) menu.BGPanelTransparency.alpha = bgAlpha;
            Settings.File.SaveOnConfigSet = saveWas;
            try { Settings.File.Save(); } catch (Exception e) { Plugin.Log.LogWarning("Couldn't save the paint job: " + e.Message); }
            Painter.ApplyAll();          // back to the host's on a guest
            HostPaint.HostChanged();     // the host sends the new paint job to everyone
        }

        internal static void Select(int r)
        {
            row = r;
            for (int i = 0; i < rows.Length; i++) Ui.SetOn(rows[i], i == r);
            lightRow.SetActive(r == LightsRow);
            SelectLight(light);
        }

        internal static void SelectLight(int l)
        {
            light = l;
            for (int i = 0; i < lightTabs.Length; i++) Ui.SetOn(lightTabs[i], i == l);
            quiet = true;
            picker.Set(Shown(row));
            quiet = false;
            Refresh();
        }

        /// <summary>The whole paint job as a share code, to the clipboard.</summary>
        internal static void Copy()
        {
            var code = PaintJob.FromSettings().ToCode();
            GUIUtility.systemCopyBuffer = code;
            status.text = "Copied: " + code;
        }

        /// <summary>A share code from the clipboard becomes this player's paint job.</summary>
        internal static void Paste()
        {
            if (!PaintJob.TryParse(GUIUtility.systemCopyBuffer, out var job)) { status.text = "The clipboard has no Ship Painter code (they start SP1-)"; return; }
            job.ToSettings();
            quiet = true; picker.Set(Shown(row)); quiet = false;
            Refresh();
            status.text = "Pasted";
        }

        /// <summary>The settings the selected row changes.</summary>
        static IEnumerable<ConfigEntry<string>> Entries()
        {
            if (row < LightsRow) return new[] { Settings.Colours[(Surface)row] };
            return light == 0 ? Settings.Lights : new[] { Settings.Lights[light - 1] };
        }

        internal static void SetColour(string hex)
        {
            foreach (var e in Entries()) e.Value = hex;   // each change repaints (cheap: colours only)
            if (hex == "") { quiet = true; picker.Set(Shown(row)); quiet = false; }
            Refresh();
        }

        /// <summary>The colour a row shows on the ship now (for lights: the selected one, or light 1 for all).</summary>
        static Color Shown(int r) => r < LightsRow ? Painter.Shown((Surface)r) : Painter.LightShown(r == row && light > 0 ? light - 1 : 0);

        static void Refresh()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                swatches[i].color = Shown(i);
                bool own = i < LightsRow ? Settings.Parse(Settings.Colours[(Surface)i].Value) == null : Settings.Lights.All(l => Settings.Parse(l.Value) == null);
                swatchText[i].text = own ? "game's" : "";
                var c = swatches[i].color;
                swatchText[i].color = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f > 0.5f ? Color.black : Color.white;
            }
        }
    }

    [HarmonyPatch(typeof(QuickMenuManager), "Start")]
    internal static class PaintScreenBuildPatch
    {
        static void Postfix(QuickMenuManager __instance)
        {
            try { PaintScreen.Build(__instance); }
            catch (Exception e) { Plugin.Log.LogError("Couldn't add the Paint ship button (the settings still work): " + e); }
        }
    }

    /// <summary>The pause menu going back to its main page (Back, or the menu closing) closes the painter too.</summary>
    [HarmonyPatch(typeof(QuickMenuManager), nameof(QuickMenuManager.CloseQuickMenuPanels))]
    internal static class PaintScreenClosePatch
    {
        static void Postfix() => PaintScreen.Close();
    }
}
