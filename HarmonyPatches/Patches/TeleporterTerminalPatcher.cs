using System;
using System.Collections;
using HarmonyLib;
using IF_Teleporter.DataClasses;
using IF_Teleporter.Managers;
using UnityEngine;

namespace IF_Teleporter.HarmonyPatches.Patches;

internal static class TerminalInteraction
{
    private static readonly TechType[] Tablets =
    {
        TechType.PrecursorKey_Purple, TechType.PrecursorKey_Blue, TechType.PrecursorKey_Red,
        TechType.PrecursorKey_Orange, TechType.PrecursorKey_White
    };

    internal static TeleporterData Data(PrecursorTeleporterActivationTerminal terminal)
    {
        var root = CustomPortal.Root(terminal);
        if (root == null || root.constructedAmount < 1f) return null;
        var identity = root.GetComponent<PrefabIdentifier>();
        return identity == null ? null : PlayerPatch.MyTeleManager?.GetTeleporterData(identity.Id);
    }

    internal static void Interact(PrecursorTeleporterActivationTerminal terminal)
    {
        var data = Data(terminal);
        if (data == null || !terminal.unlocked || terminal.crystalObject != null || Inventory.main == null) return;
        var container = Inventory.main.container;
        if (container == null) return;

        // A reserved tablet is owned by the terminal but cannot activate a channel until the cinematic ends.
        if (TeleManager.IsChannel(data.TabletType))
        {
            if (!Enum.TryParse(data.TabletType, true, out TechType tablet)) return;
            terminal.StartCoroutine(ReturnTablet(terminal, data, tablet));
            return;
        }

        Pickupable item = null;
        if (data.TabletType == "None")
            item = container.RemoveItem(TechType.PrecursorIonCrystal);
        else if (data.TabletType == "PrecursorIonCrystal")
        {
            foreach (var type in Tablets)
            {
                item = container.RemoveItem(type);
                if (item != null) break;
            }
        }
        if (item == null) return;

        var inserted = item.GetTechType().ToString();
        bool calibration = TeleManager.IsChannel(inserted);
        if (calibration)
            PlayerPatch.MyTeleManager.ReserveCalibrationTablet(data.TeleporterIdentifier, inserted);
        else
            PlayerPatch.MyTeleManager.SetTeleporterTabletType(data.TeleporterIdentifier, inserted, data.TabletType);
        terminal.crystalObject = item.gameObject;
        terminal.restoreQuickSlot = Inventory.main.quickSlots.activeSlot;
        Inventory.main.ReturnHeld(true);
        terminal.crystalObject.transform.SetParent(Inventory.main.toolSocket);
        terminal.crystalObject.transform.localPosition = Vector3.zero;
        terminal.crystalObject.transform.localRotation = item.GetTechType() == TechType.PrecursorIonCrystal
            ? Quaternion.identity : Quaternion.Euler(150f, 90f, -30f);
        terminal.crystalObject.SetActive(true);
        var body = terminal.crystalObject.GetComponent<Rigidbody>();
        if (body != null) UWE.Utils.SetIsKinematicAndUpdateInterpolation(body, true, false);
        if (terminal.cinematicController != null && Player.main != null)
        {
            terminal.cinematicController.StartCinematicMode(Player.main);
            if (calibration)
                Utils.PlayFMODAsset(terminal.useSound, terminal.transform, 20f);
        }
        else
            Finish(terminal);
    }

    private static IEnumerator ReturnTablet(PrecursorTeleporterActivationTerminal terminal, TeleporterData data, TechType tablet)
    {
        // Fetch before changing saved state; concurrent requests are rechecked on completion.
        var request = CraftData.GetPrefabForTechTypeAsync(tablet);
        yield return request;
        if (terminal == null || Inventory.main == null || Data(terminal) != data ||
            data.TabletType != tablet.ToString() || terminal.crystalObject != null) yield break;
        var prefab = request.GetResult();
        if (prefab == null) yield break;
        var obj = CraftData.InstantiateFromPrefab(prefab, tablet, customOnly: false);
        if (obj == null) yield break;
        var pickup = obj.GetComponent<Pickupable>();
        if (pickup == null || !Inventory.main.container.HasRoomFor(pickup))
        {
            UnityEngine.Object.Destroy(obj);
            yield break;
        }
        obj.SetActive(true);
        Inventory.main.Pickup(pickup);
        PlayerPatch.MyTeleManager.SetTeleporterTabletType(data.TeleporterIdentifier, "PrecursorIonCrystal", data.TabletType);
        terminal.OpenDeck();
    }

