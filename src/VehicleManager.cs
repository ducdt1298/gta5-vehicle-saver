using System;
using System.Collections.Generic;
using System.Linq;
using GTA;
using GTA.Math;
using GTA.Native;
using GTA.UI;

namespace VehicleSaver
{
    /// <summary>Keeps track of saved vehicles: respawns them, updates their data, places icons and handles calls.</summary>
    internal sealed class VehicleManager
    {
        private const float SpawnDistance = 200f;
        private const float DespawnDistance = 300f;
        private const float OccupiedRadius = 2.5f;
        private const int SettleTimeout = 10000;
        private const int ModelTimeout = 5000;
        private const int SaveInterval = 5000;

        private const float MinCallDistance = 80f;
        private const float MaxCallDistance = 300f;
        private const float RetryCallDistance = 50f;
        private static readonly float[] CallRadii = { 150f, 200f, 120f, 250f };

        private readonly VehicleStore _store;
        private readonly Random _random = new Random();

        // All of these are keyed by the saved vehicle's Id.
        private readonly Dictionary<string, Vehicle> _live = new Dictionary<string, Vehicle>();
        private readonly Dictionary<string, Blip> _blips = new Dictionary<string, Blip>();
        private readonly Dictionary<string, Delivery> _deliveries = new Dictionary<string, Delivery>();
        private readonly Dictionary<string, Vector3> _callPoints = new Dictionary<string, Vector3>();

        // Just spawned and frozen until the ground has loaded.
        private readonly Dictionary<string, int> _settling = new Dictionary<string, int>();

        private string _owner;
        private bool _wasInVehicle;
        private int _nextSave;

        public VehicleManager(VehicleStore store)
        {
            _store = store;
        }

        public IEnumerable<SavedVehicle> CurrentVehicles =>
            _store.Vehicles.Where(v => _owner != null && v.Owner == _owner);

        public void Update()
        {
            if (Function.Call<bool>(Hash.IS_PLAYER_SWITCH_IN_PROGRESS)
                || Game.IsCutsceneActive
                || !Screen.IsFadedIn)
            {
                return;
            }

            Ped player = Game.Player.Character;
            string owner = GetOwner(player);
            if (owner != _owner)
            {
                ReleaseAll();
                _owner = owner;
            }
            if (_owner == null)
            {
                return;
            }

            List<SavedVehicle> vehicles = CurrentVehicles.ToList();
            ClaimCurrentVehicle(player, vehicles);
            ClaimExistingVehicles(vehicles);
            foreach (SavedVehicle saved in vehicles)
            {
                UpdateVehicle(saved, player);
                UpdateBlip(saved, player);
            }

            bool inVehicle = player.IsInVehicle();
            bool justLeftVehicle = _wasInVehicle && !inVehicle;
            _wasInVehicle = inVehicle;
            if (justLeftVehicle || Game.GameTime >= _nextSave)
            {
                _store.SaveIfChanged();
                _nextSave = Game.GameTime + SaveInterval;
            }
        }

        public string SaveCurrentVehicle()
        {
            Ped player = Game.Player.Character;
            Vehicle vehicle = player.CurrentVehicle;
            if (_owner == null)
            {
                return "You can only save vehicles as Michael, Franklin or Trevor.";
            }
            if (vehicle == null)
            {
                return "Get in the vehicle you want to save.";
            }
            if (!IsRoadVehicle(vehicle))
            {
                return "Only road vehicles can be saved.";
            }
            if (IsClaimed(vehicle))
            {
                return "This vehicle is already saved.";
            }

            var saved = new SavedVehicle
            {
                Owner = _owner,
                ModelHash = vehicle.Model.Hash,
                Name = GetVehicleName(vehicle),
                X = vehicle.Position.X,
                Y = vehicle.Position.Y,
                Z = vehicle.Position.Z,
                Heading = vehicle.Heading
            };
            VehicleSnapshot.Capture(vehicle, saved);
            _store.Vehicles.Add(saved);
            Claim(saved, vehicle);
            _store.SaveIfChanged();
            return $"{Describe(saved)} saved.";
        }

        public string Remove(SavedVehicle saved)
        {
            // If the vehicle is around, leave it there and hand it back to the game as an ordinary one.
            CancelDelivery(saved);
            if (_live.TryGetValue(saved.Id, out Vehicle vehicle) && vehicle.Exists())
            {
                vehicle.IsPositionFrozen = false;
                vehicle.MarkAsNoLongerNeeded();
            }
            Forget(saved);
            DeleteBlip(saved);
            _callPoints.Remove(saved.Id);
            _store.Vehicles.Remove(saved);
            _store.SaveIfChanged();
            return $"{Describe(saved)} removed from the list.";
        }

