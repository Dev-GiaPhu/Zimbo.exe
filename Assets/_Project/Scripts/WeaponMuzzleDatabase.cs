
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
        [Tooltip("WeaponData ma bo vi tri dau nong nay thuoc ve.")]
        public WeaponData weapon;

        [Tooltip("Vi tri MuzzlePoint khi sprite huong Up.")]
        public Vector3 up;

        [Tooltip("Vi tri MuzzlePoint khi sprite huong Down.")]
        public Vector3 down;

        [Tooltip("Vi tri MuzzlePoint khi sprite huong Left.")]
        public Vector3 left;

        [Tooltip("Vi tri MuzzlePoint khi sprite huong Right.")]
        public Vector3 right;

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

        if (!weapon)
            return false;

        foreach (WeaponEntry entry in weapons)
        {
            if (entry != null && entry.weapon == weapon)
            {
                position = entry.Get(direction);
                return true;
            }
        }

        return false;
    }

    public void SetPosition(
        WeaponData weapon,
        string direction,
        Vector3 position)
    {
        if (!weapon)
            return;

        foreach (WeaponEntry entry in weapons)
        {
            if (entry != null && entry.weapon == weapon)
            {
                entry.Set(direction, position);
                return;
            }
        }

        WeaponEntry newEntry = new WeaponEntry();
        newEntry.weapon = weapon;
        newEntry.Set(direction, position);

        weapons.Add(newEntry);
    }
}
