using System;
using System.Linq;
using IF_Teleporter.DataClasses;
using Newtonsoft.Json;
using UnityEngine;

namespace IF_Teleporter.Managers;

public class TeleManager
{
    private readonly MySaveData _saveData;
    public TeleManager(MySaveData saveData) => _saveData = saveData;

    public static bool IsChannel(string type) =>
        type is "PrecursorKey_Purple" or "PrecursorKey_Blue" or "PrecursorKey_Red" or "PrecursorKey_Orange" or "PrecursorKey_White";

    private TeleporterData[] Channel(string type) => _saveData.TeleporterDictionary.Values
        .Where(d => d != null && d.Constructed && d.Unlocked && d.TabletType == type && IsChannel(type))
        .OrderBy(d => d.TeleporterIdentifier, StringComparer.Ordinal).ToArray();

    public void RegisterTeleporter(string id, Vector3 location, Vector3 warpPosition, float warpAngle, string tabletType, bool constructed)
    {
        if (string.IsNullOrEmpty(id)) return;
        if (!_saveData.TeleporterDictionary.TryGetValue(id, out var data))
        {
            if (LegacyTeleporterMigration.TryMigrate(_saveData.TeleporterDictionary, id, location,
                    out data, out var oldId))
                SetActive(oldId, false);
            else
            {
                data = new TeleporterData { TeleporterIdentifier = id, TabletType = tabletType };
                _saveData.TeleporterDictionary.Add(id, data);
            }
        }
        data.UsesNativeIdentifier = true;
        data.TeleportLocation = location;
        data.WarpPosition = warpPosition;
        data.WarpAngle = warpAngle;
        data.Constructed = constructed;
        RefreshTeleporterByID(id);
    }

    private static void SetActive(string id, bool open)
    {
        if (string.IsNullOrEmpty(id) || TeleporterManager.main == null) return;
        if (TeleporterManager.GetTeleporterActive(id) == open) return;
        TeleporterManager.ActivateTeleporter(JsonConvert.SerializeObject(new TeleporterToggleData
        {
            identifier = id, open = open
        }));
    }

    public void RefreshLinkedTeleporters(string type)
    {
        if (!IsChannel(type)) return;
        var channel = Channel(type);
        var open = channel.Length >= 2;
        foreach (var data in _saveData.TeleporterDictionary.Values.Where(d => d != null && d.TabletType == type).ToArray())
            SetActive(data.TeleporterIdentifier, open && data.Constructed && data.Unlocked);
    }

    public void RefreshTeleporterByID(string id)
    {
        var data = GetTeleporterData(id);
        if (data == null) return;
        if (!data.Constructed || !data.Unlocked || !IsChannel(data.TabletType)) SetActive(id, false);
        RefreshLinkedTeleporters(data.TabletType);
    }

    public TeleporterData GetArchLinkTarget(string tabletType) => Channel(tabletType).FirstOrDefault();

    public TeleporterData GetMatchingTeleporterData(string id, string tabletType)
    {
        var channel = Channel(tabletType);
        if (channel.Length < 2) return null;
        int index = Array.FindIndex(channel, d => d.TeleporterIdentifier == id);
        return index < 0 ? null : channel[(index + 1) % channel.Length];
    }

    public void UnregisterTeleporter(string id)
    {
        var data = GetTeleporterData(id);
        if (data == null) return;
        _saveData.TeleporterDictionary.Remove(id);
        SetActive(id, false);
        RefreshLinkedTeleporters(data.TabletType);
    }

    public bool TeleporterExists(string id) => GetTeleporterData(id) != null;

    public TeleporterData GetTeleporterData(string id) =>
        !string.IsNullOrEmpty(id) && _saveData.TeleporterDictionary.TryGetValue(id, out var data) ? data : null;

    public void ActivateTeleporterWithTablet(string id, string tabletType)
    {
        if (!IsChannel(tabletType)) return;
        var data = GetTeleporterData(id);
        if (data == null || !data.Constructed) return;
        var old = data.TabletType;
        data.TabletType = tabletType;
        data.Unlocked = true;
        RefreshLinkedTeleporters(old);
        RefreshTeleporterByID(id);
    }

    public void ReserveCalibrationTablet(string id, string tabletType)
    {
        var data = GetTeleporterData(id);
        if (data == null || !data.Constructed || data.TabletType != "PrecursorIonCrystal" || !IsChannel(tabletType))
            return;
        data.TabletType = tabletType;
        data.Unlocked = false;
        RefreshTeleporterByID(id);
    }

    public void SetTeleporterTabletType(string id, string tabletType, string oldTabletType)
    {
        var data = GetTeleporterData(id);
        if (data == null) return;
        var old = data.TabletType;
        data.TabletType = tabletType;
        data.Unlocked = IsChannel(tabletType);
        RefreshLinkedTeleporters(old);
        RefreshTeleporterByID(id);
    }

    public void SetTeleporterUnlocked(string id, bool unlocked)
    {
        var data = GetTeleporterData(id);
        if (data == null) return;
        data.Unlocked = unlocked;
        RefreshTeleporterByID(id);
    }

    public void SetTeleporterConstructed(string id, bool constructed)
    {
        var data = GetTeleporterData(id);
        if (data == null) return;
        data.Constructed = constructed;
        RefreshTeleporterByID(id);
    }
}
