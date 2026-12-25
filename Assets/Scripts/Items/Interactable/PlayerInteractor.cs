using TheNorth.GameEntities;
using TheNorth.Utils;
using UnityEditor;
using UnityEngine;
using Zenject;

namespace TheNorth.Items
{
    public class PlayerInteractor : Interactor
    {
        [Inject] readonly InputActions _input;
        [Inject] readonly GameFlowManager _gameFlowManager;

        void Update()
        {
            if (!_gameFlowManager.IsPaused && _input.Player.Interact.WasReleasedThisFrame())
            {
                if (Physics.Raycast(Creature.Eyes.position, Creature.Eyes.forward, out RaycastHit raycastHitinfo, Range, LayerMask))
                {
                    if (raycastHitinfo.transform.TryGetComponent(out IInteractable interactable))
                    {
                        interactable.Interact(this);
                    }
                }
            }
        }
        void FixedUpdate()
        {
            // TODO: Подсветка контура и отображение worldUI с информацией IInteractable объекта
            foreach (Collider collider in _overlapColliders)
            {
                if (collider == null)
                    continue;

                if (collider.TryGetComponent(out Interactable interactable))
                {
                    interactable.OutlineObject(false);
                }
            }

            int overlaps = PhysicsExtensions.OverlapConeNonAlloc(Creature.Eyes, Range, Angle, out _overlapColliders, LayerMask);
            for (int i = 0; i < overlaps; i++)
            {
                if (_overlapColliders[i].TryGetComponent(out Interactable interactable))
                {
                    interactable.OutlineObject(true, Color.yellow, QuickOutline.Outline.Mode.OutlineVisible, 10);
                }
            }

            if (Physics.Raycast(Creature.Eyes.position, Creature.Eyes.forward, out RaycastHit raycastHitinfo, Range, LayerMask))
            {
                if (raycastHitinfo.transform.TryGetComponent(out Interactable interactable))
                {
                    interactable.OutlineObject(true, Color.green, QuickOutline.Outline.Mode.OutlineAll, 10);
                    //interactable.ShowInfo();
                }
            }
        }
        void OnDrawGizmosSelected()
        {
#if UNITY_EDITOR
            // Отрисовка конуса взаимодействия
            // TODO: Сделать отрисовку границ конуса
            if (Creature != null)
            {
                Handles.color = Color.yellow;
                Handles.DrawWireArc(Creature.Eyes.position, Creature.Eyes.up, Creature.Eyes.forward, Angle, Range);
                Handles.DrawWireArc(Creature.Eyes.position, -Creature.Eyes.up, Creature.Eyes.forward, Angle, Range);
                Handles.DrawWireArc(Creature.Eyes.position, Creature.Eyes.right, Creature.Eyes.forward, Angle, Range);
                Handles.DrawWireArc(Creature.Eyes.position, -Creature.Eyes.right, Creature.Eyes.forward, Angle, Range);
            }
#endif
        }
    }
}