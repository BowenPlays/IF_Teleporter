using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using System.IO;
using System.Reflection;
using System.Linq;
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

    // Custom logger instance for the plugin
    private static readonly string LogFilePath = Path.Combine(Paths.PluginPath, "IF_Teleporter/IF_Teleporter.log");
    private static readonly string ErrorLogFilePath = Path.Combine(Paths.PluginPath, "IF_Teleporter/IF_Errors.log");
    private static StreamWriter _logFileWriter;
    private static StreamWriter _logFileWriter_Errors;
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
        LogCustom(message,LogLevel.Info);
        //Logger?.LogInfo(message);
    }

    public static void LogError(string message)
    {
        WriteError(message,LogLevel.Error);
    }
    
    private void Awake()
    {
        telemetry = OptionsPanelHandler.RegisterModOptions<TelemetryOptions>();

        // Set up custom log file
        Directory.CreateDirectory(Path.GetDirectoryName(LogFilePath));
        _logFileWriter = new StreamWriter(LogFilePath, append: true) { AutoFlush = true };
        _logFileWriter_Errors = new StreamWriter(ErrorLogFilePath, append: true) { AutoFlush = true };
        
        // Suppress default logger output by redirecting logs exclusively to the custom log file
        Logger = new ManualLogSource("IF_Teleporter");
        Logger.LogEvent += HandleLogEvent;
        BepInEx.Logging.Logger.Sources.Add(Logger);

        // Register prefabs or custom objects
        InitializePrefabs();

        // Apply Harmony patches
        Harmony.CreateAndPatchAll(Assembly, PluginInfo.PLUGIN_GUID);

        // Log initialization success
        LogCustom($"Plugin {PluginInfo.PLUGIN_GUID} v{PluginInfo.PLUGIN_VERSION} has been loaded!");
    }

    private void OnDestroy()
    {
        // Remove the custom logger to avoid memory leaks
        var customLogger = BepInEx.Logging.Logger.Sources.FirstOrDefault(logger => logger.SourceName == "IF_Teleporter");
        if (customLogger != null)
        {
            customLogger.LogEvent -= HandleLogEvent;
            BepInEx.Logging.Logger.Sources.Remove(customLogger);
        }

        // Close the custom log file
        _logFileWriter?.Dispose();
        _logFileWriter_Errors?.Dispose();
    }

    private void HandleLogEvent(object sender, LogEventArgs e)
    {
        if (e.Level == LogLevel.Error || e.Level == LogLevel.Fatal)
        {
            if (_logFileWriter_Errors != null)
            {
                _logFileWriter_Errors.WriteLine($"[{e.Level}] {e.Source}: {e.Data}");
            }
        }
        else
        {
            if (_logFileWriter != null)
            {
                _logFileWriter.WriteLine($"[{e.Level}] {e.Source}: {e.Data}");
            }
        }
    }

    private static void WriteError(string message, LogLevel level = LogLevel.Error)
    {
        if (_logFileWriter_Errors != null)
        {
            _logFileWriter_Errors.WriteLine($"[{level}] {message}");
        }
    }
    
    private static void LogCustom(string message, LogLevel level = LogLevel.Info)
    {
        if (_logFileWriter != null)
        {
            _logFileWriter.WriteLine($"[{level}] {message}");
        }
    }

    private void InitializePrefabs()
    {
        BuildableTeleporter1.Register();
    }
}


