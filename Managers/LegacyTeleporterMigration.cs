using System;
using System.Collections.Generic;
using System.Linq;
using IF_Teleporter.DataClasses;
using UnityEngine;

namespace IF_Teleporter.Managers;

internal static class LegacyTeleporterMigration
{
    // Match the original mod's positional tolerance, in metres.
    private const float PositionTolerance = 0.01f;

    internal static bool TryMigrate(Dictionary<string, TeleporterData> records, string nativeId,
        Vector3 location, out TeleporterData data, out string oldId)
    {
        data = null;
        oldId = null;
        if (records.ContainsKey(nativeId)) return false;

        var candidates = records.Where(entry =>
            entry.Value != null &&
            !entry.Value.UsesNativeIdentifier &&
            !string.IsNullOrEmpty(entry.Key) &&
            string.Equals(entry.Key, entry.Value.TeleporterIdentifier, StringComparison.Ordinal) &&
            Vector3.Distance(entry.Value.TeleportLocation, location) <= PositionTolerance).ToArray();

        if (candidates.Length != 1)
        {
            if (candidates.Length > 1)
                Plugin.LogWarning("Ambiguous legacy teleporter match at " + location +
                    " for native ID " + nativeId + "; preserving " + candidates.Length + " old records.");
            return false;
        }

        var candidate = candidates[0];
        data = candidate.Value;
        oldId = candidate.Key;
        records.Add(nativeId, data);
        data.TeleporterIdentifier = nativeId;
        data.UsesNativeIdentifier = true;
        records.Remove(oldId);
        Plugin.LogDebug("Migrated legacy teleporter " + oldId + " to native ID " + nativeId);
        return true;
    }
}
