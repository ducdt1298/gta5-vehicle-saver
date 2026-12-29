using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace VehicleSaver.Tests
{
    public sealed class VehicleStoreTests : IDisposable
    {
        private readonly string _directory =
            Path.Combine(Path.GetTempPath(), "VehicleSaverTests", Guid.NewGuid().ToString("N"));

        private string FilePath => Path.Combine(_directory, "vehicles.json");

        public void Dispose()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        [Fact]
        public void Load_ReturnsEverythingThatWasSaved()
        {
            SavedVehicle expected = CreateVehicle();
            var writer = new VehicleStore(FilePath);
            writer.Vehicles.Add(expected);
            writer.SaveIfChanged();

            var reader = new VehicleStore(FilePath);
            Assert.Null(reader.Load());

            SavedVehicle actual = Assert.Single(reader.Vehicles);
            Assert.Equal(expected.Id, actual.Id);
            Assert.Equal(expected.Owner, actual.Owner);
            Assert.Equal(expected.ModelHash, actual.ModelHash);
            Assert.Equal(expected.Name, actual.Name);
            Assert.Equal(expected.Plate, actual.Plate);
            Assert.Equal(expected.X, actual.X);
            Assert.Equal(expected.Y, actual.Y);
            Assert.Equal(expected.Z, actual.Z);
            Assert.Equal(expected.Heading, actual.Heading);
            Assert.Equal(expected.Destroyed, actual.Destroyed);
            AssertSameProperties(expected.Look, actual.Look);
            AssertSameProperties(expected.Condition, actual.Condition);
        }

        [Fact]
        public void Load_KeepsVehiclesOfEachOwnerApart()
        {
            var writer = new VehicleStore(FilePath);
            writer.Vehicles.Add(new SavedVehicle { Owner = "Franklin", Plate = "AAA" });
            writer.Vehicles.Add(new SavedVehicle { Owner = "Trevor", Plate = "BBB" });
            writer.SaveIfChanged();

            var reader = new VehicleStore(FilePath);
            reader.Load();

            Assert.Equal("AAA", Assert.Single(reader.Vehicles, v => v.Owner == "Franklin").Plate);
            Assert.Equal("BBB", Assert.Single(reader.Vehicles, v => v.Owner == "Trevor").Plate);
        }

        [Fact]
        public void Load_WithoutFile_GivesEmptyList()
        {
            var store = new VehicleStore(FilePath);

            Assert.Null(store.Load());
            Assert.Empty(store.Vehicles);
        }

        [Fact]
        public void SaveIfChanged_RewritesFileAfterVehicleIsRemoved()
        {
            var store = new VehicleStore(FilePath);
            store.Vehicles.Add(CreateVehicle());
            store.SaveIfChanged();
            store.Vehicles.Clear();
            store.SaveIfChanged();

            var reader = new VehicleStore(FilePath);
            reader.Load();

            Assert.Empty(reader.Vehicles);
        }

        [Fact]
        public void SaveIfChanged_DoesNotTouchFileWhenNothingChanged()
        {
            var store = new VehicleStore(FilePath);
            store.Vehicles.Add(CreateVehicle());
            store.SaveIfChanged();
            var oldTime = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(FilePath, oldTime);

            store.SaveIfChanged();

            Assert.Equal(oldTime, File.GetLastWriteTimeUtc(FilePath));
        }

        [Theory]
        [InlineData("{ broken")]
        [InlineData("")]
        public void Load_KeepsBrokenFileInsteadOfOverwritingIt(string content)
        {
            Directory.CreateDirectory(_directory);
            File.WriteAllText(FilePath, content);

            var store = new VehicleStore(FilePath);
            string brokenPath = store.Load();
            store.Vehicles.Add(CreateVehicle());
            store.SaveIfChanged();

            Assert.Equal(content, File.ReadAllText(brokenPath));
            Assert.True(File.Exists(FilePath));
        }

        [Theory]
        [InlineData(false, true, false)]
        [InlineData(true, true, true)]
        [InlineData(false, false, true)]
        public void IsBroken_WhenDestroyedOrNotDriveable(bool destroyed, bool driveable, bool expected)
        {
            var vehicle = new SavedVehicle
            {
                Destroyed = destroyed,
                Condition = new VehicleCondition { Driveable = driveable }
            };

            Assert.Equal(expected, vehicle.IsBroken);
        }

        private static void AssertSameProperties<T>(T expected, T actual)
        {
            foreach (var property in typeof(T).GetProperties())
            {
                Assert.Equal(property.GetValue(expected), property.GetValue(actual));
            }
        }

        private static SavedVehicle CreateVehicle()
        {
            return new SavedVehicle
            {
                Owner = "Franklin",
                ModelHash = -1297672541,
                Name = "Lan's car",
                Plate = "85MQJ554",
                X = -859.0374f,
                Y = 147.7561f,
                Z = 61.76078f,
                Heading = 4.784589f,
                Destroyed = true,
                Look = new VehicleLook
                {
                    PlateStyle = 1,
                    PrimaryColor = 120,
                    SecondaryColor = 121,
                    PearlescentColor = 122,
                    RimColor = 123,
                    TrimColor = 124,
                    DashboardColor = 125,
                    CustomPrimaryColor = -65281,
                    CustomSecondaryColor = null,
                    WindowTint = 2,
                    WheelType = 7,
                    CustomFrontTires = true,
                    CustomRearTires = true,
                    CanTiresBurst = true,
                    TireSmokeColor = -1,
                    NeonColor = -16711936,
                    NeonLights = new List<bool> { true, false, true, false },
                    XenonColor = 255,
                    Livery = -1,
                    RoofLivery = 3,
                    Mods = new Dictionary<int, int> { { 0, 3 }, { 1, -1 }, { 48, 2 } },
                    ToggleMods = new Dictionary<int, bool> { { 18, true }, { 22, false } },
                    Extras = new Dictionary<int, bool> { { 1, true }, { 2, false } }
                },
                Condition = new VehicleCondition
                {
                    Dirt = 3.526881f,
                    EngineHealth = 412.5f,
                    BodyHealth = 803.25f,
                    PetrolTankHealth = 990.1f,
                    Driveable = false,
                    BurstTires = new Dictionary<int, bool> { { 0, false }, { 4, true } }
                }
            };
        }
    }
}
