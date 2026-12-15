using UnityEngine;
using TheNorth.Items;

namespace TheNorth
{
    public class BowVisualController : MonoBehaviour
    {
        [SerializeField] private Weapon weapon;
        [SerializeField] private WeaponData bowData;
        [SerializeField] private GameObject bowObject;

        private void OnEnable()
        {
            if (weapon != null)
                weapon.WeaponChanged += OnWeaponChanged;

            UpdateBowVisual();
        }

        private void OnDisable()
        {
            if (weapon != null)
                weapon.WeaponChanged -= OnWeaponChanged;
        }

        private void OnWeaponChanged(WeaponData newWeapon)
        {
            UpdateBowVisual();
        }

        private void UpdateBowVisual()
        {
            if (weapon == null || bowObject == null)
                return;

            bool hasBow = weapon.WeaponData == bowData;
            bowObject.SetActive(hasBow);
        }
    }
}