        public string Call(SavedVehicle saved)
        {
            Ped player = Game.Player.Character;
            _live.TryGetValue(saved.Id, out Vehicle old);
            if (old != null && player.IsInVehicle(old))
            {
                return "You are already in this vehicle.";
            }
            if (!TryFindCallPoint(saved, player.Position, out Vector3 point, out float heading))
            {
                return "No road nearby for the driver to use.";
            }

            var model = new Model(saved.ModelHash);
            var driverModel = new Model(PedHash.Valet01SMY);
            if (!model.IsInCdImage || !model.Request(ModelTimeout) || !driverModel.Request(ModelTimeout))
            {
                return $"The game could not load {Describe(saved)}.";
            }

            // Create the new one before removing the old one, so nothing is lost if this fails.
            Vehicle vehicle = Vehicle.Create(model, point, heading);
            if (vehicle == null)
            {
                return $"The game could not spawn {Describe(saved)}.";
            }

            CancelDelivery(saved);
            if (old != null && old.Exists())
            {
                if (!saved.Destroyed && !_settling.ContainsKey(saved.Id))
                {
                    VehicleSnapshot.Capture(old, saved);
                }
                old.Delete();
            }
            Forget(saved);

            if (saved.IsBroken)
            {
                saved.Condition = new VehicleCondition();
                saved.Destroyed = false;
            }

            saved.X = point.X;
            saved.Y = point.Y;
            saved.Z = point.Z;
            saved.Heading = heading;
            VehicleSnapshot.Apply(vehicle, saved);
            vehicle.PlaceOnGround();
            vehicle.IsEngineRunning = true;
            Claim(saved, vehicle);
            _callPoints[saved.Id] = point;

            Ped driver = vehicle.CreatePedOnSeat(VehicleSeat.Driver, driverModel);
            model.MarkAsNoLongerNeeded();
            driverModel.MarkAsNoLongerNeeded();
            _store.SaveIfChanged();
            if (driver == null)
            {
                return $"No driver available. {Describe(saved)} is parked where the map icon is.";
            }
            _deliveries[saved.Id] = new Delivery(vehicle, driver, player.Position);
            return $"{Describe(saved)} is on its way.";
        }

        public string GetStatus(SavedVehicle saved)
        {
            if (saved.IsBroken)
            {
                return "Wrecked";
            }
            if (_deliveries.ContainsKey(saved.Id))
            {
                return "On its way";
            }
            float distance = PositionOf(saved).DistanceTo(Game.Player.Character.Position);
            return distance < 1000f ? $"{distance:0} m" : $"{distance / 1000f:0.0} km";
        }

        public static string Describe(SavedVehicle saved)
        {
            return $"{saved.Name} {saved.Plate?.Trim()}";
        }

        /// <summary>Cleans up when the script reloads. Vehicles stay where they are and get picked up again on the next run.</summary>
        public void Shutdown()
        {
            _store.SaveIfChanged();
            foreach (Delivery delivery in _deliveries.Values)
            {
                delivery.Cancel();
            }
            foreach (string id in _settling.Keys)
            {
                if (_live.TryGetValue(id, out Vehicle vehicle) && vehicle.Exists())
                {
                    vehicle.IsPositionFrozen = false;
                }
            }
            DeleteAllBlips();
        }

        private void UpdateVehicle(SavedVehicle saved, Ped player)
        {
            if (_live.TryGetValue(saved.Id, out Vehicle vehicle) && !vehicle.Exists())
            {
                // The game removed the vehicle, for example when another save was loaded.
                CancelDelivery(saved);
                Forget(saved);
                vehicle = null;
            }

            if (vehicle == null)
            {
                if (!saved.Destroyed && PositionOf(saved).DistanceTo(player.Position) < SpawnDistance)
                {
                    Spawn(saved);
                }
                return;
            }

            if (vehicle.IsConsideredDestroyed || vehicle.IsDead)
            {
                saved.Destroyed = true;
                CancelDelivery(saved);
                vehicle.IsPositionFrozen = false;
                vehicle.MarkAsNoLongerNeeded();
                Forget(saved);
                _store.SaveIfChanged();
                Notification.PostTicker($"{Describe(saved)} was wrecked. You can call it again from the menu.", false);
                return;
            }

            if (_settling.TryGetValue(saved.Id, out int deadline))
            {
                Function.Call(Hash.REQUEST_COLLISION_AT_COORD, saved.X, saved.Y, saved.Z);
                if (Function.Call<bool>(Hash.HAS_COLLISION_LOADED_AROUND_ENTITY, vehicle)
                    || Game.GameTime > deadline)
                {
                    vehicle.IsPositionFrozen = false;
                    vehicle.PlaceOnGround();
                    _settling.Remove(saved.Id);
                }
                return;
            }

            VehicleSnapshot.Capture(vehicle, saved);

            if (_deliveries.TryGetValue(saved.Id, out Delivery delivery))
            {
                DeliveryResult result = delivery.Update(player);
                if (result == DeliveryResult.InProgress)
                {
                    return;
                }
                _deliveries.Remove(saved.Id);
                Notification.PostTicker(result == DeliveryResult.Arrived
                    ? $"{Describe(saved)} has arrived."
                    : $"The driver could not deliver {Describe(saved)}. Try calling it again.", false);
            }

            if (vehicle.Position.DistanceTo(player.Position) > DespawnDistance && vehicle.Occupants.Length == 0)
            {
                vehicle.Delete();
                Forget(saved);
            }
        }

