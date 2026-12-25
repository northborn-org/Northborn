using UnityEngine;
using TheNorth.GameEntities;

namespace TheNorth
{
    public class CombanAnimController : MonoBehaviour
    {
        public Animator animator;

        private PlayerEntity _player;
        private MeleeAttackController _meleeController;

        private void Awake()
        {
            _player = GetComponentInParent<PlayerEntity>();

            _meleeController =
                GetComponentInParent<MeleeAttackController>();

            if (_meleeController == null)
            {
                Debug.LogError(
                    "Не найден MeleeAttackController!",
                    this);
            }
        }

        private void Update()
        {
            if (animator == null ||
                _player == null ||
                _meleeController == null)
                return;

            var weapon = _player.Weapon;

            if (_meleeController.IsAttacking)
            {
                animator.SetBool("Block", false);
                return;
            }

            // Проверяем наличие оружия ближнего боя.
            if (weapon == null ||
                !weapon.HasWeapon ||
                weapon.WeaponData == null ||
                weapon.WeaponData.IsRanged)
            {
                animator.SetBool("Block", false);
                animator.ResetTrigger("Attack");
                return;
            }

            animator.SetBool(
                "Block",
                _player.IsBlocking);

            if (!_player.CanStartMeleeAttack)
                return;

            if (Input.GetMouseButton(1))
                return;

            // Запуск атаки.
            if (Input.GetMouseButtonDown(0))
            {
                if (_meleeController.TryStartAttack())
                {
                    animator.SetBool("Block", false);
                    animator.SetTrigger("Attack");
                }
            }
        }

        // Событие на 26-м кадре анимации.
        public void ApplyAttackHit()
        {
            if (_meleeController == null)
                return;

            _meleeController.ApplyAttackHit();
        }

        // Сохраняем существующее событие анимации.
        // Восстановление контролируется MeleeAttackController.
        public void EndAttack()
        {
        }
    }
}