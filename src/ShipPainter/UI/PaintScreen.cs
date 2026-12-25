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
        const float W = 440, H = 794;
        /// <summary>Rows: the four surfaces, the lights, then every part (Parts.All).</summary>
        static readonly string[] RowLabels = new[] { "Inside walls", "Floor", "Ceiling", "Outside", "Lights" }.Concat(Parts.All.Select(p => p.Label)).ToArray();
        const int LightsRow = 4, FirstPart = 5;

        static QuickMenuManager menu;
        static RectTransform root, panel;
        static readonly UiButton[] rows = new UiButton[RowLabels.Length];
        static readonly Image[] swatches = new Image[RowLabels.Length];
        static readonly TextMeshProUGUI[] swatchText = new TextMeshProUGUI[RowLabels.Length];
        static readonly UiButton[] lightTabs = new UiButton[7];   // 0 = all, 1..6
        static GameObject lightRow, patternRow;
        static UiButton patternName, patternSize;
        static ColorPicker picker;
        static int row, light;    // light: 0 = all six, 1..6 = one
        static float bgAlpha = -1;
        static bool saveWas;
        /// <summary>This player's paint job when the painter opened: closing sends it to the lobby only if it changed.</summary>
        static string codeAtOpen;
        /// <summary>This player's own settings when the painter opened on the lobby's look: put back if they close it without painting.</summary>
        static Dictionary<ConfigEntryBase, string> ownAtOpen;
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
            Ui.Font = quit.GetComponentInChildren<TextMeshProUGUI>(true)?.font;   // only if the game's 3270 font isn't found
            AddMenuButton(buttons, quit.gameObject);

            root = Ui.Rect("ShipPainterScreen", qm.menuContainer.transform, 0, 0, 0, 0);
            root.anchorMin = Vector2.zero; root.anchorMax = Vector2.one; root.sizeDelta = Vector2.zero;
            panel = Ui.Rect("Panel", root, 0, 0, W, H);
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0, 0.5f);
            panel.anchoredPosition = new Vector2(30, 0);
            Ui.Box(panel, Ui.Panel);
            Ui.Border(panel);

            Ui.Text(Ui.TL("Title", panel, 14, 10, W - 28, 34), "Paint the ship", 26, TextAlignmentOptions.Left);
            Ui.Rule(panel, 14, 46, W - 28);
            const float cell = (W - 28 - 8) / 2;
            for (int i = 0; i < RowLabels.Length; i++)
            {
                int k = i;
                var rt = Ui.TL("Row" + i, panel, 14 + (i % 2) * (cell + 8), 54 + (i / 2) * 36, cell, 32);
                rows[i] = Ui.Button(rt, RowLabels[i], () => Select(k), 14);
                rows[i].Label.alignment = TextAlignmentOptions.Left;
                rows[i].Label.margin = new Vector4(8, 0, 58, 0);
                var sw = Ui.TL("Swatch", rt, cell - 54, 5, 48, 22);
                swatches[i] = Ui.Box(sw, Color.gray);
                swatches[i].raycastTarget = false;
                swatchText[i] = Ui.Text(sw, "", 11, TextAlignmentOptions.Center, Color.white);
                swatchText[i].margin = Vector4.zero;
            }
            float below = 54 + ((RowLabels.Length + 1) / 2) * 36;
            lightRow = Ui.TL("Lights", panel, 14, below + 4, W - 28, 32).gameObject;
            for (int i = 0; i <= 6; i++)
            {
                int k = i;
                lightTabs[i] = Ui.Button(Ui.TL("Light" + i, lightRow.transform, i == 0 ? 0 : 66 + (i - 1) * 50, 0, i == 0 ? 60 : 46, 32), i == 0 ? "All" : i.ToString(), () => SelectLight(k), 16);
            }
            patternRow = Ui.TL("Pattern", panel, 14, below + 4, W - 28, 32).gameObject;
            Ui.Button(Ui.TL("Prev", patternRow.transform, 0, 0, 36, 32), "<", () => NextPattern(-1), 18);
            patternName = Ui.Button(Ui.TL("Name", patternRow.transform, 42, 0, 214, 32), "", () => NextPattern(1), 14);
            Ui.Button(Ui.TL("Next", patternRow.transform, 262, 0, 36, 32), ">", () => NextPattern(1), 18);
            patternSize = Ui.Button(Ui.TL("Size", patternRow.transform, 304, 0, W - 28 - 304, 32), "", NextSize, 14);
            picker = new ColorPicker(panel, 14, below + 44, 170);
            picker.Changed += c => { if (!quiet) SetColour("#" + ColorUtility.ToHtmlStringRGB(c)); };
            float y = below + 44 + 180;
            Ui.Button(Ui.TL("Game", panel, 14, y, 200, 34), "Game's colour", () => SetColour(""), 16);
            Ui.Button(Ui.TL("Back", panel, W - 134, y, 120, 34), "Back", Back, 16);
            Ui.Button(Ui.TL("Copy", panel, 14, y + 42, 160, 34), "Copy code", Copy, 16);
            Ui.Button(Ui.TL("Paste", panel, 182, y + 42, 160, 34), "Paste code", Paste, 16);
            Ui.Button(Ui.TL("Folder", panel, 14, y + 84, 200, 34), "Pictures folder", OpenFolder, 16);
            status = Ui.Text(Ui.TL("Status", panel, 14, y + 122, W - 28, 20), "", 13, TextAlignmentOptions.Left);
            hint = Ui.Text(Ui.TL("Hint", panel, 14, y + 144, W - 28, 48), "", 13, TextAlignmentOptions.TopLeft);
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
            // the painter starts from what the lobby shows now (it becomes this player's own if they paint)
            ownAtOpen = null;
            bool lobby = HostPaint.Lobby != null && (HostPaint.IsHost || Settings.ShowHosts.Value);
            if (lobby && HostPaint.LobbyCode != PaintJob.FromSettings().ToCode())
            {
                ownAtOpen = Settings.File.Where(kv => kv.Value != Settings.ShowHosts).ToDictionary(kv => kv.Value, kv => kv.Value.GetSerializedValue());
                HostPaint.Lobby.ToSettings();
            }
            codeAtOpen = PaintJob.FromSettings().ToCode();
            Painter.ApplyAll();   // the painter's own paint job (the lobby's look, as it opened) shows while painting
            hint.text = lobby
                ? "This starts from what the lobby shows now. When you close it with changes, this is what everyone in the lobby sees."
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
            bool painted = PaintJob.FromSettings().ToCode() != codeAtOpen;
            if (!painted && ownAtOpen != null)   // looked but didn't paint: their own paint job stays as it was
                foreach (var kv in ownAtOpen) kv.Key.SetSerializedValue(kv.Value);
            ownAtOpen = null;
            root.gameObject.SetActive(false);
            if (menu != null && menu.BGPanelTransparency != null && bgAlpha >= 0) menu.BGPanelTransparency.alpha = bgAlpha;
            Settings.File.SaveOnConfigSet = saveWas;
            try { Settings.File.Save(); } catch (Exception e) { Plugin.Log.LogWarning("Couldn't save the paint job: " + e.Message); }
            if (painted) HostPaint.Changed();   // changed: it becomes the lobby's, for everyone
            Painter.ApplyAll();          // back to the lobby's
        }

        internal static void Select(int r)
        {
            row = r;
            for (int i = 0; i < rows.Length; i++) Ui.SetOn(rows[i], i == r);
            lightRow.SetActive(r == LightsRow);
            patternRow.SetActive(r < LightsRow);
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
            var job = PaintJob.FromSettings();
            var code = job.ToCode();
            GUIUtility.systemCopyBuffer = code;
            status.text = job.Looks.Any(l => l.IsPicture) ? "Copied (a friend needs the same picture files)" : "Copied: " + code;
        }

        /// <summary>A share code from the clipboard becomes this player's paint job.</summary>
        internal static void Paste()
        {
            if (!PaintJob.TryParse(GUIUtility.systemCopyBuffer, out var job)) { status.text = "The clipboard has no Ship Painter code (they start SP1-)"; return; }
            int missing = job.ToSettings();
            quiet = true; picker.Set(Shown(row)); quiet = false;
            Refresh();
            status.text = missing == 0 ? "Pasted" : $"Pasted; {missing} picture(s) in it aren't in your Pictures folder";
        }

        /// <summary>The choices for a surface: no pattern, the built-in ones, then the player's pictures (the folder is read each time).</summary>
        static List<string> PatternChoices() => new[] { "" }.Concat(Patterns.All.Select(p => p.ToString()))
            .Concat(Pictures.Files().Select(f => Settings.PicturePrefix + f)).ToList();

        static string PatternLabel(string v)
        {
            if (string.IsNullOrWhiteSpace(v)) return "No pattern";
            if (v.StartsWith(Settings.PicturePrefix, StringComparison.OrdinalIgnoreCase)) return "Picture: " + v.Substring(Settings.PicturePrefix.Length);
            return Patterns.TryParse(v, out var p) ? Patterns.Label(p) : v;
        }

        /// <summary>The next (or previous) pattern or picture on the selected surface.</summary>
        internal static void NextPattern(int dir)
        {
            if (row >= LightsRow) return;
            var e = Settings.PatternOf[(Surface)row];
            var all = PatternChoices();
            int i = all.FindIndex(x => string.Equals(x, e.Value?.Trim() ?? "", StringComparison.OrdinalIgnoreCase));
            i = ((i < 0 ? 0 : i + dir) % all.Count + all.Count) % all.Count;
            e.Value = all[i];
            if (all[i].StartsWith(Settings.PicturePrefix) && Painter.PatternShown((Surface)row) == null)
                status.text = "That picture couldn't be read (PNG or JPG only)";
            else status.text = all.Count == 1 + Patterns.All.Length && i == 0 ? "Put your own PNG or JPG pictures in the Pictures folder" : "";
            Refresh();
        }

        internal static void NextSize()
        {
            if (row >= LightsRow) return;
            var e = Settings.SizeOf[(Surface)row];
            e.Value = Settings.SizeNames[(Settings.SizeIndex(e.Value) + 1) % Settings.SizeNames.Length];
            Refresh();
        }

        static void OpenFolder()
        {
            Pictures.MakeFolder();
            Application.OpenURL("file:///" + Pictures.Folder.Replace(System.IO.Path.DirectorySeparatorChar, '/'));
            status.text = "Put PNG or JPG pictures there, then pick them with < >";
        }

        /// <summary>The settings the selected row changes.</summary>
        static IEnumerable<ConfigEntry<string>> Entries()
        {
            if (row < LightsRow) return new[] { Settings.Colours[(Surface)row] };
            if (row >= FirstPart) return new[] { Settings.PartColours[row - FirstPart] };
            return light == 0 ? Settings.Lights : new[] { Settings.Lights[light - 1] };
        }

        internal static void SetColour(string hex)
        {
            foreach (var e in Entries()) e.Value = hex;   // each change repaints (cheap: colours only)
            if (hex == "") { quiet = true; picker.Set(Shown(row)); quiet = false; }
            Refresh();
        }

        /// <summary>The colour a row shows on the ship now (for lights: the selected one, or light 1 for all).</summary>
        static Color Shown(int r) => r < LightsRow ? Painter.Shown((Surface)r) : r >= FirstPart ? Painter.PartShown(r - FirstPart)
            : Painter.LightShown(r == row && light > 0 ? light - 1 : 0);

        static void Refresh()
        {
            for (int i = 0; i < rows.Length; i++)
            {
                swatches[i].color = Shown(i);
                bool own = i < LightsRow ? Settings.Parse(Settings.Colours[(Surface)i].Value) == null
                    : i >= FirstPart ? Settings.Parse(Settings.PartColours[i - FirstPart].Value) == null
                    : Settings.Lights.All(l => Settings.Parse(l.Value) == null);
                swatchText[i].text = own ? "game" : "";
                var c = swatches[i].color;
                swatchText[i].color = c.r * 0.3f + c.g * 0.59f + c.b * 0.11f > 0.5f ? Color.black : Color.white;
            }
            if (row < LightsRow)
            {
                var s = (Surface)row;
                var v = Settings.PatternOf[s].Value;
                patternName.Label.text = PatternLabel(v);
                patternSize.Label.text = string.IsNullOrWhiteSpace(v) ? "" : "Size: " + Settings.SizeNames[Settings.SizeIndex(Settings.SizeOf[s].Value)];
                patternSize.Button.gameObject.SetActive(!string.IsNullOrWhiteSpace(v));   // no pattern: no size (and no empty frame)
            }
        }
    }

    /// <summary>The pause menu was built: add the Paint ship button and the painter panel to it.</summary>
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
