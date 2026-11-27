using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Utils;
using UnityEngine;

namespace BoatPins;

[BepInPlugin(Guid, "Boat Pins", Version)]
[BepInDependency(TrackerGuid, "1.0.0")]
[BepInDependency(Jotunn.Main.ModGuid, "2.30.2")]
[NetworkCompatibility(CompatibilityLevel.NotEnforced, VersionStrictness.None)]
public sealed class Plugin : BaseUnityPlugin
{
    public const string Guid = "com.swiftfingers.boatpins";
    public const string Version = "1.0.0";
    public const string TrackerGuid = "com.dfg.dudewheresmyboat";
    private static Plugin instance = null!;
    private Harmony harmony = null!;
    private FieldInfo activeField = null!, trackedField = null!, shipsField = null!;
    private ConfigEntry<bool> customIcons = null!, trackSiege = null!;
    private ConfigEntry<ColorPreset> preset = null!;
    private ConfigEntry<string> customColor = null!;
    private bool dirty = true;
    private bool ready;
    private readonly Dictionary<Minimap.PinData, Appearance> appearances = new Dictionary<Minimap.PinData, Appearance>();
    private readonly List<Minimap.PinData> stale = new List<Minimap.PinData>();
    private readonly HashSet<Minimap.PinData> seen = new HashSet<Minimap.PinData>();
    private readonly List<UnityEngine.Object> artObjects = new List<UnityEngine.Object>();
    private readonly Vehicle[] vehicles = {
        new Vehicle("Raft", "Raft", "raft"), new Vehicle("Karve", "Karve", "karve"),
        new Vehicle("VikingShip", "Longship", "longship"), new Vehicle("VikingShip_Ashlands", "Drakkar", "drakkar", true),
        new Vehicle("piece_harpoonlongboat", "Harpoon Longboat", "harpoon-longboat"),
        new Vehicle("Cart", "Cart", "cart"), new Vehicle("BatteringRam", "Battering Ram", "battering-ram", true, true),
        new Vehicle("Catapult", "Catapult", "catapult", true, true)
    };

    private sealed class Vehicle
    {
        internal readonly string Prefab, Label, File;
        internal readonly int Hash;
        internal readonly bool Extra, Siege;
        internal ConfigEntry<string> Override = null!, IconFile = null!;
        internal Sprite? Sprite;
        internal Color Color;
        internal Vehicle(string prefab, string label, string file, bool extra = false, bool siege = false)
        { Prefab = prefab; Label = label; File = file; Hash = prefab.GetStableHashCode(); Extra = extra; Siege = siege; }
    }
    private sealed class Appearance
    {
        internal readonly Sprite Original;
        internal readonly Vehicle Vehicle;
        internal Appearance(Sprite original, Vehicle vehicle) { Original = original; Vehicle = vehicle; }
    }

    private Dictionary<ZDOID, Minimap.PinData> Pins => (Dictionary<ZDOID, Minimap.PinData>)activeField.GetValue(null);

