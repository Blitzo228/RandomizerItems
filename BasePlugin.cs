using BepInEx;
using HarmonyLib;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace RandomizerItems
{
    [BepInPlugin("blitzo.baldiremaster.randomitems", "Random Items All Styles", "1.0.0")]
    public class RandomItemsPlugin : BaseUnityPlugin
    {
        private static List<ItemObject>? itemList = null;
        private static List<float>? weights = null;
        private static readonly Items[] excluded = { Items.NanaPeel, Items.Football, Items.FidgetSpinner };
        private static bool itemsLoaded = false;

        private static readonly Dictionary<Items, float> itemWeights = new Dictionary<Items, float>
        {
            { Items.Teleporter, 0.11f },
            { Items.PortalPoster, 0.13f },
            { Items.GrapplingHook, 0.12f },
            { Items.Apple, 0.09f },
            { Items.Bsoda, 0.3f },
            { Items.Nametag, 0.25f },
            { Items.ChalkEraser, 0.3f },
            { Items.DoorLock, 0.21f },
            { Items.Scissors, 0.29f },
            { Items.DetentionKey, 0.33f },
            { Items.Wd40, 0.31f },
            { Items.AlarmClock, 0.267f },
            { Items.Quarter, 0.36f },
            { Items.ZestyBar, 0.35f },
            { Items.Boots, 0.199f },
            { Items.PrincipalWhistle, 0.13f },
            { Items.Tape, 0.14f },
        };

        private void Awake()
        {
            var harmony = new Harmony("blitzo.baldiremaster.randomitems");
            harmony.PatchAll();
        }

        private static void EnsureItemsLoaded()
        {
            if (itemsLoaded) return;
            var allItems = Resources.FindObjectsOfTypeAll<ItemObject>()
                .Where(i => i != null && i.itemType != Items.None && !excluded.Contains(i.itemType))
                .ToList();

            itemList = new List<ItemObject>();
            weights = new List<float>();
            foreach (var item in allItems)
            {
                float weight = 1.0f;
                if (itemWeights.TryGetValue(item.itemType, out float customWeight))
                    weight = customWeight;
                itemList.Add(item);
                weights.Add(weight);
            }
            itemsLoaded = true;
        }

        private static ClassicStyle GetCurrentStyle()
        {
            try
            {
                var core = Singleton<CoreGameManager>.Instance;
                if (core == null) return ClassicStyle.Null;
                var sceneObj = core.sceneObject;
                if (sceneObj == null) return ClassicStyle.Null;
                var field = sceneObj.GetType().GetField("style", BindingFlags.Public | BindingFlags.Instance);
                if (field != null)
                    return (ClassicStyle)field.GetValue(sceneObj);
                var prop = sceneObj.GetType().GetProperty("style", BindingFlags.Public | BindingFlags.Instance);
                if (prop != null)
                    return (ClassicStyle)prop.GetValue(sceneObj, null);
            }
            catch { }
            return ClassicStyle.Null;
        }

        private static ItemObject? GetRandomItem()
        {
            EnsureItemsLoaded();
            if (itemList == null || itemList.Count == 0) return null;

            ClassicStyle currentStyle = GetCurrentStyle();

            List<ItemObject> tempItems = new List<ItemObject>();
            List<float> tempWeights = new List<float>();
            for (int i = 0; i < itemList.Count; i++)
            {
                if (currentStyle == ClassicStyle.Null &&
                    (itemList[i].itemType == Items.DetentionKey || itemList[i].itemType == Items.Scissors || itemList[i].itemType == Items.Nametag || itemList[i].itemType == Items.Boots || itemList[i].itemType == Items.Apple))
                    continue;
                tempItems.Add(itemList[i]);
                tempWeights.Add(weights[i]);
            }

            if (tempItems.Count == 0) return null;

            float totalWeight = 0f;
            foreach (var w in tempWeights)
                totalWeight += w;

            float random = Random.Range(0f, totalWeight);
            float cumulative = 0f;
            for (int i = 0; i < tempItems.Count; i++)
            {
                cumulative += tempWeights[i];
                if (random <= cumulative)
                    return tempItems[i];
            }
            return tempItems[tempItems.Count - 1];
        }

        [HarmonyPatch(typeof(Pickup))]
        [HarmonyPatch("Clicked", new[] { typeof(int) })]
        public static class PickupClickedPatch
        {
            static bool Prefix(Pickup __instance, int player)
            {
                var pm = Singleton<CoreGameManager>.Instance.GetPlayer(player);
                if (pm == null) return true;

                if (pm.itm.InventoryFull())
                    return false;

                var randomItem = GetRandomItem();
                if (randomItem != null)
                {
                    __instance.item = randomItem;
                    if (__instance.itemSprite != null)
                        __instance.itemSprite.sprite = randomItem.itemSpriteLarge;
                    __instance.transform.name = "Item_" + randomItem.itemType;
                }
                return true;
            }
        }
    }
}