        private void Spawn(SavedVehicle saved)
        {
            var model = new Model(saved.ModelHash);
            if (!model.IsInCdImage || !model.IsVehicle)
            {
                return;
            }
            if (!model.IsLoaded)
            {
                // Don't wait here, it would make the game stutter. The next update tries again.
                model.Request();
                return;
            }

            Vector3 position = PositionOf(saved);
            if (World.GetNearbyVehicles(position, OccupiedRadius).Length > 0)
            {
                return;
            }

            Vehicle vehicle = Vehicle.Create(model, position, saved.Heading);
            model.MarkAsNoLongerNeeded();
            if (vehicle == null)
            {
                return;
            }
            vehicle.IsPositionFrozen = true;
            VehicleSnapshot.Apply(vehicle, saved);
            Claim(saved, vehicle);
            _settling[saved.Id] = Game.GameTime + SettleTimeout;
        }

        /// <summary>
        /// If the player is in an identical vehicle the game created, for example after switching characters,
        /// treat that one as the saved vehicle and drop the duplicate.
        /// </summary>
        private void ClaimCurrentVehicle(Ped player, List<SavedVehicle> vehicles)
        {
            Vehicle current = player.CurrentVehicle;
            if (current == null || IsClaimed(current))
            {
                return;
            }
            SavedVehicle saved = vehicles.FirstOrDefault(v => IsSameVehicle(v, current));
            if (saved == null)
            {
                return;
            }

            CancelDelivery(saved);
            if (_live.TryGetValue(saved.Id, out Vehicle duplicate) && duplicate.Exists())
            {
                duplicate.Delete();
            }
            Forget(saved);
            saved.Destroyed = false;
            Claim(saved, current);
        }

        /// <summary>Picks up saved vehicles that already exist in the world, so no second copy is spawned.</summary>
        private void ClaimExistingVehicles(List<SavedVehicle> vehicles)
        {
            List<SavedVehicle> missing =
                vehicles.Where(v => !v.Destroyed && !_live.ContainsKey(v.Id)).ToList();
            if (missing.Count == 0)
            {
                return;
            }

            Model[] models = missing.Select(v => new Model(v.ModelHash)).Distinct().ToArray();
            List<Vehicle> candidates = World.GetAllVehicles(models)
                .Where(v => !v.IsDead && !IsClaimed(v))
                .ToList();
            foreach (SavedVehicle saved in missing)
            {
                Vehicle match = candidates.FirstOrDefault(v => IsSameVehicle(saved, v));
                if (match != null)
                {
                    candidates.Remove(match);
                    Claim(saved, match);
                }
            }
        }

        private bool TryFindCallPoint(SavedVehicle saved, Vector3 playerPosition, out Vector3 point, out float heading)
        {
            bool isRetry = _deliveries.ContainsKey(saved.Id);
            double startAngle = _random.NextDouble() * Math.PI * 2;
            Vector3 visiblePoint = Vector3.Zero;
            float visibleHeading = 0f;

            foreach (float radius in CallRadii)
            {
                for (int i = 0; i < 12; i++)
                {
                    double angle = startAngle + i * Math.PI / 6;
                    Vector3 probe = playerPosition
                                    + new Vector3((float)Math.Cos(angle), (float)Math.Sin(angle), 0f) * radius;
                    point = World.GetNextPositionOnStreetWithHeading(probe, out heading, true);
                    float distance = point.DistanceTo(playerPosition);
                    if (point == Vector3.Zero || distance < MinCallDistance || distance > MaxCallDistance)
                    {
                        continue;
                    }
                    if (isRetry
                        && _callPoints.TryGetValue(saved.Id, out Vector3 previous)
                        && point.DistanceTo(previous) < RetryCallDistance)
                    {
                        continue;
                    }
                    if (!Screen.IsSphereVisible(point, 3f))
                    {
                        return true;
                    }
                    if (visiblePoint == Vector3.Zero)
                    {
                        visiblePoint = point;
                        visibleHeading = heading;
                    }
                }
            }

            // Where roads are scarce, like along the coast, the only one left may be in plain sight.
            point = visiblePoint;
            heading = visibleHeading;
            return point != Vector3.Zero;
        }

