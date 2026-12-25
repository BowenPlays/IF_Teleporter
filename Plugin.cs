using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using System.Reflection;
using IF_Teleporter.Buildables;
using Nautilus.Handlers;
using Nautilus.Json;
using Nautilus.Options.Attributes;

namespace IF_Teleporter;

[Menu("IF Teleporter")]
public sealed class TelemetryOptions : ConfigFile
{
    [Toggle("Diagnostics")] public bool Diagnostics;
    [Toggle("Profiling")] public bool Profiling;
}

[BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
[BepInDependency("com.snmodding.nautilus")]
public class Plugin : BaseUnityPlugin
{
    private static TelemetryOptions telemetry;
    internal static bool DiagnosticsEnabled => telemetry?.Diagnostics == true;
    internal static long ProfileStart() => telemetry?.Profiling == true ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
    internal static void ProfileEnd(string operation, long started)
    {
        if (started == 0 || telemetry?.Profiling != true) return;
        double ms = (System.Diagnostics.Stopwatch.GetTimestamp() - started) * 1000d / System.Diagnostics.Stopwatch.Frequency;
        LogCustom($"[Profiling] {operation}: {ms:F3} ms");
    }

    private new static ManualLogSource Logger { get; set; }

    // Assembly reference for Harmony
    private static readonly Assembly Assembly = Assembly.GetExecutingAssembly();

    public static void LogDebug(string message)
    {
        if (DiagnosticsEnabled) LogCustom(message,LogLevel.Debug);
        //Logger?.LogDebug(message);
    }
    public static void LogFatal(string message)
    {
        LogCustom(message,LogLevel.Fatal);
        //Logger?.LogFatal(message);
    }
    public static void LogWarning(string message)
    {
        LogCustom(message,LogLevel.Warning);
        //Logger?.LogWarning(message);
    }
    public static void LogInfo(string message)
    {
        if (DiagnosticsEnabled) LogCustom(message,LogLevel.Info);
        //Logger?.LogInfo(message);
    }

    public static void LogError(string message)
    {
        WriteError(message,LogLevel.Error);
    }
    
    private void Awake()
    {
        telemetry = OptionsPanelHandler.RegisterModOptions<TelemetryOptions>();

        Logger = base.Logger;

        // Register prefabs or custom objects
        InitializePrefabs();

        // Apply Harmony patches
        Harmony.CreateAndPatchAll(Assembly, PluginInfo.PLUGIN_GUID);

        // Log initialization success
        LogCustom($"Plugin {PluginInfo.PLUGIN_GUID} v{PluginInfo.PLUGIN_VERSION} has been loaded!");
    }

    private static void WriteError(string message, LogLevel level = LogLevel.Error)
        => Logger?.Log(level, message);

    private static void LogCustom(string message, LogLevel level = LogLevel.Info)
    {
        // Use the normal BepInEx sink. Do not open/flush duplicate files.
        if ((level == LogLevel.Info || level == LogLevel.Debug || level == LogLevel.Message) &&
            !DiagnosticsEnabled && telemetry?.Profiling != true) return;
        Logger?.Log(level, message);
    }

    private void InitializePrefabs()
    {
        BuildableTeleporter1.Register();
    }
}


