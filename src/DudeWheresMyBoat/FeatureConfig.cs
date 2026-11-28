using BepInEx.Configuration;
using UnityEngine;

namespace DudeWheresMyBoat
{
    public partial class DudeWheresMyBoatPlugin
    {
        private ConfigEntry<bool> customIcons = null!, showMapToggle = null!;
        private ConfigEntry<ColorPreset> preset = null!;
        private ConfigEntry<string> customColor = null!, mapToggleLabel = null!;
        private ConfigEntry<Vector2> mapToggleOffset = null!;
        private bool dirty = true;

        // Configuration Manager discovers these optional attributes by field name; it is not a required dependency.
        private sealed class SettingAttributes
        {
            public int Order;
            public string DispName = "";
            public bool Browsable = true;
        }

        private ConfigEntry<T> Setting<T>(string section, string key, T value, string description, int order, string name)
        {
            return Config.Bind(section, key, value, new ConfigDescription(description, null, new SettingAttributes { Order = order, DispName = name }));
        }

        private T ConsumeLegacy<T>(string section, string key, T fallback)
        {
            var definition = new ConfigDefinition(section, key);
            var entry = Config.Bind(section, key, fallback, new ConfigDescription("Migrated setting.", null, new SettingAttributes { Browsable = false }));
            T value = entry.Value;
            Config.Remove(definition);
            return value;
        }

        private void ConfigureSettings()
        {
            bool autoSave = Config.SaveOnConfigSet;
            Config.SaveOnConfigSet = false;
            try
            {
                _Enabled = Setting("1 - General", "Enabled", true, "Show all tracked vehicles. Also controlled by the map checkbox.", 100, "Enabled");
                _TrackShips = Setting("1 - General", "TrackShips", true, "Track boats, including drakkars and Harpoon Longboats.", 90, "Track ships");
                _TrackCarts = Setting("1 - General", "TrackCarts", true, "Track carts.", 80, "Track carts");
                bool siege = ConsumeLegacy("2 - Tracking", "TrackSiegeEngines", true);
                _TrackSiegeEngines = Setting("1 - General", "TrackSiegeEngines", siege, "Track battering rams and catapults.", 70, "Track siege engines");
                _UpdateInterval = Config.Bind("1 - General", "UpdateInterval", 3f, new ConfigDescription("Seconds between vehicle-list refreshes. Moving pin positions update every frame.", new AcceptableValueRange<float>(.25f, 60f), new SettingAttributes { Order = 60, DispName = "Update interval" }));

                customIcons = Setting("2 - Icons", "UseCustomIcons", ConsumeLegacy("1 - Icons", "UseCustomIcons", true), "Use the included simplified icons. Turn off for native artwork.", 100, "Use custom icons");
                preset = Setting("2 - Icons", "ColorPreset", ConsumeLegacy("1 - Icons", "ColorPreset", ColorPreset.White), "Choose a preset, or Custom to use the hex color below. White preserves the artwork.", 90, "Color preset");
                customColor = Setting("2 - Icons", "CustomColor", ConsumeLegacy("1 - Icons", "CustomColor", "#FFFFFF"), "Used with the Custom preset. Enter #RRGGBB or #RRGGBBAA (including opacity).", 80, "Custom hex color");

                showMapToggle = Setting("3 - Map toggle", "ShowMapToggle", true, "Show one checkbox on the large map for all tracked items.", 100, "Show map toggle");
                mapToggleLabel = Setting("3 - Map toggle", "MapToggleLabel", "Dude, where's my boat?", "Text displayed beside the map checkbox.", 90, "Map toggle text");
                mapToggleOffset = Setting("3 - Map toggle", "MapToggleOffset", Vector2.zero, "Optional offset from the automatic position above the existing map controls. X moves right; Y moves up.", 80, "Map toggle offset");

                int order = 100;
                foreach (var vehicle in vehicles)
                {
                    string oldSection = "3 - " + vehicle.Label;
                    string color = ConsumeLegacy(oldSection, "ColorOverride", "");
                    ConsumeLegacy(oldSection, "IconFile", ""); // Drop obsolete file paths from the generated config, too.
                    vehicle.Override = Setting("4 - Color overrides", vehicle.File.Replace("-", "") + "Color", color, "Optional #RRGGBB or #RRGGBBAA. Leave blank to use the global color.", order--, vehicle.Label);
                }
            }
            finally { Config.SaveOnConfigSet = autoSave; }
            Config.Save();
            Config.SettingChanged += OnSettingChanged;
        }

        private void OnSettingChanged(object sender, SettingChangedEventArgs args)
        {
            dirty = true;
            refreshRequested = true;
        }
    }
}
