using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering;

namespace IF_Teleporter.HarmonyPatches.Patches;

internal sealed class WarpScreenTabletColour : MonoBehaviour
{
    private readonly Dictionary<string, Color> originals = new();
    private Material material;
    private Vector4 originalStrength;
    private bool strengthCaptured;
    private const string StrengthProperty = "_ColorStrength";

    internal bool Active => material != null && (originals.Count > 0 || strengthCaptured);

    internal void Apply(Material target, string tablet)
    {
        Restore();
        if (target == null || target.shader == null ||
            !PortalTabletColour.TryGetHue(tablet, out float hue, out bool white)) return;

        material = target;
        var shader = material.shader;
        Plugin.LogDebug("Warp screen shader: " + shader.name);
        for (int i = 0; i < shader.GetPropertyCount(); i++)
        {
            string property = shader.GetPropertyName(i);
            var type = shader.GetPropertyType(i);
            if (type == ShaderPropertyType.Color)
            {
                Color original = material.GetColor(property);
                originals.Add(property, original);
                Color tinted = PortalTabletColour.Tint(original, hue, white);
                material.SetColor(property, tinted);
                Plugin.LogDebug("Warp screen colour " + property + ": " + original + " -> " + tinted);
            }
            else if (type == ShaderPropertyType.Vector && property == StrengthProperty)
            {
                // The circuitry and electrical layers use this HDR RGB multiplier.
                originalStrength = material.GetVector(property);
                strengthCaptured = true;
                var tinted = PortalTabletColour.Tint(
                    new Color(originalStrength.x, originalStrength.y, originalStrength.z, originalStrength.w),
                    hue, white);
                var strength = new Vector4(tinted.r, tinted.g, tinted.b, originalStrength.w);
                material.SetVector(property, strength);
                Plugin.LogDebug("Warp screen vector " + property + ": " + originalStrength + " -> " + strength);
            }
            else if (type == ShaderPropertyType.Texture)
            {
                var texture = material.GetTexture(property);
                Plugin.LogDebug("Warp screen texture " + property + "=" + (texture != null ? texture.name : "null"));
            }
        }
        Plugin.LogDebug("Warp screen tablet " + tablet + ": " + originals.Count + " colour properties.");
    }

    internal void Restore()
    {
        if (material != null)
        {
            foreach (var entry in originals)
                material.SetColor(entry.Key, entry.Value);
            if (strengthCaptured)
                material.SetVector(StrengthProperty, originalStrength);
        }
        strengthCaptured = false;
        originals.Clear();
        material = null;
    }

    private void OnDisable() => Restore();
    private void OnDestroy() => Restore();
}

[HarmonyPatch(typeof(TeleportScreenFXController), "StartTeleport")]
internal static class WarpScreenStartPatch
{
    private static void Prefix(TeleportScreenFXController __instance)
    {
        // The native coroutine assigns activeTeleporter before raising TeleportEventStart.
        var colour = __instance.GetComponent<WarpScreenTabletColour>();
        if (colour != null) colour.Restore();

        var portal = PrecursorTeleporter.activeTeleporter;
        if (CustomPortal.Root(portal) == null) return;
        var data = PlayerPatch.MyTeleManager?.GetTeleporterData(portal.teleporterIdentifier);
        if (data == null || !PortalTabletColour.TryGetHue(data.TabletType, out _, out _)) return;

        var fx = __instance.GetComponent<TeleportScreenFX>();
        if (fx == null || fx.mat == null) return;
        if (colour == null) colour = __instance.gameObject.AddComponent<WarpScreenTabletColour>();
        colour.Apply(fx.mat, data.TabletType);
    }
}

[HarmonyPatch(typeof(TeleportScreenFXController), "Update")]
internal static class WarpScreenFadePatch
{
    private static void Postfix(TeleportScreenFXController __instance)
    {
        var colour = __instance.GetComponent<WarpScreenTabletColour>();
        if (colour == null || !colour.Active) return;
        var fx = __instance.GetComponent<TeleportScreenFX>();
        if (fx == null || fx.amount <= 0f) colour.Restore();
    }
}

[HarmonyPatch(typeof(TeleportScreenFXController), "OnDisable")]
internal static class WarpScreenDisablePatch
{
    private static void Prefix(TeleportScreenFXController __instance)
    {
        __instance.GetComponent<WarpScreenTabletColour>()?.Restore();
    }
}
