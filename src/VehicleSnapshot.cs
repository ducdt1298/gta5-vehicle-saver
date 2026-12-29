using System;
using System.Collections.Generic;
using System.Drawing;
using GTA;
using GTA.Native;

namespace VehicleSaver
{
    /// <summary>Copies the state of a vehicle in the game to saved data and back.</summary>
    internal static class VehicleSnapshot
    {
        private const int ModTypeCount = 49;
        private const int FirstToggleMod = 17;
        private const int LastToggleMod = 22;
        private const int FrontWheelMod = 23;
        private const int RearWheelMod = 24;
        private const int MaxExtraId = 14;

        private static readonly VehicleNeonLight[] NeonLights =
        {
            VehicleNeonLight.Left, VehicleNeonLight.Right, VehicleNeonLight.Front, VehicleNeonLight.Back
        };

        // Wheel indexes the game uses in its tire functions.
        private static readonly int[] TireIndexes = { 0, 1, 2, 3, 4, 5, 45, 47 };

        public static void Capture(Vehicle vehicle, SavedVehicle saved)
        {
            saved.Plate = vehicle.Mods.LicensePlate;
            saved.Look = CaptureLook(vehicle);
            saved.Condition = CaptureCondition(vehicle);

            // Skip this while the vehicle is in the air, it can't be parked there.
            if (vehicle.IsOnAllWheels || vehicle.IsStopped)
            {
                saved.X = vehicle.Position.X;
                saved.Y = vehicle.Position.Y;
                saved.Z = vehicle.Position.Z;
                saved.Heading = vehicle.Heading;
            }
        }

        public static void Apply(Vehicle vehicle, SavedVehicle saved)
        {
            ApplyLook(vehicle, saved.Look);
            vehicle.Mods.LicensePlate = saved.Plate;

            // Do this last, toggling extras can make the game repair the vehicle.
            ApplyCondition(vehicle, saved.Condition);
        }

        private static VehicleLook CaptureLook(Vehicle vehicle)
        {
            VehicleModCollection mods = vehicle.Mods;
            var look = new VehicleLook
            {
                PlateStyle = (int)mods.LicensePlateStyle,
                PrimaryColor = (int)mods.PrimaryColor,
                SecondaryColor = (int)mods.SecondaryColor,
                PearlescentColor = (int)mods.PearlescentColor,
                RimColor = (int)mods.RimColor,
                TrimColor = (int)mods.TrimColor,
                DashboardColor = (int)mods.DashboardColor,
                WindowTint = (int)mods.WindowTint,
                WheelType = (int)mods.WheelType,
                CustomFrontTires = Function.Call<bool>(Hash.GET_VEHICLE_MOD_VARIATION, vehicle, FrontWheelMod),
                CustomRearTires = Function.Call<bool>(Hash.GET_VEHICLE_MOD_VARIATION, vehicle, RearWheelMod),
                CanTiresBurst = vehicle.CanTiresBurst,
                TireSmokeColor = mods.TireSmokeColor.ToArgb(),
                NeonColor = mods.NeonLightsColor.ToArgb(),
                XenonColor = Function.Call<int>(Hash.GET_VEHICLE_XENON_LIGHT_COLOR_INDEX, vehicle),
                Livery = Function.Call<int>(Hash.GET_VEHICLE_LIVERY, vehicle),
                RoofLivery = Function.Call<int>(Hash.GET_VEHICLE_LIVERY2, vehicle)
            };

            if (mods.IsPrimaryColorCustom)
            {
                look.CustomPrimaryColor = mods.CustomPrimaryColor.ToArgb();
            }
            if (mods.IsSecondaryColorCustom)
            {
                look.CustomSecondaryColor = mods.CustomSecondaryColor.ToArgb();
            }

            foreach (VehicleNeonLight light in NeonLights)
            {
                look.NeonLights.Add(mods.IsNeonLightsOn(light));
            }

            for (int type = 0; type < ModTypeCount; type++)
            {
                if (IsToggleMod(type))
                {
                    look.ToggleMods[type] = Function.Call<bool>(Hash.IS_TOGGLE_MOD_ON, vehicle, type);
                }
                else
                {
                    look.Mods[type] = Function.Call<int>(Hash.GET_VEHICLE_MOD, vehicle, type);
                }
            }

            for (int extra = 1; extra <= MaxExtraId; extra++)
            {
                if (Function.Call<bool>(Hash.DOES_EXTRA_EXIST, vehicle, extra))
                {
                    look.Extras[extra] = Function.Call<bool>(Hash.IS_VEHICLE_EXTRA_TURNED_ON, vehicle, extra);
                }
            }

            return look;
        }

