using HarmonyLib;
using IF_Teleporter.Buildables;
using UnityEngine;

namespace IF_Teleporter.HarmonyPatches.Patches;

[HarmonyPatch(typeof(Constructable), nameof(Constructable.UpdateMaterial))]
public static class ConstructableOnConstructedChangedPatch1
{
    [HarmonyPostfix]
    public static void Postfix(Constructable __instance)
    {
        if (__instance.techType != BuildableTeleporter1.Info.TechType) return;
        bool complete = __instance.constructedAmount >= 1f;
        var portal = __instance.GetComponentInChildren<PrecursorTeleporter>(true);
        var terminal = __instance.GetComponentInChildren<PrecursorTeleporterActivationTerminal>(true);

        if (terminal != null)
        {
            terminal.unlocked = complete;
            if (terminal.transform.childCount > 0)
                terminal.transform.GetChild(0).gameObject.SetActive(complete);
        }
        if (portal == null) return;
        var mesh = portal.transform.Find("Meshes");
        if (mesh != null) mesh.gameObject.SetActive(complete);

        var identity = __instance.GetComponent<PrefabIdentifier>();
        var manager = PlayerPatch.MyTeleManager;
        if (identity == null || string.IsNullOrEmpty(identity.Id) || manager == null) return;
        if (__instance.constructedAmount <= 0f && !__instance.constructed)
        {
            manager.UnregisterTeleporter(identity.Id);
            portal.ToggleDoor(false);
            return;
        }
        if (complete && !manager.TeleporterExists(identity.Id))
            CustomPortal.Register(portal, __instance);
        manager.SetTeleporterConstructed(identity.Id, complete);
        if (!complete) portal.ToggleDoor(false);
    }
}
