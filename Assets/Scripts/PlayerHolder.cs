//using System.Collections.Generic;
//using UnityEngine;

//public class PlayerHolder : MonoBehaviour
//{
//    [Header("Held Items")]
//    public List<ItemData> heldItems = new List<ItemData>();

//    public ItemData LatestHeldItem => heldItems.Count > 0 ? heldItems[heldItems.Count - 1] : null;

//    public void HoldItem(ItemData newItem)
//    {
//        if (newItem == null) return;

//        if (!HasItem(newItem))
//        {
//            heldItems.Add(newItem);
//        }
//    }

//    public bool HasItem(ItemData targetItem)
//    {
//        if (targetItem == null) return true;

//        foreach (ItemData item in heldItems)
//        {
//            if (item == null) continue;

//            if (item == targetItem) return true;

//            if (!string.IsNullOrWhiteSpace(targetItem.itemId) &&
//                string.Equals(item.itemId?.Trim(), targetItem.itemId?.Trim(), System.StringComparison.OrdinalIgnoreCase))
//            {
//                return true;
//            }
//        }

//        return false;
//    }

//    public bool HasAllItems(List<ItemData> requiredItems)
//    {
//        if (requiredItems == null || requiredItems.Count == 0) return true;

//        foreach (ItemData req in requiredItems)
//        {
//            if (req == null) continue;
//            if (!HasItem(req)) return false;
//        }

//        return true;
//    }
//}