using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using HarmonyLib;

namespace IF_Teleporter.HarmonyPatches.Patches;

internal sealed class PortalTabletColour : MonoBehaviour
{
    private sealed class MaterialColour
    {
        internal Material Material;
        internal string Property;
        internal Color Original;
    }

    private readonly List<MaterialColour> colours = new();
    private readonly List<Material> materials = new();
    private readonly Dictionary<ParticleSystem, ParticleSystem.MinMaxGradient> particles = new();
    private readonly Dictionary<ParticleSystem, ParticleSystem.MinMaxGradient> lifetimeColours = new();
    private readonly Dictionary<Light, Color> lights = new();
    private bool captured;
    private string applied;

    internal static void Apply(VFXPrecursorTeleporter effect, string tablet)
    {
        if (effect == null || !TryGetHue(tablet, out float hue, out bool white)) return;
        var colour = effect.GetComponent<PortalTabletColour>();
        if (colour == null) colour = effect.gameObject.AddComponent<PortalTabletColour>();
        colour.SetTablet(effect, tablet, hue, white);
    }

    internal static bool TryGetHue(string tablet, out float hue, out bool white)
    {
        white = false;
        switch (tablet)
        {
            case "PrecursorKey_Purple": hue = 0.77f; return true;
            case "PrecursorKey_Blue": hue = 0.61f; return true;
            case "PrecursorKey_Red": hue = 0f; return true;
            case "PrecursorKey_Orange": hue = 0.08f; return true;
            case "PrecursorKey_White": hue = 0f; white = true; return true;
            default: hue = 0f; return false;
        }
    }

    private void Capture(VFXPrecursorTeleporter effect)
    {
        if (captured) return;
        captured = true;
        var portalRenderer = AccessTools.Field(typeof(VFXPrecursorTeleporter), "portalRenderer").GetValue(effect) as Renderer;
        var seen = new HashSet<Material>();
        if (portalRenderer != null)
        {
            // The game already owns this material instance and destroys it in OnDestroy.
            CaptureMaterial(portalRenderer.material, seen);
        }
        else
            Plugin.LogWarning("Portal colour: native portalRenderer reference missing.");

        foreach (var renderer in GetComponentsInChildren<Renderer>(true))
        {
            if (renderer == portalRenderer) continue;
            foreach (var material in renderer.materials)
            {
                if (material == null || seen.Contains(material)) continue;
                materials.Add(material);
                CaptureMaterial(material, seen);
            }
        }

        foreach (var particle in GetComponentsInChildren<ParticleSystem>(true))
        {
            particles.Add(particle, particle.main.startColor);
            if (particle.colorOverLifetime.enabled)
                lifetimeColours.Add(particle, particle.colorOverLifetime.color);
        }
        foreach (var light in GetComponentsInChildren<Light>(true))
            lights.Add(light, light.color);
    }

    private void CaptureMaterial(Material material, HashSet<Material> seen)
    {
        if (material == null || !seen.Add(material) || material.shader == null) return;
        var shader = material.shader;
        Plugin.LogDebug("Portal shader: " + shader.name + " material=" + material.name);
        for (int i = 0; i < shader.GetPropertyCount(); i++)
        {
            string property = shader.GetPropertyName(i);
            var type = shader.GetPropertyType(i);
            if (type == ShaderPropertyType.Color)
            {
                var original = material.GetColor(property);
                colours.Add(new MaterialColour { Material = material, Property = property, Original = original });
                Plugin.LogDebug("Portal colour property " + property + "=" + original);
            }
            else if (type == ShaderPropertyType.Texture)
            {
                var texture = material.GetTexture(property);
                Plugin.LogDebug("Portal texture " + property + "=" + (texture != null ? texture.name : "null"));
            }
        }
    }

    private void SetTablet(VFXPrecursorTeleporter effect, string tablet, float hue, bool white)
    {
        if (applied == tablet) return;
        Capture(effect);
        foreach (var entry in colours)
            if (entry.Material != null)
                entry.Material.SetColor(entry.Property, Tint(entry.Original, hue, white));

        foreach (var entry in particles)
        {
            if (entry.Key == null) continue;
            var main = entry.Key.main;
            main.startColor = TintGradient(entry.Value, hue, white);
        }
        foreach (var entry in lifetimeColours)
        {
            if (entry.Key == null) continue;
            var lifetime = entry.Key.colorOverLifetime;
            lifetime.color = TintGradient(entry.Value, hue, white);
        }
        foreach (var entry in lights)
            if (entry.Key != null) entry.Key.color = Tint(entry.Value, hue, white);

        applied = tablet;
        Plugin.LogDebug("Portal colour " + tablet + ": " + colours.Count + " material properties, " +
            particles.Count + " particle systems, " + lights.Count + " lights.");
    }

    internal static Color Tint(Color original, float hue, bool white)
    {
        Color.RGBToHSV(original, out _, out float saturation, out float value);
        // Leave neutral masks and black/white highlights intact.
        if (saturation < 0.05f) return original;
        var result = Color.HSVToRGB(hue, white ? 0f : saturation, value, true);
        result.a = original.a;
        return result;
    }

    private static Gradient TintGradient(Gradient original, float hue, bool white)
    {
        if (original == null) return null;
        var keys = original.colorKeys;
        for (int i = 0; i < keys.Length; i++)
            keys[i].color = Tint(keys[i].color, hue, white);
        var result = new Gradient { mode = original.mode };
        result.SetKeys(keys, original.alphaKeys);
        return result;
    }

    private static ParticleSystem.MinMaxGradient TintGradient(ParticleSystem.MinMaxGradient original, float hue, bool white)
    {
        switch (original.mode)
        {
            case ParticleSystemGradientMode.Color:
                return new ParticleSystem.MinMaxGradient(Tint(original.color, hue, white));
            case ParticleSystemGradientMode.TwoColors:
                return new ParticleSystem.MinMaxGradient(Tint(original.colorMin, hue, white), Tint(original.colorMax, hue, white));
            case ParticleSystemGradientMode.TwoGradients:
                return new ParticleSystem.MinMaxGradient(TintGradient(original.gradientMin, hue, white), TintGradient(original.gradientMax, hue, white));
            case ParticleSystemGradientMode.Gradient:
            case ParticleSystemGradientMode.RandomColor:
                var result = new ParticleSystem.MinMaxGradient(TintGradient(original.gradient, hue, white));
                result.mode = original.mode;
                return result;
            default:
                return original;
        }
    }

    private void OnDestroy()
    {
        foreach (var material in materials)
            if (material != null) Destroy(material);
    }
}
