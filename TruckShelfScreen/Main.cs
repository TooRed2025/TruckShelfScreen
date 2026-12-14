using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using REPOLib.Modules;
using System;

namespace TruckShelfScreen
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency(REPOLib.MyPluginInfo.PLUGIN_GUID, BepInDependency.DependencyFlags.HardDependency)]
    public class Main : BaseUnityPlugin
    {
        private const string PluginGuid = "TooRed.TruckShelfScreen";
        private const string PluginName = "Truck_Shelf&Screen";
        private const string PluginVersion = "1.0.0";

        internal static ManualLogSource Log { get; private set; }
        public static ConfigEntry<string> DeBug { get; private set; }
        public static ConfigEntry<int> ScreenFontSize { get; private set; }
        public static ConfigEntry<string> FontName { get; private set; }

        //主机
        internal static NetworkedEvent PageEvent;
        //客机
        internal static NetworkedEvent PageRequestEvent;
        //主机
        internal static NetworkedEvent TextEvent;

        private static Harmony Harmony;

        private void Awake()
        {
            Log = Logger;
            Harmony = new Harmony(PluginGuid);

            Log.LogInfo(PluginName + " " + PluginVersion);

            DeBug = Config.Bind("General", "Debug Mode", "Off", new ConfigDescription("Debug Mode", new AcceptableValueList<string>("Off", "Debug", "All")));
            ScreenFontSize = Config.Bind("Screen", "Font Size", 36, new ConfigDescription("Text size on the truck screen", new AcceptableValueRange<int>(12, 120)));
            ScreenFontSize.SettingChanged += OnScreenFontSizeChanged;
            FontName = Config.Bind("Screen", "Font Name", "NotoSansSC-VariableFont", new ConfigDescription("Name of the font asset used on the screen. Leave empty to use the game default font.", null));
            FontName.SettingChanged += OnFontNameChanged;

            PageEvent = new NetworkedEvent("TruckShelfScreen.Page", ScreenUI.OnPageReceived);
            PageRequestEvent = new NetworkedEvent("TruckShelfScreen.PageRequest", ScreenUI.OnPageRequested);
            TextEvent = new NetworkedEvent("TruckShelfScreen.Text", ScreenUI.OnTextReceived);
            Harmony.PatchAll();
        }

        private static void OnScreenFontSizeChanged(object sender, EventArgs e)
        {
            ScreenUI.ApplyFontSize();
        }

        private static void OnFontNameChanged(object sender, EventArgs e)
        {
            Utils.ResetFont();
            ScreenUI.ApplyFontAsset();
        }

        public static void BugLog(string message)
        {
            if (DeBug.Value == "Off") return;
            if (DeBug.Value == "Debug") { Log.LogDebug($"{message}"); return; }
            Log.LogInfo($"{message}");
        }

        private void OnDestroy()
        {
            Harmony?.UnpatchSelf();
        }
    }
}