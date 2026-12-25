using QuickOutline;
using UnityEngine;

namespace TheNorth.Items
{
    /// <summary>
    /// Абстрактный класс для всех интерактивных объектов
    /// </summary>
    [SelectionBase]
    [RequireComponent(typeof(Outline))]
    public abstract class Interactable : MonoBehaviour, IInteractable
    {
        [Header("Interactable Settings")]
        [SerializeField] protected string _description;

        private Outline _outline;

        public string Description => _description;
        public Outline Outline => _outline;

        protected virtual void Awake()
        {
            _outline = _outline != null ? _outline : GetComponent<Outline>();
        }
        protected virtual void Start()
        {
            OutlineObject(false);
        }

        public abstract void Interact(Interactor interactor);
        public abstract void ShowInfo();
        public void OutlineObject(bool isActive, Color color = default, Outline.Mode mode = Outline.Mode.OutlineAll, float width = 2)
        {
            _outline.enabled = isActive;
            if (!isActive)
                return;

            _outline.OutlineColor = color;
            _outline.OutlineMode = mode;
            _outline.OutlineWidth = width;
        }
    }

    public interface IInteractable
    {
        string Description { get; }

        void Interact(Interactor interactor);
        void ShowInfo();
    }
}