        private static void ApplyLook(Vehicle vehicle, VehicleLook look)
        {
            VehicleModCollection mods = vehicle.Mods;
            mods.InstallModKit();

            // Set the wheel type first, wheel indexes depend on it.
            mods.WheelType = (VehicleWheelType)look.WheelType;

            foreach (KeyValuePair<int, int> mod in look.Mods)
            {
                if (mod.Value < 0)
                {
                    Function.Call(Hash.REMOVE_VEHICLE_MOD, vehicle, mod.Key);
                    continue;
                }
                bool customTires = (mod.Key == FrontWheelMod && look.CustomFrontTires)
                                   || (mod.Key == RearWheelMod && look.CustomRearTires);
                Function.Call(Hash.SET_VEHICLE_MOD, vehicle, mod.Key, mod.Value, customTires);
            }
            foreach (KeyValuePair<int, bool> mod in look.ToggleMods)
            {
                Function.Call(Hash.TOGGLE_VEHICLE_MOD, vehicle, mod.Key, mod.Value);
            }

            mods.ClearCustomPrimaryColor();
            mods.ClearCustomSecondaryColor();
            mods.PrimaryColor = (VehicleColor)look.PrimaryColor;
            mods.SecondaryColor = (VehicleColor)look.SecondaryColor;
            if (look.CustomPrimaryColor.HasValue)
            {
                mods.CustomPrimaryColor = Color.FromArgb(look.CustomPrimaryColor.Value);
            }
            if (look.CustomSecondaryColor.HasValue)
            {
                mods.CustomSecondaryColor = Color.FromArgb(look.CustomSecondaryColor.Value);
            }
            mods.PearlescentColor = (VehicleColor)look.PearlescentColor;
            mods.RimColor = (VehicleColor)look.RimColor;
            mods.TrimColor = (VehicleColor)look.TrimColor;
            mods.DashboardColor = (VehicleColor)look.DashboardColor;

            mods.WindowTint = (VehicleWindowTint)look.WindowTint;
            mods.LicensePlateStyle = (LicensePlateStyle)look.PlateStyle;
            mods.TireSmokeColor = Color.FromArgb(look.TireSmokeColor);
            mods.NeonLightsColor = Color.FromArgb(look.NeonColor);
            for (int i = 0; i < NeonLights.Length && i < look.NeonLights.Count; i++)
            {
                mods.SetNeonLightsOn(NeonLights[i], look.NeonLights[i]);
            }
            Function.Call(Hash.SET_VEHICLE_XENON_LIGHT_COLOR_INDEX, vehicle, look.XenonColor);

            if (look.Livery >= 0)
            {
                Function.Call(Hash.SET_VEHICLE_LIVERY, vehicle, look.Livery);
            }
            if (look.RoofLivery >= 0)
            {
                Function.Call(Hash.SET_VEHICLE_LIVERY2, vehicle, look.RoofLivery);
            }

            foreach (KeyValuePair<int, bool> extra in look.Extras)
            {
                // The last argument means "disable", hence the inversion.
                Function.Call(Hash.SET_VEHICLE_EXTRA, vehicle, extra.Key, !extra.Value);
            }

            vehicle.CanTiresBurst = look.CanTiresBurst;
        }

        private static VehicleCondition CaptureCondition(Vehicle vehicle)
        {
            var condition = new VehicleCondition
            {
                Dirt = vehicle.DirtLevel,
                EngineHealth = vehicle.EngineHealth,
                BodyHealth = vehicle.BodyHealth,
                PetrolTankHealth = vehicle.PetrolTankHealth,
                Driveable = vehicle.IsDriveable
            };

            foreach (int tire in TireIndexes)
            {
                if (Function.Call<bool>(Hash.IS_VEHICLE_TYRE_BURST, vehicle, tire, false))
                {
                    condition.BurstTires[tire] =
                        Function.Call<bool>(Hash.IS_VEHICLE_TYRE_BURST, vehicle, tire, true);
                }
            }

            return condition;
        }

        private static void ApplyCondition(Vehicle vehicle, VehicleCondition condition)
        {
            vehicle.DirtLevel = condition.Dirt;
            vehicle.BodyHealth = condition.BodyHealth;

            // With engine or fuel tank below 0 the vehicle catches fire and blows up right after it spawns.
            vehicle.EngineHealth = Math.Max(condition.EngineHealth, 1f);
            vehicle.PetrolTankHealth = Math.Max(condition.PetrolTankHealth, 1f);

            foreach (KeyValuePair<int, bool> tire in condition.BurstTires)
            {
                Function.Call(Hash.SET_VEHICLE_TYRE_BURST, vehicle, tire.Key, tire.Value, 1000f);
            }
        }

        private static bool IsToggleMod(int type)
        {
            return type >= FirstToggleMod && type <= LastToggleMod;
        }
    }
}
