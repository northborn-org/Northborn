using System.Collections;
using UnityEngine;

namespace TheNorth.GameEntities
{
    public class ArrowTempEntity : MonoBehaviour
    {
        [SerializeField] private Rigidbody _rigidbody;

        private static readonly int _cleanTime = 5;
        private static readonly WaitForSeconds _wait = new WaitForSeconds(_cleanTime);

        private bool _isHit;

        private void Start()
        {
            _rigidbody = GetComponent<Rigidbody>();
            StartCoroutine(DestroyEntityByTime());
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!_isHit)
            {
                if (collision.transform == PlayerEntity.Instance.transform)
                    return;

                if (collision.collider.TryGetComponent(out GameEntity entity))
                {
                    _isHit = true;
                    _rigidbody.isKinematic = true;
                    _rigidbody.linearVelocity = Vector3.zero;
                    _rigidbody.angularVelocity = Vector3.zero;
                    transform.SetParent(collision.transform);

                    entity.TakeDamage(PlayerEntity.Instance, 10, DamageType.Projectile);
                    Debug.Log($"Arrow hit: {entity.name}");
                }
            }
        }

        private IEnumerator DestroyEntityByTime()
        {
            yield return _wait;
            Destroy(gameObject);
        }
    }
}
