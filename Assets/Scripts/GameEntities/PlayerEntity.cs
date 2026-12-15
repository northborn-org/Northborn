using NaughtyAttributes;
using System.Collections;
using TheNorth.Dialogue;
using UnityEngine;
using Zenject;

namespace TheNorth.GameEntities
{
    public class PlayerEntity : Character
    {
        [HorizontalLine(color: EColor.Green)]
        [Header("PlayerEntity Settings")]
        [SerializeField] private bool _somePlayerBool;
        [SerializeField, Range(0f, 3f)] private float parryDuration = 0.5f;

        [Header("Bow Settings")]
        [Tooltip("Сюда скрипт вставить контроллер механики натягивания лука.")]
        [SerializeField] private BowController bowController;

        [Inject] readonly InputActions _input;
        [Inject] readonly GameFlowManager _gameFlowManager;

        [Tooltip("Ебанное говно. Нормальным прогерам за это руки рубить надо")]
        public static PlayerEntity Instance { get; private set; }
        public static DialogueSpeaker Speaker { get; set; }

        private void Awake()
        {
            Instance = this;
        }

        void Update()
        {
            if (_gameFlowManager.IsPaused)
                return;

            // Отдельная обработка управления луком.
            if (bowController != null && bowController.IsBowEquipped)
            {
                // Обновляем восстановление после выстрела.
                bowController.UpdateRecovery(Time.deltaTime);

                if (_input.Player.Aim.IsPressed())
                {
                    // Если восстановление завершилось,
                    // разрешаем начать следующее натягивание.
                    if (!bowController.IsDrawing && !bowController.IsRecovering && _isArmed)
                    {
                        bowController.StartDraw();
                    }

                    bowController.UpdateDraw();
                }
                else
                {
                    bowController.CancelDraw();
                }

                if (_input.Player.Attack.WasPressedThisFrame()
                    && bowController.CanShoot
                    && _weapon.IsAllowsAttack)
                {
                    float arrowSpeed = bowController.CurrentArrowSpeed;

                    if (TryAttack(arrowSpeed))
                    {
                        bowController.FinishShot();
                    }
                }

                return;
            }

            // что было не меняю.(можно убрать !_gameFlowManager.IsPaused из if, я добавила в начало общее требование)
            if (!_gameFlowManager.IsPaused && _input.Player.Attack.IsPressed())
            {
                if (_isArmed)
                    TryAttack();
                else
                    ArmWeapon(true);
            }

            if (!_gameFlowManager.IsPaused && Input.GetMouseButtonDown(1))
            {
                if (_isArmed)
                    StartCoroutine(ParryCoroutine());
                else
                    ArmWeapon(true);
            }

            if (!_gameFlowManager.IsPaused && Input.GetMouseButtonUp(1))
            {
                if (_isArmed)
                    UpdateResistance(-20);
                else
                    ArmWeapon(true);
            }
        }
        private IEnumerator ParryCoroutine()
        {
            _isInvincible = true;
            yield return new WaitForSeconds(parryDuration);
            _isInvincible = false;
            UpdateResistance(20);
        }
    }
}
