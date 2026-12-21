using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace IF_Teleporter.HarmonyPatches.Patches;

[HarmonyPatch]
internal static class TeleporterEnvironmentTransitionPatch
{
    private static MethodBase TargetMethod()
    {
        var routine = AccessTools.Method(typeof(PrecursorTeleporter), "TeleportRoutine", new[] { typeof(GameObject) });
        var stateMachine = routine?.GetCustomAttribute<IteratorStateMachineAttribute>()?.StateMachineType;
        // The verified game assembly uses this generated iterator name.
        if (stateMachine == null)
            stateMachine = AccessTools.Inner(typeof(PrecursorTeleporter), "<TeleportRoutine>d__28");
        return stateMachine == null ? null : AccessTools.Method(stateMachine, "MoveNext");
    }

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original)
    {
        var code = instructions.ToList();
        var stateMachine = original.DeclaringType;
        var portal = AccessTools.Field(stateMachine, "<>4__this");
        var target = AccessTools.Field(stateMachine, "teleportObject");
        var positionSetter = AccessTools.PropertySetter(typeof(Transform), nameof(Transform.position));
        var warpPosition = AccessTools.Field(typeof(PrecursorTeleporter), "warpToPos");
        var matches = Enumerable.Range(1, code.Count - 1)
            .Where(i => code[i].Calls(positionSetter) && code[i - 1].LoadsField(warpPosition)).ToArray();

        if (portal == null || target == null || matches.Length != 1)
        {
            Plugin.LogError("Teleporter environment transition: expected relocation instruction not found uniquely.");
            return code;
        }

        int index = matches[0];
        var reset = new List<CodeInstruction>
        {
            new CodeInstruction(OpCodes.Ldarg_0),
            new CodeInstruction(OpCodes.Ldfld, portal),
            new CodeInstruction(OpCodes.Ldarg_0),
            new CodeInstruction(OpCodes.Ldfld, target),
            new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(TeleporterEnvironmentTransitionPatch), nameof(BeforeRelocation)))
        };
        reset[0].labels.AddRange(code[index].labels);
        code[index].labels.Clear();
        code.InsertRange(index, reset);
        Plugin.LogDebug("[WarpTrace] relocation hook installed at unique warpToPos setter");
        return code;
    }

    private static void BeforeRelocation(PrecursorTeleporter portal, GameObject teleportObject)
    {
        var player = Player.main;
        if (CustomPortal.Root(portal) == null) return;
        if (Plugin.DiagnosticsEnabled) Plugin.LogDebug("[WarpTrace] relocation hook entered, target=" + (teleportObject != null ? teleportObject.name : "null"));
        if (player == null || teleportObject != player.gameObject)
        {
            Plugin.LogDebug("[WarpTrace] skipped: target is not Player.main.gameObject");
            return;
        }
        WarpEnvironmentTrace.Begin(player);
        long timing = Plugin.ProfileStart();
        DetachSourceMoonpool(player);
        bool result = player.SetPrecursorOutOfWater(false);
        Plugin.ProfileEnd("Portal environment reset", timing);
        if (Plugin.DiagnosticsEnabled) Plugin.LogDebug("[WarpTrace] native reset returned " + result + "; " + WarpEnvironmentTrace.State(player));
    }
    // Teleporting bypasses the source moonpool's normal trigger-exit cleanup.
    // Release only this player's tracked moonpool, before the destination is entered.
    private static void DetachSourceMoonpool(Player player)
    {
        var trackedPlayer = AccessTools.Field(typeof(PrecursorMoonPoolTrigger), "checkPlayer");
        bool detached = false;
        foreach (var moonpool in UnityEngine.Object.FindObjectsOfType<PrecursorMoonPoolTrigger>())
        {
            if (moonpool == null || trackedPlayer.GetValue(moonpool) as Player != player) continue;
            trackedPlayer.SetValue(moonpool, null);
            detached = true;
            if (WarpEnvironmentTrace.Active) WarpEnvironmentTrace.Log("detached source moonpool " + moonpool.name + " at " + moonpool.transform.position);
        }

        if (detached)
            player.SetWaterPlane(null);
    }
}

internal static class WarpEnvironmentTrace
{
    private static Player trackedPlayer;
    private static float until;
    private static int remaining;
    internal static bool Active => Plugin.DiagnosticsEnabled && trackedPlayer != null && Time.realtimeSinceStartup <= until && remaining > 0;
    internal static void Begin(Player player)
    {
        if (!Plugin.DiagnosticsEnabled) return;
        trackedPlayer = player;
        until = Time.realtimeSinceStartup + 60f;
        remaining = 32;
        Plugin.LogDebug("[WarpTrace] before relocation: " + State(player));
    }

    internal static string State(Player player)
    {
        return player == null ? "player=null" :
            "pos=" + player.transform.position + " precursorOutOfWater=" + player.precursorOutOfWater +
            " underwater=" + player.IsUnderwater() + " canBreathe=" + player.CanBreathe();
    }

    internal static void Log(string message)
    {
        if (!Active) return;
        remaining--;
        Plugin.LogDebug("[WarpTrace] " + message);
    }
}

[HarmonyPatch(typeof(PrecursorDoorMotorModeSetter), "OnTriggerEnter")]
internal static class WarpDoorTrace
{
    private static void Prefix(out bool __state)
    {
        __state = Player.main != null && Player.main.precursorOutOfWater;
    }

    private static void Postfix(PrecursorDoorMotorModeSetter __instance, bool __state)
    {
        if (!WarpEnvironmentTrace.Active || Player.main == null || __state == Player.main.precursorOutOfWater) return;
        WarpEnvironmentTrace.Log("door trigger " + __instance.name + " at " + __instance.transform.position +
            " changed " + __state + " -> " + Player.main.precursorOutOfWater + "; " + WarpEnvironmentTrace.State(Player.main));
    }
}

[HarmonyPatch(typeof(Player), "CompleteTeleportation")]
internal static class WarpCompletionTrace
{
    private static void Prefix(Player __instance)
    {
        if (WarpEnvironmentTrace.Active)
            WarpEnvironmentTrace.Log("CompleteTeleportation before: " + WarpEnvironmentTrace.State(__instance));
    }

    private static void Postfix(Player __instance)
    {
        if (WarpEnvironmentTrace.Active)
            WarpEnvironmentTrace.Log("CompleteTeleportation after: " + WarpEnvironmentTrace.State(__instance));
    }
}
