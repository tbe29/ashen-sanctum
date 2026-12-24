using System;
using UnityEngine;

namespace AshenSanctum
{
    [Serializable]
    public class UpgradeOption
    {
        public UpgradeKind Kind;
        public WeaponType WeaponType;
        public RelicType RelicType;
        public int CurrentLevel;
        public int NextLevel;
        public bool IsNewUnlock;
        public string Title;
        public string TagLabel;
        public string Description;
        public Color AccentColor;
    }
}
