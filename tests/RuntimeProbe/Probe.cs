using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;
using DudeWheresMyBoat;
using Plugin = DudeWheresMyBoat.DudeWheresMyBoatPlugin;

[BepInPlugin("com.swiftfingers.dudewheresmyboat.probe", "DudeWheresMyBoat Private Probe", "1.1.0")]
[BepInDependency(Plugin.Guid)]
[BepInDependency("com.jotunn.jotunn")]
public sealed class Probe : BaseUnityPlugin
{
    private bool finished;
    private void Awake()
    {
        // Mute the private listener before the first scene and prevent game volume initialization from unmuting it.
        AudioListener.volume = 0f; AudioListener.pause = true;
        var arguments=Environment.GetCommandLineArgs();
        int savedir=Array.IndexOf(arguments,"-savedir");
        if (savedir<0 || savedir+1>=arguments.Length) throw new Exception("Private saves are required");
        Utils.SetSaveDataPath(arguments[savedir+1]);
        var mute = new Harmony("com.swiftfingers.boatpins.probe.mute");
        mute.Patch(AccessTools.Method(typeof(AudioMan), "Update"), postfix: new HarmonyMethod(typeof(Probe), nameof(Mute)));
        // Disable cloud save access for this private startup probe.
        foreach (var name in new[] { "CloudStorageSupported", "CloudStorageSupportedAndEnabled" })
            mute.Patch(AccessTools.PropertyGetter(typeof(FileHelpers), name), prefix: new HarmonyMethod(typeof(Probe), nameof(NoCloud)));
        PrefabManager.OnVanillaPrefabsAvailable += Available;
        StartCoroutine(Timeout());
    }
    private static void Mute() { AudioListener.volume = 0f; AudioListener.pause = true; }
    private void LateUpdate() { Mute(); }
    private static bool NoCloud(ref bool __result) { __result = false; return false; }
    private IEnumerator Timeout() { yield return new WaitForSecondsRealtime(55); if (!finished) { Logger.LogError("BOAT PROBE FAIL: timeout"); Application.Quit(2); } }
    private void Available() { StartCoroutine(Verify()); }
    private void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    private IEnumerator Verify()
    {
        yield return null;
        int exit = 0;
        try
        {
            var plugin = (Plugin)Chainloader.PluginInfos[Plugin.Guid].Instance;
            Check(plugin.enabled && (bool)AccessTools.Field(typeof(Plugin), "ready").GetValue(plugin), "Standalone fork was not activated");
            Check(plugin.Info.Metadata.GUID=="com.dfg.dudewheresmyboat" && plugin.Info.Metadata.Version.ToString()=="1.1.0", "Original identity or fork version mismatch");
            Check(!Chainloader.PluginInfos.ContainsKey("com.swiftfingers.boatpins"),"Companion must not be loaded");
            Check(!Plugin._TrackShips.Value && Plugin._TrackCarts.Value && Plugin._UpdateInterval.Value==7f,"Existing tracker configuration was not retained");
            Plugin._TrackShips.Value=true;
            foreach (var target in new[] { AccessTools.Method(typeof(Minimap),"UpdatePins"), AccessTools.Method(typeof(Minimap),"GetSharedMapData") })
                Check(Harmony.GetPatchInfo(target)?.Owners.Contains(Plugin.Guid) == true, "Missing Harmony patch: " + target);
            Logger.LogInfo("BOAT PASS: standalone fork, original plugin identity/config, no companion, both map hooks installed");
            var vehicles = ((IEnumerable)AccessTools.Field(typeof(Plugin), "vehicles").GetValue(plugin)).Cast<object>().ToArray();
            var reload = AccessTools.Method(typeof(Plugin), "ReloadStyles");
            reload.Invoke(plugin, null);
            foreach (var vehicle in vehicles)
            {
                var type = vehicle.GetType();
                var prefab = (string)AccessTools.Field(type,"Prefab").GetValue(vehicle);
                var sprite = (Sprite)AccessTools.Field(type,"Sprite").GetValue(vehicle);
                Check(sprite && sprite.texture.width == 128 && sprite.texture.height == 128, "Missing sprite for " + prefab);
                if (prefab != "piece_harpoonlongboat")
                    Check(PrefabManager.Instance.GetPrefab(prefab), "Missing native prefab " + prefab + "; candidates: " + string.Join(",", Resources.FindObjectsOfTypeAll<GameObject>().Where(g => g.name.IndexOf("ram",StringComparison.OrdinalIgnoreCase)>=0 || g.name.IndexOf("catapult",StringComparison.OrdinalIgnoreCase)>=0 || g.name.IndexOf("VikingShip",StringComparison.OrdinalIgnoreCase)>=0).Select(g=>g.name).Distinct()));
            }
            Logger.LogInfo("BOAT PASS: eight PNG sprites decode; seven vanilla prefab names verified");
            var config = plugin.Config;
            config["1 - Icons","ColorPreset"].BoxedValue = ColorPreset.Custom;
            config["1 - Icons","CustomColor"].BoxedValue = "#12345680";
            reload.Invoke(plugin,null);
            var colorField = AccessTools.Field(vehicles[0].GetType(),"Color");
            var color = (Color)colorField.GetValue(vehicles[0]);
            Check(Math.Abs(color.r - 18f/255) < .001f && Math.Abs(color.a - 128f/255) < .001f,"Hex RGBA tint mismatch");
            config["3 - Raft","ColorOverride"].BoxedValue = "#FF0000";
            reload.Invoke(plugin,null);
            color = (Color)colorField.GetValue(vehicles[0]); Check(color.r==1f && color.g==0f,"Per-type override mismatch");
            config["3 - Raft","ColorOverride"].BoxedValue = "invalid";
            reload.Invoke(plugin,null);
            color = (Color)colorField.GetValue(vehicles[0]); Check(Math.Abs(color.r-18f/255)<.001f,"Invalid override did not inherit");
            config["3 - Raft","ColorOverride"].BoxedValue = "";
            config["3 - Raft","IconFile"].BoxedValue = "missing-file.png";
            reload.Invoke(plugin,null);
            Check((Sprite)AccessTools.Field(vehicles[0].GetType(),"Sprite").GetValue(vehicles[0]),"Embedded fallback failed");
            config["3 - Raft","IconFile"].BoxedValue = "icons/raft.png";
            config["1 - Icons","UseCustomIcons"].BoxedValue = false;
            reload.Invoke(plugin,null);
            foreach (var v in vehicles) Check(!(Sprite)AccessTools.Field(v.GetType(),"Sprite").GetValue(v),"Custom icon toggle retained a sprite");
            config["1 - Icons","UseCustomIcons"].BoxedValue = true;
            config["1 - Icons","ColorPreset"].BoxedValue = ColorPreset.White;
            config["1 - Icons","CustomColor"].BoxedValue = "#FFFFFF";
            reload.Invoke(plugin,null);
            Logger.LogInfo("BOAT PASS: custom toggle, RGBA, per-type override, invalid-input fallback and embedded fallback");
            var texture=new Texture2D(2,2);
            var original=Sprite.Create(texture,new Rect(0,0,2,2),new Vector2(.5f,.5f));
            var ui=new GameObject("PrivatePinUI",typeof(RectTransform)); ui.SetActive(false);
            var pinImage=ui.AddComponent<UnityEngine.UI.Image>();
            var displayed=new Minimap.PinData { m_icon=original,m_iconElement=pinImage };
            var appearanceType=typeof(Plugin).GetNestedType("Appearance",BindingFlags.NonPublic);
            var appearance=Activator.CreateInstance(appearanceType,BindingFlags.Instance|BindingFlags.NonPublic,null,new object[]{original,vehicles[0]},null);
            var apply=AccessTools.Method(typeof(Plugin),"ApplyAppearance");
            apply.Invoke(plugin,new object[]{displayed,appearance});
            Check(displayed.m_icon!=original && pinImage.sprite==displayed.m_icon,"Custom sprite did not reach map UI image");
            config["1 - Icons","UseCustomIcons"].BoxedValue=false;
            apply.Invoke(plugin,new object[]{displayed,appearance});
            Check(displayed.m_icon==original && pinImage.sprite==original,"Toggle did not restore original map UI sprite");
            config["1 - Icons","UseCustomIcons"].BoxedValue=true;
            Destroy(ui); Destroy(original); Destroy(texture);
            Logger.LogInfo("BOAT PASS: map UI sprite assignment and original-icon restoration");
            var pins = (Dictionary<ZDOID,Minimap.PinData>)AccessTools.Field(typeof(Plugin),"_activePins").GetValue(null);
            Check(pins.Count == 0,"Startup tracker unexpectedly has live pins");
            var own = new Minimap.PinData { m_save=true };
            var user = new Minimap.PinData { m_save=true };
            pins.Add(default(ZDOID),own);
            AccessTools.Method(typeof(Plugin),"BeforeShare").Invoke(null,null);
            Check(!own.m_save && user.m_save,"Cartography filter changed an unrelated pin or failed to exclude its own pin");
            pins.Clear();
            Logger.LogInfo("BOAT PASS: cartography exclusion targets only tracker-owned pin references");
            VerifyStandaloneTracking(plugin, vehicles);
            Check(AudioListener.volume == 0f && AudioListener.pause,"Private listener is not muted");
            Logger.LogInfo("BOAT PROBE PASS: isolated startup verification complete");
        }
        catch (Exception ex) { exit=2; Logger.LogError("BOAT PROBE FAIL: " + ex); }
        finished=true; Application.Quit(exit);
    }

