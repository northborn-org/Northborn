using NaughtyAttributes;
using TheNorth.GameEntities;
using TheNorth.Utils;
using UnityEngine;

namespace TheNorth.Items
{
    [RequireComponent(typeof(Creature))]
    public abstract class Interactor : MonoBehaviour, IInteractor
    {
        [Header("Interactor")]
        [SerializeField] private LayerMask _layerMask = -1;
        [SerializeField, Min(0f)] private float _range = 3f;
        [SerializeField, Range(0f, 90f)] private float _angle = 45f;
        [SerializeField] private int _overlapCollidersSize = 10;

        [Header("Dynamic Fields")]
        [SerializeField, ReadOnly] protected Collider[] _overlapColliders;

        private Creature _creature;

        public LayerMask LayerMask => _layerMask;
        public float Range => _range;
        public float Angle => _angle;
        public Creature Creature => _creature;

        protected virtual void Awake()
        {
            _creature = _creature != null ? _creature : GetComponent<Creature>();
        }
        protected virtual void Start()
        {
            PhysicsExtensions.OverlapCollidersArraySize = _overlapCollidersSize;
            _overlapColliders = new Collider[_overlapCollidersSize];
        }
    }

    public interface IInteractor
    {

    }
}