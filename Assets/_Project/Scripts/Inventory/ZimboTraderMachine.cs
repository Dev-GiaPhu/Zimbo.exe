using System.Collections.Generic;
using UnityEngine;

// Đánh dấu một máy bán hàng (Trader) trong Chunk
// Không cần NetworkObject: Chunk giống nhau trên mọi máy
// Server chỉ kiểm tra Player có đứng gần một máy hay không
[DisallowMultipleComponent]
public sealed class ZimboTraderMachine : MonoBehaviour
{
    private static readonly List<ZimboTraderMachine> active = new List<ZimboTraderMachine>();

    [SerializeField] private string displayName = "Vending Machine";

    [Tooltip("Cộng thêm vào bán kính nhặt đồ của Player")]
    [Min(0f)] [SerializeField] private float interactionPadding = 0.8f;

    public string DisplayName => displayName;

    private void OnEnable() { if (!active.Contains(this)) active.Add(this); }
    private void OnDisable() { active.Remove(this); }

    public static ZimboTraderMachine FindNearest(Vector3 position, float radius)
    {
        ZimboTraderMachine best = null;
        float bestSqr = float.MaxValue;

        foreach (ZimboTraderMachine m in active)
        {
            if (!m || !m.isActiveAndEnabled) continue;
            
            Vector3 d = m.transform.position - position;
            d.y = 0f;
            float limit = radius + m.interactionPadding;
            float sqr = d.sqrMagnitude;

            if (sqr <= limit * limit && sqr < bestSqr)
            {
                best = m;
                bestSqr = sqr;
            }
        }

        return best;
    }
}