using UnityEngine;

namespace TheNorth.Items
{
    [CreateAssetMenu(fileName = "NewArmor", menuName = "The North/Inventory/Armor Data", order = 1)]
    public class ArmorData : ItemData
    {
        [Header("Weapon Data")]
        [SerializeField] protected int _protection;
        [SerializeField] protected GameObject _impactEffect;
        [SerializeField] protected AudioClip _impactSound;

        public int Protection => _protection;
        public GameObject ImpactEffect => _impactEffect;
        public AudioClip ImpactSound => _impactSound;

        protected override void Reset()
        {
            _idName = "item_armor_";
        }
    }
}
