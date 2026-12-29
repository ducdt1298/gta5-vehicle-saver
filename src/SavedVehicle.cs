using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace VehicleSaver
{
    /// <summary>A saved vehicle. Doesn't depend on the game, so it can be tested without it.</summary>
    [DataContract]
    public sealed class SavedVehicle
    {
        [DataMember(Order = 0)] public string Id { get; set; } = Guid.NewGuid().ToString("N");
        [DataMember(Order = 1)] public string Owner { get; set; }
        [DataMember(Order = 2)] public int ModelHash { get; set; }
        [DataMember(Order = 3)] public string Name { get; set; }
        [DataMember(Order = 4)] public string Plate { get; set; }
        [DataMember(Order = 5)] public float X { get; set; }
        [DataMember(Order = 6)] public float Y { get; set; }
        [DataMember(Order = 7)] public float Z { get; set; }
        [DataMember(Order = 8)] public float Heading { get; set; }

        /// <summary>Blown up or sunk. Only comes back when the player calls it from the menu.</summary>
        [DataMember(Order = 9)] public bool Destroyed { get; set; }

        [DataMember(Order = 10)] public VehicleLook Look { get; set; } = new VehicleLook();
        [DataMember(Order = 11)] public VehicleCondition Condition { get; set; } = new VehicleCondition();

        public bool IsBroken => Destroyed || !Condition.Driveable;
    }

    /// <summary>Paint, mods and other looks of the vehicle.</summary>
    [DataContract]
    public sealed class VehicleLook
    {
        [DataMember] public int PlateStyle { get; set; }
        [DataMember] public int PrimaryColor { get; set; }
        [DataMember] public int SecondaryColor { get; set; }
        [DataMember] public int PearlescentColor { get; set; }
        [DataMember] public int RimColor { get; set; }
        [DataMember] public int TrimColor { get; set; }
        [DataMember] public int DashboardColor { get; set; }

        /// <summary>Custom paint as ARGB. Null means one of the game's own colors.</summary>
        [DataMember] public int? CustomPrimaryColor { get; set; }
        [DataMember] public int? CustomSecondaryColor { get; set; }

        [DataMember] public int WindowTint { get; set; }
        [DataMember] public int WheelType { get; set; }
        [DataMember] public bool CustomFrontTires { get; set; }
        [DataMember] public bool CustomRearTires { get; set; }
        [DataMember] public bool CanTiresBurst { get; set; }
        [DataMember] public int TireSmokeColor { get; set; }
        [DataMember] public int NeonColor { get; set; }

        /// <summary>Neon lights in the order left, right, front, back.</summary>
        [DataMember] public List<bool> NeonLights { get; set; } = new List<bool>();

        [DataMember] public int XenonColor { get; set; }
        [DataMember] public int Livery { get; set; }
        [DataMember] public int RoofLivery { get; set; }

        /// <summary>Installed part for each mod type, -1 is stock.</summary>
        [DataMember] public Dictionary<int, int> Mods { get; set; } = new Dictionary<int, int>();

        /// <summary>Mods that are only on or off, like turbo and xenon lights.</summary>
        [DataMember] public Dictionary<int, bool> ToggleMods { get; set; } = new Dictionary<int, bool>();

        /// <summary>Removable parts of the vehicle.</summary>
        [DataMember] public Dictionary<int, bool> Extras { get; set; } = new Dictionary<int, bool>();
    }

    /// <summary>Condition of the vehicle. The defaults describe a clean, undamaged one.</summary>
    [DataContract]
    public sealed class VehicleCondition
    {
        [DataMember] public float Dirt { get; set; }
        [DataMember] public float EngineHealth { get; set; } = 1000f;
        [DataMember] public float BodyHealth { get; set; } = 1000f;
        [DataMember] public float PetrolTankHealth { get; set; } = 1000f;
        [DataMember] public bool Driveable { get; set; } = true;

        /// <summary>Burst tires. True means the tire is gone and the car runs on the rim.</summary>
        [DataMember] public Dictionary<int, bool> BurstTires { get; set; } = new Dictionary<int, bool>();
    }
}
