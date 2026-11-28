using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Utils;
using UnityEngine;

namespace DudeWheresMyBoat;

[BepInPlugin(Guid, "DudeWheresMyBoat", Version)]
[BepInDependency(Jotunn.Main.ModGuid, "2.30.2")]
[NetworkCompatibility(CompatibilityLevel.NotEnforced, VersionStrictness.None)]
public sealed class DudeWheresMyBoatPlugin : BaseUnityPlugin
{
    public const string Guid = "com.dfg.dudewheresmyboat";
    public const string Version = "1.1.0";
    public const string PluginGUID = Guid, PluginName = "DudeWheresMyBoat", PluginVersion = Version;
    public static ConfigEntry<bool> _Enabled = null!, _TrackShips = null!, _TrackCarts = null!;
    public static ConfigEntry<float> _UpdateInterval = null!;
    private static DudeWheresMyBoatPlugin instance = null!;
    private Harmony harmony = null!;
    private static readonly Dictionary<ZDOID, Minimap.PinData> _activePins = new Dictionary<ZDOID, Minimap.PinData>();
    private readonly HashSet<ZDOID> observed = new HashSet<ZDOID>();
    private readonly List<ZDOID> removed = new List<ZDOID>();
    private readonly List<ZDO> found = new List<ZDO>();
    private Minimap? trackedMap;
    private float nextScan;
    private ConfigEntry<bool> customIcons = null!, trackSiege = null!;
    private ConfigEntry<ColorPreset> preset = null!;
    private ConfigEntry<string> customColor = null!;
    private bool dirty = true;
    private bool ready;
    private readonly Dictionary<Minimap.PinData, Appearance> appearances = new Dictionary<Minimap.PinData, Appearance>();
    private readonly List<UnityEngine.Object> artObjects = new List<UnityEngine.Object>();
    private readonly Vehicle[] vehicles = {
        new Vehicle("Raft", "Raft", "raft"), new Vehicle("Karve", "Karve", "karve"),
        new Vehicle("VikingShip", "Longship", "longship"), new Vehicle("VikingShip_Ashlands", "Drakkar", "drakkar"),
        new Vehicle("piece_harpoonlongboat", "Harpoon Longboat", "harpoon-longboat"),
        new Vehicle("Cart", "Cart", "cart"), new Vehicle("BatteringRam", "Battering Ram", "battering-ram", true),
        new Vehicle("Catapult", "Catapult", "catapult", true)
    };

    private sealed class Vehicle
    {
        internal readonly string Prefab, Label, File;
        internal readonly int Hash;
        internal readonly bool Siege;
        internal ConfigEntry<string> Override = null!, IconFile = null!;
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

    private void Awake()
    {
        instance = this;
        // Retain DFG's plugin identity and existing general configuration keys for replacement installs.
        _Enabled = Config.Bind("1 - General", "Enabled", true, "Enable tracking of ships, carts and siege engines on the map.");
        _TrackShips = Config.Bind("1 - General", "TrackShips", true, "Show ships on the map, including drakkars and Harpoon Longboats.");
        _TrackCarts = Config.Bind("1 - General", "TrackCarts", true, "Show carts on the map.");
        _UpdateInterval = Config.Bind("1 - General", "UpdateInterval", 3f, new ConfigDescription("Seconds between vehicle-list refreshes; existing pin positions update every frame.", new AcceptableValueRange<float>(0.25f, 60f)));
        customIcons = Config.Bind("1 - Icons", "UseCustomIcons", true, "Use the simplified vehicle artwork. Turn off to use native ship/cart icons. Colors apply to both icon styles.");
        preset = Config.Bind("1 - Icons", "ColorPreset", ColorPreset.White, "Choose a color, or choose Custom to use CustomColor. White preserves the artwork.");
        customColor = Config.Bind("1 - Icons", "CustomColor", "#FFFFFF", "Used when ColorPreset is Custom. Enter #RRGGBB or #RRGGBBAA (last two digits are opacity). Invalid values fall back to white.");
        trackSiege = Config.Bind("2 - Tracking", "TrackSiegeEngines", true, "Track battering rams and catapults. Drakkars follow TrackShips. All tracker pins stay out of cartography exports.");
        foreach (var vehicle in vehicles)
        {
            string section = "3 - " + vehicle.Label;
            vehicle.Override = Config.Bind(section, "ColorOverride", "", "Optional #RRGGBB or #RRGGBBAA for this type. Leave blank to inherit ColorPreset. Invalid values inherit the preset.");
            vehicle.IconFile = Config.Bind(section, "IconFile", "icons/" + vehicle.File + ".png", "Optional PNG path relative to DudeWheresMyBoat.dll (or absolute). Used only with custom icons enabled. Missing or invalid files use the embedded artwork.");
        }
        Config.SettingChanged += OnSettingChanged;
        try
        {
            harmony = new Harmony(Guid);
            Patch(typeof(Minimap), "UpdatePins", nameof(AfterMapPins));
            harmony.Patch(AccessTools.Method(typeof(Minimap), "GetSharedMapData"), prefix: new HarmonyMethod(typeof(DudeWheresMyBoatPlugin), nameof(BeforeShare)));
            ready = true;
            Logger.LogInfo("DudeWheresMyBoat standalone fork loaded. Configure tracking, custom icons and colors in F1. Vehicle pins are excluded from cartography exports.");
        }
        catch (Exception ex)
        {
            harmony?.UnpatchSelf();
            Logger.LogError("Unsupported game API; DudeWheresMyBoat was not activated: " + ex);
            enabled = false;
        }
    }

