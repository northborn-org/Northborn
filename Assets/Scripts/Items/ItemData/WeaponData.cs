using UnityEngine;

namespace TheNorth.Items
{
    [CreateAssetMenu(
        fileName = "NewWeapon",
        menuName = "The North/Inventory/Weapon Data",
        order = 1)]
    public class WeaponData : ItemData
    {
        [Header("Weapon Data")]
        [SerializeField] protected int _damage;
        [SerializeField] protected float _delay;
        [SerializeField] protected float _distance;
        [SerializeField] protected float _speed;
        [SerializeField] protected LayerMask _layer;
        [SerializeField] protected GameObject _hitEffect;
        [SerializeField] protected AudioClip _hit;
        [SerializeField] protected AudioClip _swing;
        [SerializeField] protected bool _isRanged;

        [Header("Cone Attack Settings")]
        [SerializeField, Range(0f, 90f)]
        protected float _coneAngle = 60f;

        [SerializeField, Min(0)]
        protected int _additionalRays = 16;

        [Header("Ближний бой")]

        [Tooltip("Расход выносливости на один удар")]
        [SerializeField, Min(0f)]
        private float _attackStaminaCost = 15f;

        [Tooltip("Дистанция выпада в метрах")]
        [SerializeField, Min(0f)]
        private float _lungeDistance = 1f;

        [Tooltip("Время от начала атаки до начала выпада")]
        [SerializeField, Min(0f)]
        private float _lungeDelay = 0.4f;

        [Tooltip("Продолжительность выпада в секундах")]
        [SerializeField, Min(0.01f)]
        private float _lungeDuration = 0.3f;

        [Tooltip("Полная продолжительность атаки с восстановлением")]
        [SerializeField, Min(0.01f)]
        private float _attackDuration = 2.3f;

        [Tooltip("Дополнительный урон по выносливости противника")]
        [SerializeField, Min(0f)]
        private float _staminaDamage = 0f;

        public int Damage => _damage;
        public float Delay => _delay;
        public float Distance => _distance;
        public float Speed => _speed;
        public LayerMask Layer => _layer;
        public GameObject HitEffect => _hitEffect;
        public AudioClip Hit => _hit;
        public AudioClip Swing => _swing;
        public float ConeAngle => _coneAngle;
        public int AdditionalRays => _additionalRays;
        public bool IsRanged => _isRanged;

        public float AttackStaminaCost => _attackStaminaCost;
        public float LungeDistance => _lungeDistance;
        public float LungeDelay => _lungeDelay;
        public float LungeDuration => _lungeDuration;
        public float AttackDuration => _attackDuration;
        public float StaminaDamage => _staminaDamage;

        protected override void Reset()
        {
            _idName = "item_weapon_";
        }
    }
}