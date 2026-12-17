using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace TruckShelfScreen
{
    internal static class ShelfSet
    {
        private static AssetBundle bundle;
        private static bool tried;

        private static readonly Vector3 LocalPos = new(-24.03f, -3.133f, 1.095f);
        private static readonly Vector3 LocalEuler = new(-90f, -90f, 0f);
        private static readonly Vector3 ScreenLocalPos = new(-24.109f, 3.771f, -0.285f);
        private static readonly Vector3 ScreenLocalEuler = new(90f, 90f, 0f);

        internal static Transform Screen;
        internal static Transform Shelf;

        internal static void Start(StartRoom room)
        {
            var mesh = FindTruckMesh(room.transform);
            if (mesh == null) return;
            Main.BugLog("Truck mesh found");

            TruckShelf(mesh);
            MountScreen(mesh);
        }

        private static void TruckShelf(Transform mesh)
        {
            if (!Main.EnableShelf.Value) return;
            if (!SemiFunc.RunIsLevel() && !SemiFunc.RunIsLobby()) return;
            if (mesh.Find("__TruckShelf") != null) return;

            var prefab = LoadAsset<GameObject>("货物架");
            if (prefab == null) return;

            var shelf = Object.Instantiate(prefab, mesh);
            shelf.name = "__TruckShelf";
            shelf.transform.localPosition = LocalPos;
            shelf.transform.localEulerAngles = LocalEuler;
            Shelf = shelf.transform;
            Refresh();
            Main.BugLog($"Shelf mounted to {mesh.name}");
        }

        private static void MountScreen(Transform mesh)
        {
            if (!SemiFunc.RunIsLevel() && !SemiFunc.RunIsShop()) return;
            if (mesh.Find("__TruckScreen") != null) return;

            var prefab = LoadAsset<GameObject>("屏幕");
            if (prefab == null) return;

            var screen = Object.Instantiate(prefab, mesh);
            screen.name = "__TruckScreen";
            screen.transform.localPosition = ScreenLocalPos;
            screen.transform.localEulerAngles = ScreenLocalEuler;
            Screen = screen.transform;

            ScreenUI.Bind(screen);
            Main.BugLog($"Screen mounted to {mesh.name}");
        }

        private static Transform FindTruckMesh(Transform startRoom)
        {
            var interior = startRoom.GetComponentsInChildren<Transform>(true)
                                    .FirstOrDefault(t => t.name == "Truck Interior");
            return interior?.parent;
        }

        private static bool EnsureBundle()
        {
            if (bundle != null) return true;
            if (tried) return false;
            tried = true;

            var dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            var path = Path.Combine(dir, "truckshelf");
            if (!File.Exists(path))
            {
                Main.Log.LogError("truckshelf bundle not found: " + path);
                return false;
            }
            bundle = AssetBundle.LoadFromFile(path);
            return bundle != null;
        }

        private static T LoadAsset<T>(string assetName) where T : Object
        {
            if (!EnsureBundle()) return null;
            var asset = bundle.LoadAsset<T>(assetName);
            if (asset == null) Main.BugLog("Asset not found in bundle: " + assetName);
            return asset;
        }

        public static readonly HashSet<string> LowPriority =
        [
            "Leaf Blower",
            "Inflatable Hammer",
            "Semibot Walkies",
            "Extraction Tracker",
            "Valuable Tracker",
            "C.A.R.T. Cannon",
            "C.A.R.T. Laser",
            "Phase Bridge",
            "Duck Bucket",
        ];

        internal static void Refresh()
        {
            if (Shelf == null) return;

            var volumes = Shelf.GetComponentsInChildren<ItemVolume>(true);
            if (volumes.Length == 0)
            {
                Main.BugLog("No ItemVolume slots on the shelf, items will spawn at vanilla positions");
                return;
            }

            PushToFront(volumes);
        }

        private static void PushToFront(ItemVolume[] volumes)
        {
            var list = ItemManager.instance.itemVolumes;

            var mineSet = new HashSet<ItemVolume>(volumes);
            list.RemoveAll(mineSet.Contains);
            list.InsertRange(0, volumes);

            Main.BugLog($"Shelf slots inserted, items will spawn here first");
        }

        public static void ShelfPriority(ItemManager manager)
        {
            if (Shelf == null) return;
            var list = manager.purchasedItems;
            if (list.Count < 2) return;

            var rest = new List<Item>(list.Count);
            var low = new List<Item>();

            foreach (var item in list)
            {
                if (item != null && !string.IsNullOrEmpty(item.itemName) &&
                    LowPriority.Contains(item.itemName.Trim()))
                    low.Add(item);
                else
                    rest.Add(item);
            }

            if (low.Count == 0) return;

            list.Clear();
            list.AddRange(rest);
            list.AddRange(low);

            Main.BugLog($"Low priority items moved to the back: {low.Count} ({string.Join(", ", low.ConvertAll(i => i.itemName))})");
        }
    }
}