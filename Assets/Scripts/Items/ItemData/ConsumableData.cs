using UnityEngine;

namespace TheNorth.Items
{
    [CreateAssetMenu(fileName = "NewConsumable", menuName = "The North/Inventory/Consumable Data", order = 2)]
    public class ConsumableData : ItemData
    {
        [Header("Consumable Data")]
        [SerializeField] protected float _value;
        [SerializeField] protected float _cooldown;
        [SerializeField] protected float _speed;
        [SerializeField] protected GameObject _useEffect;
        [SerializeField] protected AudioClip _useSound;

        public float Value => _value;
        public float Cooldown => _cooldown;
        public float Speed => _speed;
        public GameObject UseEffect => _useEffect;
        public AudioClip UseSound => _useSound;

        protected override void Reset()
        {
            _idName = "item_consumable_";
        }
    }
}