    private void Awake()
    {
        instance = this;
        customIcons = Config.Bind("1 - Icons", "UseCustomIcons", true, "Use the simplified vehicle artwork. Turn off to restore the original tracker icons. Colors apply to both icon styles.");
        preset = Config.Bind("1 - Icons", "ColorPreset", ColorPreset.White, "Choose a color, or choose Custom to use CustomColor. White preserves the artwork.");
        customColor = Config.Bind("1 - Icons", "CustomColor", "#FFFFFF", "Used when ColorPreset is Custom. Enter #RRGGBB or #RRGGBBAA (last two digits are opacity). Invalid values fall back to white.");
        trackSiege = Config.Bind("2 - Tracking", "TrackSiegeEngines", true, "Also track battering rams and catapults. Drakkars follow the original mod's TrackShips setting. All tracker pins stay out of cartography exports.");
        foreach (var vehicle in vehicles)
        {
            string section = "3 - " + vehicle.Label;
            vehicle.Override = Config.Bind(section, "ColorOverride", "", "Optional #RRGGBB or #RRGGBBAA for this type. Leave blank to inherit ColorPreset. Invalid values inherit the preset.");
            vehicle.IconFile = Config.Bind(section, "IconFile", "icons/" + vehicle.File + ".png", "Optional PNG path relative to BoatPins.dll (or absolute). Used only with custom icons enabled. Missing or invalid files use the embedded artwork.");
        }
        Config.SettingChanged += OnSettingChanged;
        try
        {
            Type tracker = Chainloader.PluginInfos[TrackerGuid].Instance.GetType();
            activeField = RequireField(tracker, "_activePins", typeof(Dictionary<ZDOID, Minimap.PinData>));
            trackedField = RequireField(tracker, "_trackedZDOs", typeof(List<ZDOID>));
            shipsField = RequireField(tracker, "_TrackShips", typeof(ConfigEntry<bool>));
            harmony = new Harmony(Guid);
            Patch(tracker, "UpdateVehicleList", nameof(AfterVehicleList));
            Patch(tracker, "Update", nameof(AfterTrackerUpdate));
            Patch(tracker, "GetZDOName", nameof(AfterVehicleName));
            Patch(typeof(Minimap), "UpdatePins", nameof(AfterMapPins));
            harmony.Patch(AccessTools.Method(typeof(Minimap), "GetSharedMapData"), prefix: new HarmonyMethod(typeof(Plugin), nameof(BeforeShare)));
            ready = true;
            Logger.LogInfo("Boat Pins loaded. Configure icons and colors in F1 Configuration Manager. Tracker pins are excluded from cartography exports.");
        }
        catch (Exception ex)
        {
            harmony?.UnpatchSelf();
            Logger.LogError("Unsupported tracker/game API; Boat Pins was not activated: " + ex);
            enabled = false;
        }
    }

    private static FieldInfo RequireField(Type type, string name, Type expected)
    {
        var field = AccessTools.Field(type, name);
        if (field == null || !field.IsStatic || field.FieldType != expected) throw new MissingFieldException(type.FullName, name);
        return field;
    }
    private void Patch(Type type, string method, string postfix)
    {
        var target = AccessTools.Method(type, method) ?? throw new MissingMethodException(type.FullName, method);
        harmony.Patch(target, postfix: new HarmonyMethod(typeof(Plugin), postfix));
    }
    private void OnSettingChanged(object sender, SettingChangedEventArgs args) { dirty = true; }

    private static void AfterVehicleList() { instance.ExtendTracking(); }
    private void ExtendTracking()
    {
        if (ZDOMan.instance == null) return;
        bool ships = ((ConfigEntry<bool>)shipsField.GetValue(null)).Value;
        var tracked = (List<ZDOID>)trackedField.GetValue(null);
        foreach (var vehicle in vehicles)
        {
            if (!vehicle.Extra || (vehicle.Siege ? !trackSiege.Value : !ships)) continue;
            var found = new List<ZDO>();
            int index = 0;
            while (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(vehicle.Prefab, found, ref index)) { }
            foreach (var zdo in found)
                if (zdo.IsValid() && !tracked.Contains(zdo.m_uid)) tracked.Add(zdo.m_uid);
        }
    }
    private static void AfterVehicleName(int prefabHash, ref string __result)
    {
        foreach (var v in instance.vehicles) if (v.Extra && v.Hash == prefabHash) { __result = v.Label; return; }
    }
    private static void AfterTrackerUpdate() { instance.ApplyPins(); }
    private static void AfterMapPins() { instance.ApplyPins(); }
    private static void BeforeShare()
    {
        // Only touch the original tracker's own pin references; user pins are never filtered by name, icon or position.
        foreach (var pin in instance.Pins.Values) pin.m_save = false;
    }

    private void ApplyPins()
    {
        if (!ready) return;
        if (!Minimap.instance || ZDOMan.instance == null) { appearances.Clear(); return; }
        if (dirty) ReloadStyles();
        seen.Clear();
        foreach (var pair in Pins)
        {
            var pin = pair.Value;
            seen.Add(pin);
            pin.m_save = false;
            if (!appearances.TryGetValue(pin, out var appearance))
            {
                var zdo = ZDOMan.instance.GetZDO(pair.Key);
                if (zdo == null) continue;
                var vehicle = Array.Find(vehicles, v => v.Hash == zdo.GetPrefab());
                if (vehicle == null) continue;
                appearance = new Appearance(pin.m_icon, vehicle);
                appearances.Add(pin, appearance);
            }
            ApplyAppearance(pin, appearance);
        }
        // Removed pins must not retain sprite/UI references across world changes.
        stale.Clear();
        foreach (var pair in appearances) if (!seen.Contains(pair.Key)) stale.Add(pair.Key);
        foreach (var pin in stale) appearances.Remove(pin);
    }

