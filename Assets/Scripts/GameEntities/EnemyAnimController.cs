using UnityEngine;
using System.Collections;

namespace TheNorth
{
    public class EnemyAnimController : MonoBehaviour
    {
        [field: SerializeField] private Transform player;
        [field: SerializeField] private Animator animator;

        [field: SerializeField] private float attackDistance = 3f; // расстояние между игроком и врагом для начала атаки
        [field: SerializeField] private float attackDuration = 1.4f; // длительность анимации
        [field: SerializeField] private float attackCooldown = 1.8f;

        private bool isAttacking = false;
        private float cooldownTimer = 0f;
        

        void Update()
        {
            cooldownTimer += Time.deltaTime;

            float distance = Vector3.Distance(transform.position, player.position);

            // если уже атакуем — ничего не делаем
            if (isAttacking)
                return;

            // обычная анимация движения (очень простая)
            float speed = (transform.position - GetLastPosition()).magnitude / Time.deltaTime;
            animator.SetFloat("Speed", speed);

            SavePosition();

            // запуск атаки
            if (distance <= attackDistance && cooldownTimer >= attackCooldown)
            {
                StartCoroutine(AttackCoroutine());
            }
        }

        // сама атака
        IEnumerator AttackCoroutine()
        {
            isAttacking = true;
            cooldownTimer = 0f;

            // останавливаем любые переходы движения
            animator.SetFloat("Speed", 0);

            // запускаем атаку
            animator.Play("Attack", 0, 0f);

            // ждём пока анимация проиграется
            yield return new WaitForSeconds(attackDuration);

            isAttacking = false;
        }

        // простое хранение позиции
        private Vector3 lastPosition;

        Vector3 GetLastPosition()
        {
            return lastPosition;
        }

        void SavePosition()
        {
            lastPosition = transform.position;
        }
    }
}

