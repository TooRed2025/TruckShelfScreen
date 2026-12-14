using HarmonyLib;

namespace TruckShelfScreen.Hook
{
    [HarmonyPatch(typeof(ItemManager))]
    public static class ItemManagerHook
    {
        // 每关重建列表后，重新把货架槽位插到最前
        [HarmonyPatch("GetAllItemVolumesInScene")]
        [HarmonyPostfix]
        public static void GetAllItemVolumesInScene()
        {
            if (SemiFunc.IsNotMasterClient()) return;
            if (ShelfSet.Shelf == null) return;
            ShelfSet.Refresh();
        }

        // 这些物品排到最后：合适的先上架，货架还有空位才轮到它们
        [HarmonyPatch("GetPurchasedItems")]
        [HarmonyPostfix]
        public static void GetPurchasedItems(ItemManager __instance)
        {
            ShelfSet.ShelfPriority(__instance);
        }
    }
}