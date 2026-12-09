using System.Collections.Generic;
using UnityEngine;

namespace ButcherHero.Config
{
    [CreateAssetMenu(fileName = "EquipmentDatabaseSO", menuName = "Butcher Hero/Configs/03 Equipment Database (65 Items)")]
    public class EquipmentDatabaseSO : ScriptableObject
    {
        public EquipmentSummary summary = new EquipmentSummary();
        public List<WeaponArchetypeEntry> archetypes = new List<WeaponArchetypeEntry>();
        public List<LegendaryTierCurveEntry> legendary_tier_curve = new List<LegendaryTierCurveEntry>();
        public List<WeaponItemEntry> weapons = new List<WeaponItemEntry>();
        public List<HelmetItemEntry> helmets = new List<HelmetItemEntry>();
        public List<ShieldItemEntry> shields = new List<ShieldItemEntry>();
        public List<AccessoryItemEntry> accessories = new List<AccessoryItemEntry>();

        public WeaponItemEntry GetWeapon(string itemId) => weapons.Find(w => w.item_id == itemId);
        public HelmetItemEntry GetHelmet(string itemId) => helmets.Find(h => h.item_id == itemId);
        public ShieldItemEntry GetShield(string itemId) => shields.Find(s => s.item_id == itemId);
        public AccessoryItemEntry GetAccessory(string itemId) => accessories.Find(a => a.item_id == itemId);
    }
}
