using System.Threading.Tasks;
using UnityEngine;

namespace TheNorth.Items
{
    // TODO: В будущем лучше вынести логику атаки в паттерн Strategy (интерфейс IWeaponBehavior)
    // с реализациями MeleeBehavior и RangedBehavior, чтобы класс не раздувался.
    /// <summary>
    /// Методы поведения оружия, зависящие от <see cref="TheNorth.Items.WeaponData"/>
    /// </summary>
    public class Weapon : MonoBehaviour
    {
        [SerializeField] private WeaponData _weaponData;

        //[Header("Runtime references (опционально)")]
        //[SerializeField] private Animator animator;
        [SerializeField] private AudioSource audioSource;

        [SerializeField] private Transform _arrowSpawnPoint;

        public static readonly int IdleAnimation = Animator.StringToHash("Idle");
        public static readonly int AttackAnimation = Animator.StringToHash("Attack");

        private static readonly float s_hitEffectClear = 1f;
        private bool _isAllowsAttack = true;
        private WaitForSeconds _waitNextAttack;

        public event System.Action<WeaponData> WeaponChanged;

        public WeaponData WeaponData
        {
            get => _weaponData;
            set
            {
                _weaponData = value;
                _waitNextAttack = value != null ? new WaitForSeconds(value.Delay) : null;
                WeaponChanged?.Invoke(value);
            }
        }

        public bool HasWeapon => _weaponData != null;
        public bool IsAllowsAttack => _isAllowsAttack;

        public bool Hit(Vector3 origin, Vector3 direction, out RaycastHit hitInfo, float? projectileSpeed = null)
        {
            hitInfo = default;

            if (!_isAllowsAttack || _weaponData == null)
                return false;

            // === Анимация и звук (всегда) ===
            //animator?.Play(AttackAnimation);
            if (audioSource != null && _weaponData.Swing != null)
                audioSource.PlayOneShot(_weaponData.Swing);

            direction = direction.normalized;
            bool actionSuccessful = false;

            // === РАЗДЕЛЕНИЕ ЛОГИКИ: ЛУК vs МЕЧ ===

            // Предполагается, что в WeaponData добавлены поля: IsRanged, ProjectilePrefab, ProjectileForce
            // Если у тебя их пока нет, просто закомментируй блок с луком до добавления в ScriptableObject.
            if (_weaponData.IsRanged)
            {
                //actionSuccessful = ShootArrow(origin, direction); было
                actionSuccessful = ShootArrow(origin, direction, projectileSpeed);
            }
            else
            {
                actionSuccessful = PerformMeleeRaycast(origin, direction, out hitInfo);
            }

            // Запускаем кулдаун
            _isAllowsAttack = false;
            DelayNextAttackAsync().ContinueWith(_ => { if (this) _isAllowsAttack = true; }, TaskScheduler.FromCurrentSynchronizationContext());

            return actionSuccessful;
        }

        // Логика стрельбы из лука
        private bool ShootArrow(Vector3 origin, Vector3 direction, float? projectileSpeed)
        {
            var rangedData = _weaponData as RangedData; 
            if (rangedData == null || rangedData.ProjectilePrefab == null)
            {
                Debug.LogWarning("У дальнобойного оружия не назначен ProjectilePrefab!");
                return false;
            }
            // Позиция появления стрелы
            Vector3 spawnPosition = _arrowSpawnPoint != null
                ? _arrowSpawnPoint.position
                : origin;

            // Направление прицеливания пока оставляем от глаз
            direction = direction.normalized;

            // Создаем стрелу и поворачиваем ее по направлению выстрела| поменяла 2 параметр(было origin)
            var arrow = Instantiate(rangedData.ProjectilePrefab, spawnPosition, Quaternion.LookRotation(direction));

            // Толкаем стрелу (предполагаем, что на ней висит Rigidbody)
            if (arrow.TryGetComponent<Rigidbody>(out var rb))
            {
                // Если нужна баллистика, используй ForceMode.Impulse. 
                // Если стрела летит строго прямо, можно задавать rb.velocity.
                //rb.linearVelocity = direction * rangedData.ProjectileForce; было

                // Если скорость передана контроллером лука, используем её.
                // Иначе берём стандартное значение из RangedData.
                float speed = projectileSpeed ?? rangedData.ProjectileForce;

                rb.linearVelocity = direction * Mathf.Max(0f, speed);
            }
            else
            {
                Debug.LogWarning("На префабе стрелы нет Rigidbody!");
            }

            // Для лука сразу возвращаем true, так как выстрел произошел.
            // (Попадание будет обрабатываться уже скриптом самой стрелы, когда она столкнется с объектом)
            return false;
        }

        // Твоя старая логика ближнего боя, вынесенная в отдельный метод для чистоты
        private bool PerformMeleeRaycast(Vector3 origin, Vector3 direction, out RaycastHit closestHit)
        {
            closestHit = default;
            bool anyHit = false;
            float closestDist = float.MaxValue;
            RaycastHit currentHit = default;

            // Центральный луч
            if (Physics.Raycast(origin, direction, out currentHit, _weaponData.Distance))
            {
                anyHit = true;
                closestDist = currentHit.distance;
                closestHit = currentHit;
            }

            // Конусные лучи
            if (_weaponData.ConeAngle > 0f && _weaponData.AdditionalRays > 0)
            {
                float halfAngleRad = _weaponData.ConeAngle * 0.5f * Mathf.Deg2Rad;

                // Ортогональная база
                Vector3 up = Mathf.Abs(Vector3.Dot(direction, Vector3.up)) > 0.99f ? Vector3.forward : Vector3.up;
                Vector3 right = Vector3.Cross(direction, up).normalized;
                up = Vector3.Cross(right, direction).normalized;

                for (int i = 0; i < _weaponData.AdditionalRays; i++)
                {
                    // Равномерное распределение в конусе
                    float t = Random.value;
                    float theta = Mathf.Acos(1f - t * (1f - Mathf.Cos(halfAngleRad)));
                    float phi = Random.value * Mathf.PI * 2f;

                    Vector3 rayDir = direction * Mathf.Cos(theta) + (right * Mathf.Cos(phi) + up * Mathf.Sin(phi)) * Mathf.Sin(theta);

                    if (Physics.Raycast(origin, rayDir, out currentHit, _weaponData.Distance))
                    {
                        if (currentHit.distance < closestDist)
                        {
                            closestDist = currentHit.distance;
                            closestHit = currentHit;
                            anyHit = true;
                        }
                    }
                }
            }

            // Попадание
            if (anyHit)
            {
                CreateHitEffect(closestHit.point, closestHit.normal);

                if (audioSource != null && _weaponData.Hit != null)
                    audioSource.PlayOneShot(_weaponData.Hit);
            }

            return anyHit;
        }

        private void CreateHitEffect(Vector3 position, Vector3 normal)
        {
            if (_weaponData.HitEffect == null) return;

            var effect = Instantiate(_weaponData.HitEffect, position, Quaternion.LookRotation(normal, Vector3.up));
            Destroy(effect, s_hitEffectClear);
        }

        // Асинхронная задержка
        private async Task DelayNextAttackAsync()
        {
            float delaySeconds = _weaponData.Delay;
            int delayMs = Mathf.RoundToInt(delaySeconds * 1000f);
            await Task.Delay(delayMs);
        }
    }
}