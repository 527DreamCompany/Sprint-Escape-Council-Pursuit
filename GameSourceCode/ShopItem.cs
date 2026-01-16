using UnityEngine;

/// <summary>
/// 商店物品数据类
/// </summary>
[System.Serializable]
public class ShopItem
{
    public string itemName; // 物品名称（如：速度）
    public float currentValue; // 当前值（如：1.0）
    public float incrementValue; // 增量值（如：0.2）
    public int costPerUpgrade; // 每次升级消耗的金币（默认1）
    
    public ShopItem(string name, float initialValue, float increment, int cost = 1)
    {
        itemName = name;
        currentValue = initialValue;
        incrementValue = increment;
        costPerUpgrade = cost;
    }
}

