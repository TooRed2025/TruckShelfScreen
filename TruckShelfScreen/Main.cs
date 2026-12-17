using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using ExitGames.Client.Photon;
using HarmonyLib;
using Photon.Pun;
using Photon.Realtime;
using RepoNetcodeMini;
using System;

namespace TruckShelfScreen
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInDependency("TooRed.RepoNetcodeMini", BepInDependency.DependencyFlags.HardDependency)]
    public class Main : BaseUnityPlugin, IOnEventCallback
    {
        private const string PluginGuid = "TooRed.TruckShelfScreen";
        private const string PluginName = "Truck_Shelf&Screen";
        private const string PluginVersion = "1.0.1";

        internal static ManualLogSource Log { get; private set; }
        public static ConfigEntry<string> DeBug { get; private set; }
        public static ConfigEntry<bool> EnableShelf { get; private set; }
        public static ConfigEntry<int> ScreenFontSize { get; private set; }
        public static ConfigEntry<string> FontName { get; private set; }

        internal static ModChannel Net { get; private set; }

        private static Harmony Harmony;

        private void Awake()
        {
            Log = Logger;
            Harmony = new Harmony(PluginGuid);

            Log.LogInfo(PluginName + " " + PluginVersion);

            EnableShelf = Config.Bind("Shelf", "Enable Shelf", true, "Turn it off to hide the cargo shelf");
            DeBug = Config.Bind("General", "Debug Mode", "Off", new ConfigDescription("Debug Mode", new AcceptableValueList<string>("Off", "Debug", "All")));
            ScreenFontSize = Config.Bind("Screen", "Font Size", 36, new ConfigDescription("Text size on the truck screen", new AcceptableValueRange<int>(12, 120)));
            ScreenFontSize.SettingChanged += OnScreenFontSizeChanged;
            FontName = Config.Bind("Screen", "Font Name", "NotoSansSC-VariableFont", new ConfigDescription("Name of the font asset used on the screen. Leave empty to use the game default font.", null));
            FontName.SettingChanged += OnFontNameChanged;

            Net = Netcode.Declare(PluginGuid);
            Net.Event("PageSet");
            Net.Event("TextSet");

            PhotonNetwork.AddCallbackTarget(this);
            Harmony.PatchAll();
        }

        public void OnEvent(EventData photonEvent)
        {
            if (photonEvent.Code == 0) return;
            if (photonEvent.Code == Net.CodeOf("PageSet"))
                ScreenUI.OnPageSet(photonEvent.CustomData);
            else if (photonEvent.Code == Net.CodeOf("TextSet"))
                ScreenUI.OnTextSet(photonEvent.CustomData);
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
            PhotonNetwork.RemoveCallbackTarget(this);
            Harmony?.UnpatchSelf();
        }
    }
}