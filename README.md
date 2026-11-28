# IF Teleporter

A Subnautica mod that adds buildable alien teleporters. Connect distant locations by calibrating two or more constructed teleporters with matching coloured tablets.

## Requirements

- Subnautica (original game, not Below Zero).
- BepInEx 5 for Subnautica: https://www.nexusmods.com/subnautica/mods/1108
- Nautilus: https://github.com/SubnauticaModding/Nautilus/releases

The development build was tested with Subnautica 1.22.83031, BepInEx 5.4.23.5 and Nautilus 1.0.0-pre.57. This standalone source release requires separate build and runtime verification.

## Installation

Place IF_Teleporter.dll in `Subnautica/BepInEx/plugins/IF_Teleporter/`. Replace an older copy rather than installing both.

## Gameplay

- Unlock the teleporter blueprint through discovery of the game's alien teleporter.
- Construct a teleporter using the Habitat Builder (2 Titanium and 2 Copper Wire).
- Insert an Ion Cube, then a calibration tablet.
- Construct and calibrate another teleporter with the same tablet colour to establish a connection.
- More than two teleporters of the same colour form a circular network.
- Retrieve the calibration tablet to change the channel.

Portal and warp-screen colours follow the selected tablet. Save records use persistent object identifiers. Legacy coordinate-based records are migrated as their corresponding teleporters load. Back up existing saves before upgrading; legacy migration has not yet been tested against an original mod save.

## Build from source

Install a .NET SDK supporting C# 11 and the .NET Framework 4.7.2 targeting pack. From this repository directory run:

```powershell
dotnet build IF_Teleporter.csproj -c Release
```

The plugin is generated at `bin/Release/net472/IF_Teleporter.dll`. NuGet dependencies are restored by the project. No extracted game assets are included in this repository; the mod uses prefabs and effects from the installed game.

## Bug reports

Include the game version, BepInEx and Nautilus versions, plugin version, reproduction steps and relevant logs from `BepInEx/LogOutput.log` and `BepInEx/plugins/IF_Teleporter/`. Remove private information from logs before posting.
