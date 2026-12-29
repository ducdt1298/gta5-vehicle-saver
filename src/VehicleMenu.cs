using System;
using System.Linq;
using GTA.UI;
using LemonUI;
using LemonUI.Menus;

namespace VehicleSaver
{
    /// <summary>In-game menu to save, list, call and remove vehicles.</summary>
    internal sealed class VehicleMenu
    {
        private const string Banner = "Vehicle Saver";

        private readonly VehicleManager _manager;
        private readonly ObjectPool _pool = new ObjectPool();
        private readonly NativeMenu _main = new NativeMenu(Banner, "Saved vehicles");
        private readonly NativeMenu _list = new NativeMenu(Banner, "Vehicle list");
        private readonly NativeMenu _detail = new NativeMenu(Banner, "Vehicle");
        private SavedVehicle _selected;

        public VehicleMenu(VehicleManager manager)
        {
            _manager = manager;

            AddItem(_main, "Save current vehicle", "Save the vehicle you are in.",
                () => Notify(_manager.SaveCurrentVehicle()));
            AddItem(_main, "Vehicle list", "View, call or remove vehicles of the current character.", OpenList);

            AddItem(_detail, "Call vehicle",
                "A driver brings it to you. A wrecked vehicle is replaced with a working one.", CallSelected);
            AddItem(_detail, "Remove vehicle", "Take this vehicle off the list.", RemoveSelected);

            _list.NoItemsText = "This character has no saved vehicles.";
            _list.Parent = _main;
            _detail.Parent = _list;

            foreach (NativeMenu menu in new[] { _main, _list, _detail })
            {
                menu.MouseBehavior = MenuMouseBehavior.Disabled;
                _pool.Add(menu);
            }
        }

        public void Process()
        {
            _pool.Process();
        }

        public void Toggle()
        {
            if (_pool.AreAnyVisible)
            {
                _pool.HideAll();
            }
            else
            {
                _main.Visible = true;
            }
        }

        private void OpenList()
        {
            _list.Clear();
            foreach (SavedVehicle saved in _manager.CurrentVehicles.ToList())
            {
                NativeItem item = AddItem(_list, VehicleManager.Describe(saved), "", () => OpenDetail(saved));
                item.AltTitle = _manager.GetStatus(saved);
            }
            Show(_list);
        }

        private void OpenDetail(SavedVehicle saved)
        {
            _selected = saved;
            _detail.Name = VehicleManager.Describe(saved);
            _detail.SelectedIndex = 0;
            Show(_detail);
        }

        private void CallSelected()
        {
            _pool.HideAll();
            Notify(_manager.Call(_selected));
        }

        private void RemoveSelected()
        {
            Notify(_manager.Remove(_selected));
            OpenList();
        }

        private void Show(NativeMenu menu)
        {
            _pool.HideAll();
            menu.Visible = true;
        }

        private static NativeItem AddItem(NativeMenu menu, string title, string description, Action onActivated)
        {
            var item = new NativeItem(title, description);
            item.Activated += (sender, args) => onActivated();
            menu.Add(item);
            return item;
        }

        private static void Notify(string message)
        {
            Notification.PostTicker(message, false);
        }
    }
}
