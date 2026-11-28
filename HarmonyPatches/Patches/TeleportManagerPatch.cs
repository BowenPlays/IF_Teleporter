using System;
using System.Reflection;
using HarmonyLib;
using IF_Teleporter.DataClasses;
using Newtonsoft.Json;

namespace IF_Teleporter.HarmonyPatches.Patches;

public class TeleportManagerPatch
{
    internal static bool TryReadToggle(string identifier, out TeleporterToggleData data)
    {
        data = null;
        if (string.IsNullOrEmpty(identifier) || !identifier.TrimStart().StartsWith("{")) return false;
        try
        {
            data = JsonConvert.DeserializeObject<TeleporterToggleData>(identifier);
            return data != null && !string.IsNullOrEmpty(data.identifier);
        }
        catch (JsonException) { return false; }
    }

    [HarmonyPatch(typeof(TeleporterManager), nameof(TeleporterManager.ActivateTeleporter))]
    public static class OnActivateTeleporterPatch
    {
        [HarmonyPrefix]
        public static bool Prefix(string identifier)
        {
            if (!TryReadToggle(identifier, out var data)) return true;
            if (TeleporterManager.main == null) return false;
            if (data.open)
                TeleporterManager.main.activeTeleporters.Add(data.identifier);
            else
                TeleporterManager.main.activeTeleporters.Remove(data.identifier);

            var eventField = typeof(TeleporterManager).GetField("TeleporterActivateEvent",
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (eventField?.GetValue(null) is MulticastDelegate handler)
                handler.DynamicInvoke(identifier);
            return false;
        }
    }
}
