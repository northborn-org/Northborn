using System;
using UnityEngine;

namespace TheNorth
{
    public class AnimationController : MonoBehaviour
    {
        public Animator animator;
        public PlayerController controller;

        public float walkSpeed = 1f;
        public float runSpeed = 3f;
        public float crouchSpeed = 0.5f;
        public float smooth = 8f;

        private float currentSpeed = 0f;

        private bool wasGrounded = true;
        private bool inAirTriggered = false;

        private bool isAttacking = false;

        void Update()
        {
            float inputX = Input.GetAxis("Horizontal");
            float inputY = Input.GetAxis("Vertical");

            bool isRunning = Input.GetKey(KeyCode.LeftShift);
            bool isCrouching = Input.GetKey(KeyCode.LeftControl);

            bool isBlocking = Input.GetMouseButton(1);

            bool isGrounded = controller.IsGrounded;

            animator.SetBool("isCrouching", isCrouching);

            float targetSpeed = 0f;
            if (inputX != 0 || inputY != 0)
            {
                if (isRunning)
                    targetSpeed = runSpeed;
                else if (isCrouching)
                    targetSpeed = crouchSpeed;
                else
                    targetSpeed = walkSpeed;
            }

            // Плавное изменение скорости
            currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, Time.deltaTime * smooth);

            // Передаём скорость в аниматор
            animator.SetFloat("moveX", inputX * currentSpeed);
            animator.SetFloat("moveY", inputY * currentSpeed);


            // Блок (ПКМ - зажатие)
            animator.SetBool("Block", isBlocking);

            // Атака (ЛКМ)
            if (Input.GetMouseButtonDown(0) && !isBlocking)
            {
                animator.SetTrigger("Attack");
                isAttacking = true;
            }

            // отключение дви
            //if (isBlocking)
            //{
            //    currentSpeed = 0;
            //    animator.SetFloat("moveX", 0);
            //    animator.SetFloat("moveY", 0);
            //}

            // Прыжок начинается
            if (wasGrounded && !isGrounded)
            {
                animator.SetTrigger("Takeoff");
                inAirTriggered = false; // ещё не включали InAir
            }

            // В воздухе
            if (!isGrounded && !inAirTriggered)
            {
                animator.SetTrigger("InAir");
                inAirTriggered = true; // больше не триггерим InAir до приземления
            }

            // Приземление
            if (!wasGrounded && isGrounded)
            {
                animator.SetTrigger("Landing");
            }

            wasGrounded = isGrounded;
        }
        public void EndAttack()
        {
            isAttacking = false;
        }
    }
}