    private void Patch(Type type, string method, string postfix)
    {
        var target = AccessTools.Method(type, method) ?? throw new MissingMethodException(type.FullName, method);
        harmony.Patch(target, postfix: new HarmonyMethod(typeof(DudeWheresMyBoatPlugin), postfix));
    }
    private void OnSettingChanged(object sender, SettingChangedEventArgs args) { dirty = true; nextScan = 0; }

    private bool ShouldTrack(Vehicle vehicle) => _Enabled.Value &&
        (vehicle.Siege ? trackSiege.Value : vehicle.Prefab == "Cart" ? _TrackCarts.Value : _TrackShips.Value);

    private void Update()
    {
        if (!ready) return;
        if (!_Enabled.Value || !Minimap.instance || ZDOMan.instance == null)
        { ClearPins(); nextScan = 0; return; }
        if (trackedMap != Minimap.instance)
        { ClearPins(); trackedMap = Minimap.instance; nextScan = 0; }
        if (dirty) ReloadStyles();
        if (Time.unscaledTime >= nextScan)
        {
            ScanVehicles();
            nextScan = Time.unscaledTime + Mathf.Clamp(_UpdateInterval.Value, .25f, 60f);
        }
        removed.Clear();
        foreach (var pair in _activePins)
        {
            var zdo = ZDOMan.instance.GetZDO(pair.Key);
            if (zdo == null || !zdo.IsValid()) { removed.Add(pair.Key); continue; }
            pair.Value.m_pos = zdo.GetPosition();
        }
        foreach (var id in removed) RemoveTracked(id);
        ApplyPins();
    }

    private void ScanVehicles()
    {
        observed.Clear();
        foreach (var vehicle in vehicles)
        {
            if (!ShouldTrack(vehicle)) continue;
            found.Clear();
            int index = 0;
            while (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(vehicle.Prefab, found, ref index)) { }
            foreach (var zdo in found)
            {
                if (!zdo.IsValid()) continue;
                observed.Add(zdo.m_uid);
                if (!_activePins.ContainsKey(zdo.m_uid)) RegisterVehicle(zdo, vehicle);
            }
        }
        removed.Clear();
        foreach (var id in _activePins.Keys) if (!observed.Contains(id)) removed.Add(id);
        foreach (var id in removed) RemoveTracked(id);
    }

    private void RegisterVehicle(ZDO zdo, Vehicle vehicle)
    {
        // Use a built-in pin type; custom artwork is per pin, avoiding collisions with other mods' icon registries.
        var pin = Minimap.instance.AddPin(zdo.GetPosition(), Minimap.PinType.Icon3, vehicle.Label, false, false);
        var nativePrefab = ZNetScene.instance ? ZNetScene.instance.GetPrefab(vehicle.Siege ? vehicle.Prefab : vehicle.Prefab == "Cart" ? "Cart" : "VikingShip") : null;
        var nativeSprite = nativePrefab ? nativePrefab!.GetComponent<Piece>()?.m_icon : null;
        var appearance = new Appearance(nativeSprite ? nativeSprite : pin.m_icon, vehicle);
        _activePins.Add(zdo.m_uid, pin);
        appearances.Add(pin, appearance);
        ApplyAppearance(pin, appearance);
    }

    private void RemoveTracked(ZDOID id)
    {
        var pin = _activePins[id];
        if (trackedMap) trackedMap!.RemovePin(pin);
        appearances.Remove(pin); _activePins.Remove(id);
    }
    private void ClearPins()
    {
        if (trackedMap) foreach (var pin in _activePins.Values) trackedMap!.RemovePin(pin);
        _activePins.Clear(); appearances.Clear(); trackedMap = null;
    }
    private static void AfterMapPins() { instance.ApplyPins(); }
    private static void BeforeShare()
    {
        // Only touch this tracker's own pin references; user pins are never filtered by name, icon or position.
        foreach (var pin in _activePins.Values) pin.m_save = false;
    }

    private void ApplyPins()
    {
        if (!ready || !Minimap.instance) return;
        if (dirty) ReloadStyles();
        foreach (var pair in appearances)
        {
            var pin = pair.Key;
            pin.m_save = false;
            ApplyAppearance(pin, pair.Value);
        }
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
        using (var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("DudeWheresMyBoat.Icons." + vehicle.File + ".png"))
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
        ClearPins();
        foreach (var obj in artObjects) Destroy(obj);
    }
}