    internal static void Finish(PrecursorTeleporterActivationTerminal terminal)
    {
        if (terminal.crystalObject == null) return;
        var item = terminal.crystalObject.GetComponent<Pickupable>();
        if (item != null && item.GetTechType() != TechType.PrecursorIonCrystal)
        {
            var data = Data(terminal);
            var tablet = item.GetTechType().ToString();
            if (data != null && data.TabletType == tablet && !data.Unlocked)
                PlayerPatch.MyTeleManager.ActivateTeleporterWithTablet(data.TeleporterIdentifier, tablet);
            terminal.CloseDeck();
        }
        UnityEngine.Object.Destroy(terminal.crystalObject);
        terminal.crystalObject = null;
        if (Inventory.main != null && terminal.restoreQuickSlot != -1)
            Inventory.main.quickSlots.Select(terminal.restoreQuickSlot);
        terminal.restoreQuickSlot = -1;
    }
}

[HarmonyPatch(typeof(PrecursorTeleporterActivationTerminal), nameof(PrecursorTeleporterActivationTerminal.OpenDeck))]
public static class OpenDeckPatch
{
    [HarmonyPrefix]
    public static bool Prefix(PrecursorTeleporterActivationTerminal __instance)
    {
        if (CustomPortal.Root(__instance) == null) return true;
        if (__instance.animator != null) __instance.animator.SetBool("Open", true);
        Utils.PlayFMODAsset(__instance.openSound, __instance.transform, 20f);
        return false;
    }
}

[HarmonyPatch(typeof(PrecursorTeleporterActivationTerminal), nameof(PrecursorTeleporterActivationTerminal.CloseDeck))]
public static class CloseDeckPatch
{
    [HarmonyPrefix]
    public static bool Prefix(PrecursorTeleporterActivationTerminal __instance)
    {
        if (CustomPortal.Root(__instance) == null) return true;
        if (__instance.animator != null) __instance.animator.SetBool("Open", false);
        Utils.PlayFMODAsset(__instance.closeSound, __instance.transform, 20f);
        return false;
    }
}

[HarmonyPatch(typeof(PrecursorTeleporterActivationTerminal), nameof(PrecursorTeleporterActivationTerminal.OnProxyHandClick))]
public static class TeleporterActivationTerminalOnProxyHandClickPatch
{
    [HarmonyPrefix]
    public static bool Prefix(PrecursorTeleporterActivationTerminal __instance, GUIHand hand)
    {
        if (CustomPortal.Root(__instance) == null) return true;
        TerminalInteraction.Interact(__instance);
        return false;
    }
}

[HarmonyPatch(typeof(PrecursorTeleporterActivationTerminal), nameof(PrecursorTeleporterActivationTerminal.OnProxyHandHover))]
public static class OnProxyHandHoverInstancePatch
{
    [HarmonyPrefix]
    public static bool Prefix(PrecursorTeleporterActivationTerminal __instance, GUIHand hand)
    {
        if (CustomPortal.Root(__instance) == null) return true;
        var data = TerminalInteraction.Data(__instance);
        if (data == null || !__instance.unlocked || __instance.crystalObject != null) return false;
        string text = data.TabletType == "None" ? "Insert Ion Cube" :
            data.TabletType == "PrecursorIonCrystal" ? "Insert Calibration Tablet" : data.TabletType;
        HandReticle.main.SetText(HandReticle.TextType.Hand, text, true, GameInput.Button.LeftHand);
        HandReticle.main.SetText(HandReticle.TextType.HandSubscript, string.Empty, false, GameInput.Button.None);
        HandReticle.main.SetIcon(HandReticle.IconType.Hand, 1f);
        return false;
    }
}

[HarmonyPatch(typeof(PrecursorTeleporterActivationTerminal), nameof(PrecursorTeleporterActivationTerminal.OnPlayerCinematicModeEnd))]
public static class OnCinematicEndHandHoverInstancePatch
{
    [HarmonyPrefix]
    public static bool Prefix(PrecursorTeleporterActivationTerminal __instance)
    {
        if (CustomPortal.Root(__instance) == null) return true;
        TerminalInteraction.Finish(__instance);
        return false;
    }
}
