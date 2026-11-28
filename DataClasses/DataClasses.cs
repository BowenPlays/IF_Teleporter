using UnityEngine;

namespace IF_Teleporter.DataClasses;

public class TeleporterToggleData
{
    public string identifier;
    public bool open;
}

public class TeleporterData
{
    public Vector3 TeleportLocation { get; set; }
    public Vector3 WarpPosition { get; set; }
    public float WarpAngle { get; set; }
    public string TabletType { get; set; }
    public string TeleporterIdentifier { get; set; }
    // Missing in older saves; confirmed when the corresponding native object registers.
    public bool UsesNativeIdentifier { get; set; }
    public bool Unlocked { get; set; }
    public bool Constructed  { get; set; }
}
