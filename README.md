# Vehicle Saver

A GTA 5 (Legacy) story mode mod that lets you keep any car or bike you find.

Do not use it in GTA Online, you can get banned.

## Features

- Saves the vehicle you are in, with its paint, plate, mods, dirt and damage.
- Your vehicles stay where you parked them, even after you restart the game.
- Every saved vehicle has an icon on the map.
- Call a vehicle and a driver brings it to you.
- Wrecked or sunk vehicles can be called back for free.
- Michael, Franklin and Trevor each have their own list.

## How to use

1. Get in a vehicle, press **F10** and pick "Save current vehicle".
2. To call or remove one, press **F10**, open "Vehicle list" and pick it.

You can change the menu key in `scripts/VehicleSaver.ini`.

## Install

You need [ScriptHookV](http://www.dev-c.com/gtav/scripthookv/), [ScriptHookVDotNet](https://github.com/scripthookvdotnet/scripthookvdotnet) 3.7 or later, and the .NET SDK 8 or later to build the mod.

1. Set `$game` to your game folder and build:

   ```powershell
   $game = 'C:\Program Files (x86)\Steam\steamapps\common\Grand Theft Auto V'
   dotnet build src -c Release "-p:GameDir=$game"
   ```

2. Copy the files into the `scripts` folder. When updating, leave out `VehicleSaver.ini` to keep your settings.

   ```powershell
   Copy-Item src\bin\Release\net48\VehicleSaver.dll, src\bin\Release\net48\LemonUI.SHVDN3.dll, src\bin\Release\net48\VehicleSaver.ini "$game\scripts"
   ```

## Your data

The list is stored in `scripts/VehicleSaver/vehicles.json`. Copy that file if you want a backup.

## Limits

- Dents are not saved.
- Planes, helicopters and boats can't be saved.
- Two vehicles with the same model and the same plate count as one.

## Tests

```powershell
dotnet test tests
```

The tests cover saving and loading the list, and don't need the game.

## Credits

The menu uses [LemonUI](https://github.com/justalemon/LemonUI).
