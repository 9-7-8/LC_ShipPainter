using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ShipPainter
{
    /// <summary>Paints ShipInventory's chute (QUEUE 5im; her words 2026-12-11: "can we make ship painter also have an option to paint
    /// the chute for ship inventory when it's installed?"). Soft dependency: nothing happens without ShipInventory
    /// (LethalCompanyModding-ShipInventoryUpdated, class ShipInventoryUpdated.Scripts.ChuteRetrieve). The chute is bought and placed
    /// like ship furniture, so it's found when it appears (ChuteRetrieve.Awake, postfix) and on every repaint. Each of its renderers
    /// gets its own copies of its materials, tinted like the ship's other parts; the game's own colour comes back when unpainted.</summary>
    [HarmonyPatch]
    internal static class ChutePaint
    {
        const string ChuteType = "ShipInventoryUpdated.Scripts.ChuteRetrieve";
        static Type type;
        static readonly List<(Material copy, Color original)> copies = new List<(Material, Color)>();
        static readonly HashSet<int> done = new HashSet<int>();
        static Color? current;

        static bool Prepare() { type = AccessTools.TypeByName(ChuteType); return type != null; }
        static MethodBase TargetMethod() => AccessTools.Method(type, "Awake");

        static void Postfix(Component __instance)
        {
            try { Adopt(__instance); Paint(); }
            catch (Exception e) { Plugin.Log.LogWarning("Couldn't paint ShipInventory's chute: " + e.Message); }
        }

        /// <summary>Called by Painter.ApplyAll with the chute's colour (null: the game's own).</summary>
        internal static void Apply(Color? colour)
        {
            current = colour;
            if (type == null) return;
            try
            {
                foreach (var o in UnityEngine.Object.FindObjectsOfType(type)) Adopt((Component)o);
                Paint();
            }
            catch (Exception e) { Plugin.Log.LogWarning("Couldn't paint ShipInventory's chute: " + e.Message); }
        }

        static void Adopt(Component chute)
        {
            if (chute == null || !done.Add(chute.gameObject.GetInstanceID())) return;
            copies.RemoveAll(c => c.copy == null);
            int n = 0;
            foreach (var r in chute.GetComponentsInChildren<Renderer>(true))
            {
                if (!(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null || !mats[i].HasProperty("_Color") && !mats[i].HasProperty("_BaseColor")) continue;
                    var copy = new Material(mats[i]) { name = Parts.BaseName(mats[i]) + " (ShipInventory chute, Ship Painter)" };
                    copies.Add((copy, mats[i].color));
                    mats[i] = copy; n++;
                }
                r.sharedMaterials = mats;
            }
            Plugin.Log.LogInfo($"ShipInventory's chute found: {n} materials can be painted");
        }

        static void Paint()
        {
            foreach (var (copy, original) in copies) if (copy != null) copy.color = current ?? original;
        }
    }
}