    private void ApplyAppearance(Minimap.PinData pin, Appearance appearance)
    {
        pin.m_icon = customIcons.Value && appearance.Vehicle.Sprite ? appearance.Vehicle.Sprite : appearance.Original;
        if (pin.m_iconElement)
        {
            pin.m_iconElement.sprite = pin.m_icon;
            pin.m_iconElement.color = appearance.Vehicle.Color;
        }
    }

    private void ReloadStyles()
    {
        dirty = false;
        var old = artObjects.ToArray();
        artObjects.Clear();
        var rgba = Palette.Resolve(preset.Value, customColor.Value, out bool valid);
        if (!valid) Logger.LogWarning("CustomColor must be #RRGGBB or #RRGGBBAA; using white.");
        foreach (var vehicle in vehicles)
        {
            var tint = rgba;
            if (!string.IsNullOrWhiteSpace(vehicle.Override.Value) && !Palette.TryHex(vehicle.Override.Value, out tint))
            { Logger.LogWarning(vehicle.Label + " ColorOverride is invalid; using the global color."); tint = rgba; }
            vehicle.Color = new Color32(tint.R, tint.G, tint.B, tint.A);
            vehicle.Sprite = customIcons.Value ? LoadSprite(vehicle) : null;
        }
        // Unity defers destruction until the end of the frame; ApplyPins swaps references first.
        foreach (var obj in old) Destroy(obj);
    }

    private Sprite? LoadSprite(Vehicle vehicle)
    {
        byte[]? bytes = null;
        try
        {
            string file = Path.Combine(Path.GetDirectoryName(Info.Location), vehicle.IconFile.Value);
            if (File.Exists(file))
            {
                if (new FileInfo(file).Length > 4 * 1024 * 1024) throw new IOException("PNG exceeds 4 MiB.");
                bytes = File.ReadAllBytes(file);
                var external = Decode(bytes);
                if (external) return external;
                Logger.LogWarning(vehicle.Label + " PNG is invalid; using embedded artwork.");
            }
            else Logger.LogWarning(vehicle.Label + " PNG was not found; using embedded artwork.");
        }
        catch (Exception ex) { Logger.LogWarning(vehicle.Label + " PNG could not be read; using embedded artwork. " + ex.Message); }
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("BoatPins.Icons." + vehicle.File + ".png"))
        {
            if (stream == null) return null;
            using (var buffer = new MemoryStream()) { stream.CopyTo(buffer); bytes = buffer.ToArray(); }
        }
        return Decode(bytes);
    }
    private Sprite? Decode(byte[] bytes)
    {
        // Only PNGs, with bounded IHDR dimensions, before handing data to Unity's decoder.
        if (bytes.Length < 24 || bytes[0] != 137 || bytes[1] != 80 || bytes[2] != 78 || bytes[3] != 71) return null;
        uint width = ((uint)bytes[16] << 24) | ((uint)bytes[17] << 16) | ((uint)bytes[18] << 8) | bytes[19];
        uint height = ((uint)bytes[20] << 24) | ((uint)bytes[21] << 16) | ((uint)bytes[22] << 8) | bytes[23];
        if (width == 0 || height == 0 || width > 2048 || height > 2048) return null;
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            if (!ImageConversion.LoadImage(texture, bytes)) { Destroy(texture); return null; }
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
            artObjects.Add(sprite); artObjects.Add(texture);
            return sprite;
        }
        catch { Destroy(texture); return null; }
    }

    private void OnDestroy()
    {
        Config.SettingChanged -= OnSettingChanged;
        harmony?.UnpatchSelf();
        foreach (var pair in appearances)
        {
            pair.Key.m_icon = pair.Value.Original;
            if (pair.Key.m_iconElement) { pair.Key.m_iconElement.sprite = pair.Value.Original; pair.Key.m_iconElement.color = Color.white; }
        }
        appearances.Clear();
        foreach (var obj in artObjects) Destroy(obj);
    }
}
