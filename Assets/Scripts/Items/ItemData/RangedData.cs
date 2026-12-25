
using UnityEngine;

namespace TheNorth.Items
{
    [CreateAssetMenu(fileName = "NewRangedWeapon", menuName = "The North/Inventory/Ranged Weapon Data", order = 1)]
    public sealed class RangedData : WeaponData
    {
        [Header("Ranged Data")]
        [SerializeField] private GameObject _projectilePrefab;
        [SerializeField] private float _projectileForce;
        public GameObject ProjectilePrefab => _projectilePrefab;
        public float ProjectileForce => _projectileForce;
    }
}
