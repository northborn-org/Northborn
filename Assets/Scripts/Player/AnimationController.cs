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

            animator.SetBool("isRunning", isRunning);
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

            // ������� ��������� ��������
            currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, Time.deltaTime * smooth);

            // ������� �������� � ��������
            animator.SetFloat("moveX", inputX * currentSpeed);
            animator.SetFloat("moveY", inputY * currentSpeed);


            // ���� (��� - �������)
            animator.SetBool("Block", isBlocking);

            // ����� (���)
            if (Input.GetMouseButtonDown(0) && !isBlocking)
            {
                animator.SetTrigger("Attack");
                isAttacking = true;
            }

            // ���������� ���
            //if (isBlocking)
            //{
            //    currentSpeed = 0;
            //    animator.SetFloat("moveX", 0);
            //    animator.SetFloat("moveY", 0);
            //}

            // ������ ����������
            if (wasGrounded && !isGrounded)
            {
                animator.SetTrigger("Takeoff");
                inAirTriggered = false; // ��� �� �������� InAir
            }

            // � �������
            if (!isGrounded && !inAirTriggered)
            {
                animator.SetTrigger("InAir");
                inAirTriggered = true; // ������ �� ��������� InAir �� �����������
            }

            // �����������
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
