using System.Collections;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Utils;
using UnityEngine;

namespace DudeWheresMyBoat
{
    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    [BepInDependency(Jotunn.Main.ModGuid, "2.30.2")]
    [NetworkCompatibility(CompatibilityLevel.NotEnforced, VersionStrictness.None)]
    public partial class DudeWheresMyBoatPlugin : BaseUnityPlugin
    {
        public const string PluginGUID = "com.dfg.dudewheresmyboat";
        public const string PluginName = "DudeWheresMyBoat";
        public const string Version = "1.2.0";
        public const string PluginVersion = Version;
        public const string Guid = PluginGUID;

        public static ConfigEntry<bool> _Enabled = null!, _TrackCarts = null!, _TrackShips = null!, _TrackSiegeEngines = null!;
        public static ConfigEntry<float> _UpdateInterval = null!;

        private static readonly Dictionary<ZDOID, Minimap.PinData> _activePins = new Dictionary<ZDOID, Minimap.PinData>();
        private static readonly List<ZDOID> _trackedZDOs = new List<ZDOID>();
        private Coroutine? _trackerCoroutine;
        private static Minimap.PinType _shipPinType = Minimap.PinType.Icon3;
        private static Minimap.PinType _cartPinType = Minimap.PinType.Icon3;
        private static bool _pinsRegistered;
        private Minimap? trackedMap;
        private bool refreshRequested = true;

        private void Awake()
        {
            ConfigureSettings();
            InstallMapHooks();
            // Keep the original coroutine alive even when disabled, so the map checkbox can re-enable tracking.
            _trackerCoroutine = StartCoroutine(TrackRoutine());
            Logger.LogInfo("DudeWheresMyBoat loaded. The map checkbox controls all tracked vehicles.");
        }

        private void OnDestroy()
        {
            if (_trackerCoroutine != null) StopCoroutine(_trackerCoroutine);
            ClearPins();
            Config.SettingChanged -= OnSettingChanged;
            harmony?.UnpatchSelf();
            mapToggle.Dispose();
            DisposeIcons();
        }

        private void ClearPins()
        {
            if (trackedMap)
                foreach (var pin in _activePins.Values) trackedMap!.RemovePin(pin);
            _activePins.Clear();
            appearances.Clear();
            trackedMap = null;
            _pinsRegistered = false;
        }

        private IEnumerator TrackRoutine()
        {
            while (true)
            {
                yield return new WaitForSeconds(Mathf.Clamp(_UpdateInterval.Value, .25f, 60f));
                if (_Enabled.Value && ZDOMan.instance != null && Minimap.instance)
                    UpdateVehicleList();
            }
        }

        private void UpdateVehicleList()
        {
            var list = new List<ZDO>();
            if (_TrackShips.Value)
            {
                CollectPrefabZDOs("Karve", list);
                CollectPrefabZDOs("VikingShip", list);
                CollectPrefabZDOs("Raft", list);
                CollectPrefabZDOs("piece_harpoonlongboat", list);
                CollectPrefabZDOs("VikingShip_Ashlands", list);
            }
            if (_TrackCarts.Value) CollectPrefabZDOs("Cart", list);
            if (_TrackSiegeEngines.Value)
            {
                CollectPrefabZDOs("BatteringRam", list);
                CollectPrefabZDOs("Catapult", list);
            }
            _trackedZDOs.Clear();
            foreach (var zdo in list)
                if (zdo.IsValid()) _trackedZDOs.Add(zdo.m_uid);
        }

        private void CollectPrefabZDOs(string prefabName, List<ZDO> results)
        {
            int index = 0;
            var list = new List<ZDO>();
            while (!ZDOMan.instance.GetAllZDOsWithPrefabIterative(prefabName, list, ref index)) { }
            results.AddRange(list);
        }

        private void Update()
        {
            // This must run before Enabled is checked; otherwise an unchecked map control cannot turn the mod back on.
            mapToggle.Sync(Minimap.instance, showMapToggle.Value, mapToggleLabel.Value, mapToggleOffset.Value, _Enabled);
            if (!Minimap.instance || !_Enabled.Value || ZDOMan.instance == null)
            {
                ClearPins();
                _trackedZDOs.Clear();
                refreshRequested = true;
                return;
            }
            if (trackedMap != Minimap.instance)
            {
                ClearPins();
                trackedMap = Minimap.instance;
                refreshRequested = true;
            }
            if (!_pinsRegistered)
            {
                RegisterCustomPins();
                _pinsRegistered = true;
            }
            if (refreshRequested)
            {
                UpdateVehicleList();
                refreshRequested = false;
            }

            var removed = new List<ZDOID>();
            foreach (var activePin in _activePins)
            {
                var zdo = ZDOMan.instance.GetZDO(activePin.Key);
                if (!_trackedZDOs.Contains(activePin.Key) || zdo == null || !zdo.IsValid())
                    removed.Add(activePin.Key);
                else
                    activePin.Value.m_pos = zdo.GetPosition();
            }
            foreach (var id in removed)
            {
                var pin = _activePins[id];
                Minimap.instance.RemovePin(pin);
                appearances.Remove(pin);
                _activePins.Remove(id);
            }
            foreach (var id in _trackedZDOs)
            {
                if (_activePins.ContainsKey(id)) continue;
                var zdo = ZDOMan.instance.GetZDO(id);
                if (zdo == null || !zdo.IsValid()) continue;
                int prefab = zdo.GetPrefab();
                var pin = Minimap.instance.AddPin(zdo.GetPosition(), GetPinType(prefab), GetZDOName(zdo, prefab), false, false);
                pin.m_doubleSize = false;
                _activePins[id] = pin;
                AttachIconStyle(pin, prefab);
            }
            ApplyPins();
        }

        private void RegisterCustomPins()
        {
            // Keep native artwork as the fallback, without allocating out-of-range PinType values.
            shipIcon = ZNetScene.instance ? ZNetScene.instance.GetPrefab("VikingShip")?.GetComponent<Piece>()?.m_icon : null;
            cartIcon = ZNetScene.instance ? ZNetScene.instance.GetPrefab("Cart")?.GetComponent<Piece>()?.m_icon : null;
        }

        private static Minimap.PinType GetPinType(int prefabHash)
        {
            return prefabHash == "Cart".GetStableHashCode() ? _cartPinType : _shipPinType;
        }

        private static string GetZDOName(ZDO zdo, int prefabHash)
        {
            foreach (var vehicle in vehicles) if (vehicle.Hash == prefabHash) return vehicle.Label;
            return "Vessel";
        }
    }
}
