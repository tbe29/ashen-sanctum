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
        public RareCoreType RareCoreType;
        public int ShrineBuffId;
        public int CurrentLevel;
        public int NextLevel;
        public bool IsNewUnlock;
        public bool IsEvolution;
        public string Title;
        public string TagLabel;
        public string SubBadge;
        public string Description;
        public Color AccentColor;
    }
}
