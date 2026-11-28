using System.Collections.Generic;
using IF_Teleporter.DataClasses;

namespace IF_Teleporter.DataClasses;

using Nautilus.Json;

public class MySaveData : SaveDataCache
{
    // Define the properties you want to save
    public Dictionary<string, TeleporterData> TeleporterDictionary { get; set; } = new();
}