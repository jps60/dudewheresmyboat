using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace DudeWheresMyBoat
{
    public partial class DudeWheresMyBoatPlugin
    {
        private static DudeWheresMyBoatPlugin instance = null!;
        private Harmony harmony = null!;
        private bool ready;
        private Sprite? shipIcon, cartIcon;
        private readonly MapToggle mapToggle = new MapToggle();
        private readonly Dictionary<Minimap.PinData, Appearance> appearances = new Dictionary<Minimap.PinData, Appearance>();
        private readonly Dictionary<string, Sprite> loadedIcons = new Dictionary<string, Sprite>();
        private readonly List<UnityEngine.Object> artObjects = new List<UnityEngine.Object>();

        private static readonly Vehicle[] vehicles = {
            new Vehicle("Raft", "Raft", "raft"), new Vehicle("Karve", "Karve", "karve"),
            new Vehicle("VikingShip", "Longship", "longship"), new Vehicle("VikingShip_Ashlands", "Drakkar", "drakkar"),
            new Vehicle("piece_harpoonlongboat", "Harpoon Longboat", "harpoon-longboat"), new Vehicle("Cart", "Cart", "cart"),
            new Vehicle("BatteringRam", "Battering Ram", "battering-ram", true), new Vehicle("Catapult", "Catapult", "catapult", true)
        };

        private sealed class Vehicle
        {
            internal readonly string Prefab, Label, File;
            internal readonly int Hash;
            internal readonly bool Siege;
            internal ConfigEntry<string> Override = null!;
            internal Sprite? Sprite;
            internal Color Color;
            internal Vehicle(string prefab, string label, string file, bool siege = false)
            { Prefab = prefab; Label = label; File = file; Hash = prefab.GetStableHashCode(); Siege = siege; }
        }

        private sealed class Appearance
        {
            internal readonly Sprite? Original;
            internal readonly Vehicle Vehicle;
            internal Appearance(Sprite? original, Vehicle vehicle) { Original = original; Vehicle = vehicle; }
        }

        private void InstallMapHooks()
        {
            instance = this;
            harmony = new Harmony(PluginGUID);
            harmony.Patch(AccessTools.Method(typeof(Minimap), "UpdatePins"), postfix: new HarmonyMethod(typeof(DudeWheresMyBoatPlugin), nameof(AfterMapPins)));
            harmony.Patch(AccessTools.Method(typeof(Minimap), "GetSharedMapData"), prefix: new HarmonyMethod(typeof(DudeWheresMyBoatPlugin), nameof(BeforeShare)));
            ready = true;
        }

        private void AttachIconStyle(Minimap.PinData pin, int prefabHash)
        {
            var vehicle = Array.Find(vehicles, v => v.Hash == prefabHash);
            if (vehicle == null) return;
            var native = vehicle.Prefab == "Cart" ? cartIcon : shipIcon;
            if (vehicle.Siege && ZNetScene.instance)
                native = ZNetScene.instance.GetPrefab(vehicle.Prefab)?.GetComponent<Piece>()?.m_icon ?? native;
            appearances[pin] = new Appearance(native ? native : pin.m_icon, vehicle);
        }

        private static void AfterMapPins() { instance.ApplyPins(); }
        private static void BeforeShare()
        {
            // Ownership comes from the live tracker dictionary, never a name, icon or position shared by user pins.
            foreach (var pin in _activePins.Values) pin.m_save = false;
        }

        private void ApplyPins()
        {
            if (!ready || !Minimap.instance) return;
            if (dirty) ReloadStyles();
            foreach (var pair in appearances)
            {
                pair.Key.m_save = false;
                ApplyAppearance(pair.Key, pair.Value);
            }
        }

        private void ApplyAppearance(Minimap.PinData pin, Appearance appearance)
        {
            pin.m_icon = customIcons.Value && appearance.Vehicle.Sprite ? appearance.Vehicle.Sprite : appearance.Original;
            if (!pin.m_iconElement) return;
            pin.m_iconElement.sprite = pin.m_icon;
            pin.m_iconElement.color = appearance.Vehicle.Color;
        }

        private void ReloadStyles()
        {
            dirty = false;
            var global = Palette.Resolve(preset.Value, customColor.Value, out bool valid);
            if (!valid) Logger.LogWarning("CustomColor must be #RRGGBB or #RRGGBBAA; using white.");
            foreach (var vehicle in vehicles)
            {
                var color = global;
                if (!string.IsNullOrWhiteSpace(vehicle.Override.Value) && !Palette.TryHex(vehicle.Override.Value, out color))
                { color = global; Logger.LogWarning(vehicle.Label + " color is invalid; using the global color."); }
                vehicle.Color = new Color32(color.R, color.G, color.B, color.A);
                vehicle.Sprite = customIcons.Value ? LoadSprite(vehicle) : null;
            }
        }

        private Sprite? LoadSprite(Vehicle vehicle)
        {
            if (loadedIcons.TryGetValue(vehicle.File, out var existing)) return existing;
            using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("DudeWheresMyBoat.Icons." + vehicle.File + ".png"))
            {
                if (stream == null) return null;
                using (var buffer = new MemoryStream())
                {
                    stream.CopyTo(buffer);
                    var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    if (!ImageConversion.LoadImage(texture, buffer.ToArray())) { Destroy(texture); return null; }
                    texture.filterMode = FilterMode.Bilinear;
                    texture.wrapMode = TextureWrapMode.Clamp;
                    var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
                    loadedIcons.Add(vehicle.File, sprite);
                    artObjects.Add(sprite); artObjects.Add(texture);
                    return sprite;
                }
            }
        }

        private void DisposeIcons()
        {
            foreach (var obj in artObjects) Destroy(obj);
            artObjects.Clear(); loadedIcons.Clear();
        }
    }
}
