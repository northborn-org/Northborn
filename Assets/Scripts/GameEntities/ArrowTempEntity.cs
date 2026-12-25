using System.Collections;
using TheNorth.Quest;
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
            if (_isHit) return;

            if (collision.transform == PlayerEntity.Instance.transform)
                return;

            Vector3 contactPoint = collision.contactCount > 0
                ? collision.GetContact(0).point
                : transform.position;

            var board = collision.collider.GetComponentInParent<TargetBoard>();
            if (board != null)
            {
                _isHit = true;
                FreezeArrow(collision.transform);
                board.Hit(contactPoint);
                return;                      // урон мишени не наносим — она не умирает
            }

            if (collision.collider.TryGetComponent(out GameEntity entity))
            {
                _isHit = true;
                FreezeArrow(collision.transform);

                entity.TakeDamage(PlayerEntity.Instance, 10, DamageType.Projectile);
                Debug.Log($"Arrow hit: {entity.name}");
            }
        }

        private IEnumerator DestroyEntityByTime()
        {
            yield return _wait;
            Destroy(gameObject);
        }

        private void FreezeArrow(Transform parent)
        {
            _rigidbody.linearVelocity = Vector3.zero;
            _rigidbody.angularVelocity = Vector3.zero;
            _rigidbody.isKinematic = true;
            transform.SetParent(parent);
        }
    }
}
