using GTA;
using GTA.Math;
using GTA.Native;

namespace VehicleSaver
{
    internal enum DeliveryResult
    {
        InProgress,
        Arrived,
        Interrupted
    }

    /// <summary>A driver bringing a car to the player.</summary>
    internal sealed class Delivery
    {
        private const float DriveSpeed = 18f;
        private const float ArriveDistance = 12f;
        private const float RetargetDistance = 25f;
        private const float GiveUpDistance = 500f;
        private const int StopTimeout = 4000;
        private const int LeaveTimeout = 8000;
        private const int BrakeAction = 27;

        private enum Stage
        {
            Driving,
            Stopping,
            Leaving
        }

        private readonly Vehicle _vehicle;
        private readonly Ped _driver;
        private Stage _stage = Stage.Driving;
        private int _stageStart;
        private Vector3 _playerPositionAtTask;
        private Vector3 _target;

        public Delivery(Vehicle vehicle, Ped driver, Vector3 playerPosition)
        {
            _vehicle = vehicle;
            _driver = driver;
            _driver.BlockPermanentEvents = true;
            _driver.KeepTaskWhenMarkedAsNoLongerNeeded = true;
            Function.Call(Hash.SET_DRIVER_ABILITY, _driver, 1f);
            Function.Call(Hash.SET_DRIVER_AGGRESSIVENESS, _driver, 0f);
            DriveTo(playerPosition);
        }

        public DeliveryResult Update(Ped player)
        {
            if (!_driver.Exists() || _driver.IsDead)
            {
                ReleaseDriver();
                return DeliveryResult.Interrupted;
            }

            switch (_stage)
            {
                case Stage.Driving:
                    return UpdateDriving(player);

                case Stage.Stopping:
                    if (_vehicle.IsStopped || Elapsed > StopTimeout)
                    {
                        _driver.Task.LeaveVehicle(_vehicle, LeaveVehicleFlags.None);
                        SetStage(Stage.Leaving);
                    }
                    return DeliveryResult.InProgress;

                default:
                    if (_driver.IsInVehicle(_vehicle))
                    {
                        if (Elapsed > LeaveTimeout)
                        {
                            _driver.Task.WarpOutOfVehicle(_vehicle);
                        }
                        return DeliveryResult.InProgress;
                    }
                    ReleaseDriver();
                    return DeliveryResult.Arrived;
            }
        }

        /// <summary>Stops the delivery and removes the driver.</summary>
        public void Cancel()
        {
            if (_driver.Exists())
            {
                _driver.Delete();
            }
        }

        private DeliveryResult UpdateDriving(Ped player)
        {
            if (!_driver.IsInVehicle(_vehicle))
            {
                ReleaseDriver();
                return DeliveryResult.Interrupted;
            }

            float distanceToPlayer = _vehicle.Position.DistanceTo(player.Position);
            if (distanceToPlayer > GiveUpDistance)
            {
                Cancel();
                return DeliveryResult.Interrupted;
            }

            if (distanceToPlayer < ArriveDistance || _vehicle.Position.DistanceTo(_target) < ArriveDistance)
            {
                Function.Call(Hash.TASK_VEHICLE_TEMP_ACTION, _driver, _vehicle, BrakeAction, StopTimeout);
                SetStage(Stage.Stopping);
            }
            else if (player.Position.DistanceTo(_playerPositionAtTask) > RetargetDistance)
            {
                DriveTo(player.Position);
            }
            return DeliveryResult.InProgress;
        }

        private void DriveTo(Vector3 playerPosition)
        {
            _playerPositionAtTask = playerPosition;

            // The player may be indoors or out on the grass, so aim for the nearest road.
            Vector3 street = World.GetNextPositionOnStreet(playerPosition, false);
            _target = street == Vector3.Zero ? playerPosition : street;
            _driver.Task.DriveTo(_vehicle, _target, DriveSpeed,
                VehicleDrivingFlags.DrivingModeAvoidVehicles, ArriveDistance / 2f);
        }

        private void ReleaseDriver()
        {
            if (!_driver.Exists())
            {
                return;
            }
            _driver.BlockPermanentEvents = false;
            if (!_driver.IsDead)
            {
                Function.Call(Hash.TASK_WANDER_STANDARD, _driver, 10f, 10);
            }
            _driver.MarkAsNoLongerNeeded();
        }

        private int Elapsed => Game.GameTime - _stageStart;

        private void SetStage(Stage stage)
        {
            _stage = stage;
            _stageStart = Game.GameTime;
        }
    }
}
