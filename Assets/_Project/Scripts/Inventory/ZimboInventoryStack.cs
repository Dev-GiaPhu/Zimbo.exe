using System;
using Unity.Collections;
using Unity.Netcode;

/// <summary>
/// Một stack trong Inventory runtime.
/// Chỉ chứa ID ổn định, không serialize ScriptableObject reference.
/// </summary>
public struct ZimboInventoryStack : INetworkSerializable, IEquatable<ZimboInventoryStack>
{
    public FixedString64Bytes ItemId;
    public int Quantity;

    public ZimboInventoryStack(FixedString64Bytes itemId, int quantity)
    {
        ItemId = itemId;
        Quantity = quantity;
    }

    public bool IsEmpty => ItemId.IsEmpty || Quantity <= 0;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer)
        where T : IReaderWriter
    {
        serializer.SerializeValue(ref ItemId);
        serializer.SerializeValue(ref Quantity);
    }

    public bool Equals(ZimboInventoryStack other)
    {
        return ItemId.Equals(other.ItemId) && Quantity == other.Quantity;
    }

    public override bool Equals(object obj)
    {
        return obj is ZimboInventoryStack other && Equals(other);
    }

    public override int GetHashCode()
    {
        unchecked
        {
            return (ItemId.GetHashCode() * 397) ^ Quantity;
        }
    }
}