        private void UpdateBlip(SavedVehicle saved, Ped player)
        {
            bool isDriving = _live.TryGetValue(saved.Id, out Vehicle vehicle) && player.IsInVehicle(vehicle);
            if (saved.Destroyed || isDriving)
            {
                DeleteBlip(saved);
                return;
            }

            if (!_blips.TryGetValue(saved.Id, out Blip blip) || !blip.Exists())
            {
                blip = Blip.Create(PositionOf(saved));
                var model = new Model(saved.ModelHash);
                blip.Sprite = model.IsBike || model.IsBicycle
                    ? BlipSprite.PersonalVehicleBike
                    : BlipSprite.PersonalVehicleCar;
                blip.IsShortRange = true;
                blip.Name = Describe(saved);
                _blips[saved.Id] = blip;
            }
            blip.Position = PositionOf(saved);
        }

        private void ReleaseAll()
        {
            foreach (Delivery delivery in _deliveries.Values)
            {
                delivery.Cancel();
            }
            foreach (Vehicle vehicle in _live.Values.Where(v => v.Exists()))
            {
                if (vehicle.Occupants.Length == 0)
                {
                    vehicle.Delete();
                }
                else
                {
                    // The other character may be sitting in their own vehicle.
                    vehicle.IsPositionFrozen = false;
                    vehicle.MarkAsNoLongerNeeded();
                }
            }
            _deliveries.Clear();
            _live.Clear();
            _settling.Clear();
            _callPoints.Clear();
            DeleteAllBlips();
            _store.SaveIfChanged();
        }

        private void Claim(SavedVehicle saved, Vehicle vehicle)
        {
            vehicle.IsPersistent = true;
            Function.Call(Hash.SET_VEHICLE_HAS_BEEN_OWNED_BY_PLAYER, vehicle, true);
            _live[saved.Id] = vehicle;
        }

        private void Forget(SavedVehicle saved)
        {
            _live.Remove(saved.Id);
            _settling.Remove(saved.Id);
        }

        private void CancelDelivery(SavedVehicle saved)
        {
            if (_deliveries.TryGetValue(saved.Id, out Delivery delivery))
            {
                delivery.Cancel();
                _deliveries.Remove(saved.Id);
            }
        }

        private void DeleteBlip(SavedVehicle saved)
        {
            if (_blips.TryGetValue(saved.Id, out Blip blip))
            {
                if (blip.Exists())
                {
                    blip.Delete();
                }
                _blips.Remove(saved.Id);
            }
        }

        private void DeleteAllBlips()
        {
            foreach (Blip blip in _blips.Values.Where(b => b.Exists()))
            {
                blip.Delete();
            }
            _blips.Clear();
        }

        private bool IsClaimed(Vehicle vehicle)
        {
            return _live.Values.Any(v => v.Handle == vehicle.Handle);
        }

        private static bool IsSameVehicle(SavedVehicle saved, Vehicle vehicle)
        {
            return vehicle.Model.Hash == saved.ModelHash
                   && vehicle.Mods.LicensePlate?.Trim() == saved.Plate?.Trim();
        }

        private static bool IsRoadVehicle(Vehicle vehicle)
        {
            switch (vehicle.Type)
            {
                case VehicleType.Automobile:
                case VehicleType.QuadBike:
                case VehicleType.SubmarineCar:
                case VehicleType.AmphibiousAutomobile:
                case VehicleType.AmphibiousQuadBike:
                case VehicleType.Motorcycle:
                case VehicleType.Bicycle:
                    return true;
                default:
                    return false;
            }
        }

        private static string GetOwner(Ped player)
        {
            switch ((PedHash)player.Model.Hash)
            {
                case PedHash.Michael: return "Michael";
                case PedHash.Franklin: return "Franklin";
                case PedHash.Trevor: return "Trevor";
                default: return null;
            }
        }

        private static string GetVehicleName(Vehicle vehicle)
        {
            string name = vehicle.LocalizedName;
            return string.IsNullOrEmpty(name) || name == "NULL" ? vehicle.DisplayName : name;
        }

        private static Vector3 PositionOf(SavedVehicle saved)
        {
            return new Vector3(saved.X, saved.Y, saved.Z);
        }
    }
}
