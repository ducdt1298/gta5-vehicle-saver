using System;
using System.IO;
using System.Windows.Forms;
using GTA;
using GTA.UI;

namespace VehicleSaver
{
    /// <summary>Entry point, created by ScriptHookVDotNet when the game starts.</summary>
    public sealed class VehicleSaverScript : Script
    {
        private const int UpdateInterval = 500;

        private readonly VehicleManager _manager;
        private readonly VehicleMenu _menu;
        private readonly Keys _menuKey;
        private int _nextUpdate;

        public VehicleSaverScript()
        {
            _menuKey = Settings.GetValue("VehicleSaver", "MenuKey", Keys.F10);

            var store = new VehicleStore(Path.Combine(BaseDirectory, "VehicleSaver", "vehicles.json"));
            string brokenFile = store.Load();
            if (brokenFile != null)
            {
                Notification.PostTicker(
                    $"The saved vehicle file is damaged. It was kept as {Path.GetFileName(brokenFile)}.", true);
            }

            _manager = new VehicleManager(store);
            _menu = new VehicleMenu(_manager);

            Tick += OnTick;
            KeyDown += OnKeyDown;
            Aborted += OnAborted;
        }

        private void OnTick(object sender, EventArgs e)
        {
            _menu.Process();
            if (Game.GameTime >= _nextUpdate)
            {
                _nextUpdate = Game.GameTime + UpdateInterval;
                _manager.Update();
            }
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == _menuKey)
            {
                _menu.Toggle();
            }
        }

        private void OnAborted(object sender, EventArgs e)
        {
            _manager.Shutdown();
        }
    }
}
