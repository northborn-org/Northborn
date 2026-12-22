using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheNorth.UI
{
    public sealed class MenuButton : Button, IPointerMoveHandler
    {
        private static MenuButton hoveredButton;

        public override void OnPointerEnter(PointerEventData eventData)
        {
            UsePointer();
            base.OnPointerEnter(eventData);
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            if (eventData.delta.sqrMagnitude > 0f)
                UsePointer();
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            UsePointer();
            base.OnPointerDown(eventData);
        }

        public override void OnPointerExit(PointerEventData eventData)
        {
            bool wasHovered = hoveredButton == this;
            if (wasHovered)
                hoveredButton = null;
            base.OnPointerExit(eventData);
            if (wasHovered)
                RefreshSelectedButton();
        }

        public override void OnMove(AxisEventData eventData)
        {
            UseNavigation();
            base.OnMove(eventData);
        }

        public override void OnSelect(BaseEventData eventData)
        {
            if (eventData is AxisEventData)
                UseNavigation();
            base.OnSelect(eventData);
        }

        protected override void OnDisable()
        {
            if (hoveredButton == this)
            {
                hoveredButton = null;
                RefreshSelectedButton();
            }

            base.OnDisable();
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (state == SelectionState.Selected)
            {
                if (hoveredButton == this)
                    state = SelectionState.Highlighted;
                else if (hoveredButton != null)
                    state = SelectionState.Normal;
            }
            else if (state == SelectionState.Highlighted && hoveredButton != this)
            {
                state = SelectionState.Normal;
            }

            base.DoStateTransition(state, true);
        }

        private void UsePointer()
        {
            if (!IsInteractable() || hoveredButton == this)
                return;

            MenuButton previous = hoveredButton;
            hoveredButton = this;
            previous?.RefreshVisual();
            RefreshVisual();
            RefreshSelectedButton();
        }

        private static void UseNavigation()
        {
            MenuButton previous = hoveredButton;
            hoveredButton = null;
            previous?.RefreshVisual();
            RefreshSelectedButton();
        }

        private static void RefreshSelectedButton()
        {
            var selected = EventSystem.current?.currentSelectedGameObject;
            if (selected != null && selected.TryGetComponent(out MenuButton button))
                button.RefreshVisual();
        }

        private void RefreshVisual() => DoStateTransition(currentSelectionState, true);
    }
}
