
using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "ZimboWeaponMuzzles",
    menuName = "Zimbo/Weapon Muzzle Database"
)]
public class WeaponMuzzleDatabase : ScriptableObject
{
    [Serializable]
    public class WeaponEntry
    {
        [Tooltip("WeaponData sở hữu bộ thông số này.")]
        public WeaponData weapon;

        [Header("Vị trí MuzzlePoint")]

        [Tooltip("Vị trí đầu nòng khi hướng Up.")]
        public Vector3 up;

        [Tooltip("Vị trí đầu nòng khi hướng Down.")]
        public Vector3 down;

        [Tooltip("Vị trí đầu nòng khi hướng Left.")]
        public Vector3 left;

        [Tooltip("Vị trí đầu nòng khi hướng Right.")]
        public Vector3 right;

        [Header("Góc xoay Muzzle Flash")]

        [Tooltip(
            "Rotation X/Y/Z của Fire khi hướng Up.\n" +
            "Được cộng tương đối với góc gốc của Fire Prefab."
        )]
        public Vector3 upFlashRotation;

        [Tooltip(
            "Rotation X/Y/Z của Fire khi hướng Down.\n" +
            "Được cộng tương đối với góc gốc của Fire Prefab."
        )]
        public Vector3 downFlashRotation;

        [Tooltip(
            "Rotation X/Y/Z của Fire khi hướng Left.\n" +
            "Được cộng tương đối với góc gốc của Fire Prefab."
        )]
        public Vector3 leftFlashRotation;

        [Tooltip(
            "Rotation X/Y/Z của Fire khi hướng Right.\n" +
            "Được cộng tương đối với góc gốc của Fire Prefab."
        )]
        public Vector3 rightFlashRotation;

        public Vector3 Get(string direction)
        {
            switch (direction)
            {
                case "Up": return up;
                case "Down": return down;
                case "Left": return left;
                case "Right": return right;
                default: return Vector3.zero;
            }
        }

        public void Set(string direction, Vector3 value)
        {
            switch (direction)
            {
                case "Up": up = value; break;
                case "Down": down = value; break;
                case "Left": left = value; break;
                case "Right": right = value; break;
            }
        }

        public Vector3 GetFlashRotation(string direction)
        {
            switch (direction)
            {
                case "Up": return upFlashRotation;
                case "Down": return downFlashRotation;
                case "Left": return leftFlashRotation;
                case "Right": return rightFlashRotation;
                default: return Vector3.zero;
            }
        }

        public void SetFlashRotation(
            string direction,
            Vector3 rotation)
        {
            switch (direction)
            {
                case "Up":
                    upFlashRotation = rotation;
                    break;

                case "Down":
                    downFlashRotation = rotation;
                    break;

                case "Left":
                    leftFlashRotation = rotation;
                    break;

                case "Right":
                    rightFlashRotation = rotation;
                    break;
            }
        }
    }

    [SerializeField]
    private List<WeaponEntry> weapons =
        new List<WeaponEntry>();

    public bool TryGetPosition(
        WeaponData weapon,
        string direction,
        out Vector3 position)
    {
        position = Vector3.zero;

        WeaponEntry entry = FindEntry(weapon);

        if (entry == null)
            return false;

        position = entry.Get(direction);
        return true;
    }

    public void SetPosition(
        WeaponData weapon,
        string direction,
        Vector3 position)
    {
        if (!weapon || !IsValidDirection(direction))
            return;

        WeaponEntry entry = GetOrCreateEntry(weapon);
        entry.Set(direction, position);
    }

    public bool TryGetFlashRotation(
        WeaponData weapon,
        string direction,
        out Vector3 rotation)
    {
        rotation = Vector3.zero;

        if (!IsValidDirection(direction))
            return false;

        WeaponEntry entry = FindEntry(weapon);

        if (entry == null)
            return false;

        rotation = entry.GetFlashRotation(direction);
        return true;
    }

    public void SetFlashRotation(
        WeaponData weapon,
        string direction,
        Vector3 rotation)
    {
        if (!weapon || !IsValidDirection(direction))
            return;

        WeaponEntry entry = GetOrCreateEntry(weapon);
        entry.SetFlashRotation(direction, rotation);
    }

    private WeaponEntry FindEntry(WeaponData weapon)
    {
        if (!weapon)
            return null;

        foreach (WeaponEntry entry in weapons)
        {
            if (entry != null && entry.weapon == weapon)
                return entry;
        }

        return null;
    }

    private WeaponEntry GetOrCreateEntry(WeaponData weapon)
    {
        WeaponEntry existing = FindEntry(weapon);

        if (existing != null)
            return existing;

        WeaponEntry entry = new WeaponEntry
        {
            weapon = weapon
        };

        weapons.Add(entry);
        return entry;
    }

    private static bool IsValidDirection(string direction)
    {
        return direction == "Up" ||
               direction == "Down" ||
               direction == "Left" ||
               direction == "Right";
    }
}
