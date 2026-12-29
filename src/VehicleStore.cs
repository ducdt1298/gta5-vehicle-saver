using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;

namespace VehicleSaver
{
    /// <summary>Reads and writes the vehicle list as a JSON file.</summary>
    public sealed class VehicleStore
    {
        private static readonly DataContractJsonSerializer Serializer =
            new DataContractJsonSerializer(typeof(List<SavedVehicle>));

        private readonly string _path;
        private string _lastWritten;

        public VehicleStore(string path)
        {
            _path = path;
        }

        public List<SavedVehicle> Vehicles { get; private set; } = new List<SavedVehicle>();

        /// <summary>
        /// Reads the file. A damaged file is renamed and its new path returned, so the next save doesn't
        /// overwrite the old data.
        /// </summary>
        public string Load()
        {
            if (!File.Exists(_path))
            {
                return null;
            }

            try
            {
                string json = File.ReadAllText(_path, Encoding.UTF8);
                using (var stream = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                {
                    Vehicles = (List<SavedVehicle>)Serializer.ReadObject(stream) ?? new List<SavedVehicle>();
                }
                _lastWritten = json;
                return null;
            }
            catch (System.Runtime.Serialization.SerializationException)
            {
                string brokenPath = _path + "." + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".broken";
                File.Move(_path, brokenPath);
                return brokenPath;
            }
        }

        /// <summary>Writes the file if anything changed since the last write.</summary>
        public void SaveIfChanged()
        {
            string json;
            using (var stream = new MemoryStream())
            {
                Serializer.WriteObject(stream, Vehicles);
                json = Encoding.UTF8.GetString(stream.ToArray());
            }

            if (json == _lastWritten)
            {
                return;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(_path));

            // Write to a temp file first, so the old one survives if the game dies halfway through.
            string tempPath = _path + ".tmp";
            File.WriteAllText(tempPath, json, new UTF8Encoding(false));
            if (File.Exists(_path))
            {
                File.Replace(tempPath, _path, null);
            }
            else
            {
                File.Move(tempPath, _path);
            }
            _lastWritten = json;
        }
    }
}
