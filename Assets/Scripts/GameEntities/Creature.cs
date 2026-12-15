using System;
using NaughtyAttributes;
using TheNorth.Items;
using UnityEngine;

namespace TheNorth.GameEntities
{
    public enum CreatureKind
    {
        Default,
        Animal,
        Human,
        Undead,
    }

    [RequireComponent(typeof(Weapon))]
    public class Creature : GameEntity
    {
        [HorizontalLine(color: EColor.Red)]
        [Header("Creature Settings")]
        [SerializeField] protected CreatureKind _kind = CreatureKind.Default;
        [SerializeField] protected Transform _eyes;
        [SerializeField] protected bool _isArmed = true;
        [SerializeField] protected Weapon _weapon;
        [SerializeField] protected Transform _weaponPivot;
        [SerializeField] private Inventory _startInventory = new();
        [SerializeField] private bool _isLogTryAttack = false;

        [Header("Dynamic Fields")]
        [SerializeField, ReadOnly] protected Inventory _inventory = new();

        private GameObject _instantiatedWeapon;

        public event Action<bool> Armed;
        public event Action Attacked;

        public CreatureKind Kind => _kind;
        public Transform Eyes => _eyes;
        public Transform AttackSource => _eyes;
        public bool IsArmed => _isArmed;
        public Weapon Weapon => _weapon;
        public Transform WeaponPivot => _weaponPivot;
        public Inventory Inventory => _inventory;

        void OnEnable()
        {
            _inventory.EquipmentChanged += OnEquipmentChanged;
        }
        void OnDisable()
        {
            _inventory.EquipmentChanged -= OnEquipmentChanged;
        }
        void Start()
        {
            foreach (InventoryItem item in _startInventory.Container)
            {
                if (item.ItemData != null)
                    _inventory.AddItem(item);
            }
            _inventory.EquipPrimary(_startInventory.Equipment.PrimaryWeaponSlot);
            _inventory.EquipSecondary(_startInventory.Equipment.SecondaryWeaponSlot);
            _inventory.EquipHelmet(_startInventory.Equipment.HelmetSlot);
            _inventory.EquipArmor(_startInventory.Equipment.ArmorSlot);
        }
        void OnDrawGizmosSelected()
        {
            if (!_isArmed || !_weapon.WeaponData)
                return;

            var ray = new Ray(_eyes.position, _eyes.forward);
            bool isHit = Physics.Raycast(ray, out var hitInfo, _weapon.WeaponData.Distance);

            Gizmos.color = Color.red;
            Gizmos.DrawRay(_eyes.position, _eyes.forward * _weapon.WeaponData.Distance);

            if (isHit)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawSphere(hitInfo.point, Math.Clamp(1f / hitInfo.distance, 0.1f, 0.2f));
            }
        }

        public virtual bool TryAttack()
        {
            return TryAttack(_eyes);
        }
        public virtual bool TryAttack(Transform attackSource)
        {
            if (!_weapon.HasWeapon)
                return false;
            if (!_weapon.IsAllowsAttack)
                return false;

            // TODO: Use animator
            bool isHit = _weapon.Hit(attackSource.position, attackSource.forward, out RaycastHit hitInfo);
            if (isHit)
            {
                bool isHittedGameEntity = hitInfo.collider.TryGetComponent(out GameEntity hittedEntity);
                if (isHittedGameEntity)
                    hittedEntity.TakeDamage(this, _weapon.WeaponData.Damage);

                if (_isLogTryAttack)
                    LogTryAttack(hitInfo.collider.gameObject);
            }
            Attacked?.Invoke();

            return true;
        }

        // Новый вариант для выстрела с заданной скоростью.
        public bool TryAttack(float projectileSpeed)
        {
            return TryAttackInternal(_eyes, projectileSpeed);
        }

        // Общая логика выполнения атаки.
        private bool TryAttackInternal(Transform attackSource, float? projectileSpeed)
        {
            if (!_weapon.HasWeapon)
                return false;

            if (!_weapon.IsAllowsAttack)
                return false;

            bool isHit = _weapon.Hit(
                attackSource.position,
                attackSource.forward,
                out RaycastHit hitInfo,
                projectileSpeed
            );

            if (isHit)
            {
                bool isHittedGameEntity =
                    hitInfo.collider.TryGetComponent(out GameEntity hittedEntity);

                if (isHittedGameEntity)
                    hittedEntity.TakeDamage(this, _weapon.WeaponData.Damage);

                if (_isLogTryAttack)
                    LogTryAttack(hitInfo.collider.gameObject);
            }

            Attacked?.Invoke();

            return true;
        }
        public void ArmWeapon(bool isArmed)
        {
            _isArmed = isArmed;
            Armed?.Invoke(isArmed);
        }

        protected override int CalculateTakenDamage(int pureDamage)
        {
            float reflectedDamage = pureDamage * ((Resistance * ( 1 + _inventory.Equipment.Protection)) / 100.0f);
            return pureDamage - Mathf.FloorToInt(reflectedDamage);
        }

        private void LogTryAttack(UnityEngine.Object hittedObject)
        {
            string message = $"<b>{gameObject.name}</b>{{{gameObject.GetInstanceID()}}} attacked <b>{hittedObject.name}</b>{{{hittedObject.GetInstanceID()}}}";
            Debug.Log(message);
        }

        private void OnEquipmentChanged()
        {
            if (_instantiatedWeapon != null)
                Destroy(_instantiatedWeapon);

            _weapon.WeaponData = _inventory.Equipment.PrimaryWeaponSlot;
            //было(добавила проверку наличия модели - если ее нет, не создается модель)
            //_instantiatedWeapon = _weapon.WeaponData != null ? Instantiate(_weapon.WeaponData.Model, _weaponPivot) : null;
            _instantiatedWeapon = _weapon.WeaponData != null && _weapon.WeaponData.Model != null
                ? Instantiate(_weapon.WeaponData.Model, _weaponPivot): null;
        }
    }
}
