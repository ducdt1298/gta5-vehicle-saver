<div align="center">

<img src="docs/icon.svg" width="96" alt="Vehicle Saver icon">

# Vehicle Saver

**Keep any car or bike you find, exactly where you parked it.**

![Game](https://img.shields.io/badge/GTA%20V-Legacy-5b8c2a)
![Mode](https://img.shields.io/badge/mode-story%20only-informational)
![ScriptHookVDotNet](https://img.shields.io/badge/ScriptHookVDotNet-3.7%2B-512BD4)
![.NET Framework](https://img.shields.io/badge/.NET%20Framework-4.8-512BD4?logo=dotnet&logoColor=white)
[![License](https://img.shields.io/badge/license-MIT-blue)](LICENSE)

[Features](#features) · [How to use](#how-to-use) · [Install](#install) · [Limits](#limits)

</div>

> [!WARNING]
> Story mode only. Using mods in GTA Online can get you banned.

## Features

- **Saves the whole vehicle.** Paint, plate, mods, wheels, neon lights, dirt and damage.
- **Stays where you left it.** Quit the game, come back, and it is still parked in the same spot.
- **Always on the map.** Every saved vehicle has its own icon.
- **Comes to you.** Call a vehicle and a driver brings it over.
- **Can't be lost.** Blown up or sunk? Call it again for free and you get a working one.
- **One list per character.** Michael, Franklin and Trevor don't share vehicles.

## How to use

| To | Do this |
|---|---|
| **Save a vehicle** | Get in, press <kbd>F10</kbd> and pick **Save current vehicle** |
| **Call one** | Press <kbd>F10</kbd>, open **Vehicle list**, pick it, then **Call vehicle** |
| **Remove one** | Press <kbd>F10</kbd>, open **Vehicle list**, pick it, then **Remove vehicle** |

The menu key is set in `scripts/VehicleSaver.ini`.

## Install

There are no prebuilt downloads yet, so you build the mod yourself.

<details open>
<summary><b>What you need</b></summary>

| Requirement | Version |
|---|---|
| **Game** | GTA V Legacy on Windows |
| **[ScriptHookV](http://www.dev-c.com/gtav/scripthookv/)** | The version that matches your game |
| **[ScriptHookVDotNet](https://github.com/scripthookvdotnet/scripthookvdotnet)** | 3.7 or later |
| **[.NET SDK](https://dotnet.microsoft.com/download)** | 8 or later, only for building |

</details>

<details open>
<summary><b>Build and copy</b></summary>

Run this in PowerShell from the repository folder. Change `$game` if yours is installed somewhere else.

```powershell
$game = 'C:\Program Files (x86)\Steam\steamapps\common\Grand Theft Auto V'
dotnet build src -c Release "-p:GameDir=$game"
Copy-Item src\bin\Release\net48\* "$game\scripts" -Include *.dll, *.ini
```

If the game is already running, press the ScriptHookVDotNet reload key (`ReloadKeyBinding` in `ScriptHookVDotNet.ini`).

When you update, drop `, *.ini` from the last command to keep your settings.

</details>

## Your data

The list is stored in `scripts/VehicleSaver/vehicles.json`. Copy that file if you want a backup. If it ever gets damaged, the mod keeps the broken file next to it instead of overwriting it.

## Limits

- Dents are not saved.
- Planes, helicopters and boats can't be saved.
- Two vehicles with the same model and the same plate count as one.

## Tests

```powershell
dotnet test tests
```

They cover saving and loading the list, and run without the game.

## Credits

The menu is built with [LemonUI](https://github.com/justalemon/LemonUI).

## License

[MIT](LICENSE)

This is a fan-made mod. It is not affiliated with or endorsed by Rockstar Games or Take-Two Interactive.
