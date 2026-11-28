using System;
using System.Collections;
using IF_Teleporter.Buildables;
using IF_Teleporter.DataClasses;
using HarmonyLib;
using UnityEngine;

namespace IF_Teleporter.HarmonyPatches.Patches;

internal static class CustomPortal
{
    public static Constructable Root(Component component)
    {
        if (component == null) return null;
        var root = component.GetComponentInParent<Constructable>();
        return root != null && root.techType == BuildableTeleporter1.Info.TechType ? root : null;
    }

    public static bool Register(PrecursorTeleporter portal, Constructable root)
    {
        var identity = root.GetComponent<PrefabIdentifier>();
        if (identity == null || string.IsNullOrEmpty(identity.Id) || PlayerPatch.MyTeleManager == null)
            return false;

        portal.teleporterIdentifier = identity.Id;
        var forward = new Vector3(portal.transform.forward.x, 0, portal.transform.forward.z).normalized;
        var position = portal.transform.position;
        var arrival = position + forward * 5f + Vector3.up * 3f;
        var angle = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
        PlayerPatch.MyTeleManager.RegisterTeleporter(identity.Id, position, arrival, angle, "None", root.constructedAmount >= 1f);
        return true;
    }
}

[HarmonyPatch(typeof(PrecursorTeleporter), nameof(PrecursorTeleporter.BeginTeleportPlayer))]
public static class PrecursorTeleporterPatch
{
    [HarmonyPrefix]
    public static bool Prefix(PrecursorTeleporter __instance, GameObject teleportObject)
    {
        var root = CustomPortal.Root(__instance);
        if (root == null) return true;
        var manager = PlayerPatch.MyTeleManager;
        var source = manager?.GetTeleporterData(__instance.teleporterIdentifier);
        if (root.constructedAmount < 1f || source == null || !source.Constructed || !source.Unlocked || !__instance.isOpen)
            return false;
        var destination = manager.GetMatchingTeleporterData(source.TeleporterIdentifier, source.TabletType);
        if (destination == null) return false;

        // Loaded solid colliders can be checked here; distant, streamed-out terrain cannot.
        if (Physics.CheckCapsule(destination.WarpPosition + Vector3.up * 0.3f,
                destination.WarpPosition + Vector3.up * 1.5f, 0.3f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            Plugin.LogWarning("Teleporter arrival is obstructed: " + destination.TeleporterIdentifier);
            return false;
        }
        __instance.warpToPos = destination.WarpPosition;
        __instance.warpToAngle = destination.WarpAngle;
        __instance.hasFirstUse = false;
        return true;
    }
}

[HarmonyPatch(typeof(PrecursorTeleporter), nameof(PrecursorTeleporter.Start))]
public static class PrecursorTeleporterPatchStart
{
    [HarmonyPrefix]
    public static bool Prefix(PrecursorTeleporter __instance)
    {
        var root = CustomPortal.Root(__instance);
        if (root == null) return true;
        __instance.teleporterIdentifier = string.Empty;
        __instance.StartCoroutine(Initialize(__instance, root));
        return false;
    }

    private static IEnumerator Initialize(PrecursorTeleporter portal, Constructable root)
    {
        // Construction and deserialization can assign the native ID after Start.
        yield return null;
        while (portal != null && root != null && !CustomPortal.Register(portal, root))
            yield return null;

        if (portal == null || root == null) yield break;
        if (portal.portalFxPrefab == null || portal.portalFxSpawnPoint == null)
        {
            Plugin.LogError("Custom portal missing visual effects prefab or spawn point.");
            yield break;
        }
        var effect = Utils.SpawnZeroedAt(portal.portalFxPrefab, portal.portalFxSpawnPoint, false);
        portal.portalFxControl = effect.GetComponent<VFXPrecursorTeleporter>();
        PortalTabletColour.Apply(portal.portalFxControl,
            PlayerPatch.MyTeleManager?.GetTeleporterData(portal.teleporterIdentifier)?.TabletType);
        portal.InitializeDoor(TeleporterManager.main != null && TeleporterManager.GetTeleporterActive(portal.teleporterIdentifier));
    }
}

[HarmonyPatch(typeof(PrecursorTeleporter), nameof(PrecursorTeleporter.ToggleDoor))]
public static class ToggleDoorTeleporterPatch
{
    [HarmonyPrefix]
    public static bool Prefix(PrecursorTeleporter __instance, bool open)
    {
        if (CustomPortal.Root(__instance) == null) return true;
        if (open && (TeleporterManager.main == null || string.IsNullOrEmpty(__instance.teleporterIdentifier) ||
                     !TeleporterManager.GetTeleporterActive(__instance.teleporterIdentifier))) return false;
        if (__instance.portalFxControl != null)
        {
            if (open)
            {
                PortalTabletColour.Apply(__instance.portalFxControl,
                    PlayerPatch.MyTeleManager?.GetTeleporterData(__instance.teleporterIdentifier)?.TabletType);
                __instance.portalFxControl.FadeIn();
            }
            else __instance.portalFxControl.FadeOut();
        }
        if (open && !__instance.isOpen)
        {
            Utils.PlayFMODAsset(__instance.powerUpSound, __instance.transform, 20f);
            __instance.activeLoopSound?.Play();
        }
        if (!open) __instance.activeLoopSound?.Stop();
        __instance.isOpen = open;
        return false;
    }
}

[HarmonyPatch(typeof(PrecursorTeleporter), "OnActivateTeleporter")]
public static class OnActivateTeleporterPatch
{
    [HarmonyPrefix]
    public static bool Prefix(PrecursorTeleporter __instance, string identifier)
    {
        if (CustomPortal.Root(__instance) == null)
            return !TeleportManagerPatch.TryReadToggle(identifier, out _);
        if (TeleportManagerPatch.TryReadToggle(identifier, out var data) &&
            data.identifier == __instance.teleporterIdentifier)
            __instance.ToggleDoor(data.open);
        return false;
    }
}