    private void VerifyStandaloneTracking(Plugin plugin, object[] vehicles)
    {
        var mapField=AccessTools.Field(typeof(Minimap),"s_instance");
        var manField=AccessTools.Field(typeof(ZDOMan),"s_instance");
        var rpcField=AccessTools.Field(typeof(ZRoutedRpc),"s_instance");
        var gameProperty=AccessTools.Property(typeof(Game),"instance");
        var priorMap=mapField.GetValue(null); var priorMan=manField.GetValue(null); var priorRpc=rpcField.GetValue(null);
        var priorGame=gameProperty.GetValue(null,null);
        Check(priorMan==null,"Refusing to mutate an existing ZDO world");
        var ui=new GameObject("PrivateMap"); ui.SetActive(false);
        try
        {
            if (priorGame==null) gameProperty.SetValue(null,ui.AddComponent<Game>(),null);
            var map=ui.AddComponent<Minimap>(); mapField.SetValue(null,map);
            AccessTools.Field(typeof(Minimap),"m_visibleIconTypes").SetValue(map,Enumerable.Repeat(true,Enum.GetValues(typeof(Minimap.PinType)).Length).ToArray());
            var fallback=(Sprite)AccessTools.Field(vehicles[0].GetType(),"Sprite").GetValue(vehicles[0]);
            map.m_icons.Add(new Minimap.SpriteData { m_name=Minimap.PinType.Icon3,m_icon=fallback });
            new ZRoutedRpc(true);
            var manager=new ZDOMan(512);
            var zdos=new List<ZDO>();
            foreach (var v in vehicles)
            {
                var hash=(int)AccessTools.Field(v.GetType(),"Hash").GetValue(v);
                var zdo=manager.CreateNewZDO(Vector3.zero,hash); zdo.SetPrefab(hash);
                var sector=AccessTools.Method(typeof(ZDO),"GetSectorIndex").Invoke(zdo,null);
                AccessTools.Method(typeof(ZDOMan),"AddToSector").Invoke(manager,new object[]{zdo,sector}); zdos.Add(zdo);
            }
            var pins=(Dictionary<ZDOID,Minimap.PinData>)AccessTools.Field(typeof(Plugin),"_activePins").GetValue(null);
            var update=AccessTools.Method(typeof(Plugin),"Update");
            update.Invoke(plugin,null);
            Check(pins.Count==8,"Standalone tracker did not discover all eight vehicles: "+pins.Count);
            foreach (var pin in pins.Values) Check(!pin.m_save && pin.m_icon,"Pin must be local-only and have a sprite");
            update.Invoke(plugin,null); Check(pins.Count==8,"Repeated update duplicated pins");
            // Movement uses the existing pin reference; it must not add a historical pin at the old position.
            var original=pins[zdos[0].m_uid];
            AccessTools.Field(typeof(ZDO),"m_position").SetValue(zdos[0],new Vector3(25f,3f,12f));
            update.Invoke(plugin,null); Check(pins[zdos[0].m_uid]==original && original.m_pos==new Vector3(25f,3f,12f),"Moving vehicle pin did not follow its ZDO");
            Plugin._TrackShips.Value=false;
            update.Invoke(plugin,null); Check(pins.Count==3,"TrackShips=false did not leave just cart and siege engines");
            plugin.Config["2 - Tracking","TrackSiegeEngines"].BoxedValue=false;
            update.Invoke(plugin,null); Check(pins.Count==1 && pins.ContainsKey(zdos[5].m_uid),"Siege toggle must leave only the cart");
            Plugin._Enabled.Value=false;
            update.Invoke(plugin,null); Check(pins.Count==0,"Disabled tracker retained pins");
            Plugin._Enabled.Value=true; Plugin._TrackShips.Value=true;
            plugin.Config["2 - Tracking","TrackSiegeEngines"].BoxedValue=true;
            update.Invoke(plugin,null); Check(pins.Count==8,"Tracker did not recover after re-enabling");
            zdos[0].SetPrefab(-1);
            update.Invoke(plugin,null); Check(pins.Count==7,"Destroyed vehicle pin was not removed");
            Logger.LogInfo("BOAT PASS: standalone eight-type discovery, moving pins, no duplicates, tracking toggles, re-enable and destroyed-vehicle cleanup");
        }
        finally
        {
            AccessTools.Method(typeof(Plugin),"ClearPins").Invoke(plugin,null);
            mapField.SetValue(null,priorMap); manField.SetValue(null,priorMan); rpcField.SetValue(null,priorRpc);
            gameProperty.SetValue(null,priorGame,null);
            Destroy(ui);
        }
    }
}
