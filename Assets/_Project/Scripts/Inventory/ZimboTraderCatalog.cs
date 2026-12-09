using System;
using System.Collections.Generic;
using UnityEngine;

// Danh sách hàng của máy bán hàng (Trader). Đặt trong Resources để tự tải
[CreateAssetMenu(fileName = "ZimboTraderCatalog", menuName = "Zimbo/Trader/Catalog")]
public sealed class ZimboTraderCatalog : ScriptableObject
{
    public const string ResourcePath = "ZimboTraderCatalog";

    [Serializable]
    public sealed class Offer
    {
        [Tooltip("Vật phẩm bán.")]
        public ZimboItemDefinition item;

        [Tooltip("Số lượng mỗi lần mua")]
        [Min(1)] public int amount = 1;

        [Tooltip("Giá (tiền).")]
        [Min(0)] public int price = 10;
    }

    [SerializeField] private List<Offer> offers = new List<Offer>();

    public IReadOnlyList<Offer> Offers => offers;

    private static ZimboTraderCatalog cached;
    
    public static ZimboTraderCatalog Load()
    {
        if (!cached) cached = Resources.Load<ZimboTraderCatalog>(ResourcePath);
        return cached;
    }
}