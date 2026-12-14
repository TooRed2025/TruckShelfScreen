using HarmonyLib;

namespace TruckShelfScreen.Hook
{
    [HarmonyPatch(typeof(StartRoom))]
    public static class StartRoomHook
    {
        [HarmonyPatch("Start")]
        [HarmonyPostfix]
        public static void Start(StartRoom __instance)
        {
            ShelfSet.Start(__instance);
        }
    }
}