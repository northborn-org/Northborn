using TheNorth.Items;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheNorth.UI
{
    public class SlotHUD : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _slotText;
        [SerializeField] private Image _slotIcon;

        private Image _background;
        private Color _normalColor;
        private Color _selectedColor = new Color(0.9f, 0.7f, 0.25f, 0.65f);

        private ItemData _itemData;

        public ItemData ItemData => _itemData;

        private void Awake()
        {
            _background = GetComponent<Image>();

            if (_background != null)
                _normalColor = _background.color;
        }

        public void SetItem(ItemData itemData)
        {
            _itemData = itemData;

            bool hasIcon = _slotIcon != null && itemData.Icon != null;

            if (_slotIcon != null)
            {
                _slotIcon.sprite = itemData.Icon;
                _slotIcon.gameObject.SetActive(hasIcon);
            }

            _slotText.text = itemData.Name;
            _slotText.gameObject.SetActive(!hasIcon);
        }

        public void DropItem()
        {
            _itemData = null;
            _slotText.gameObject.SetActive(false);

            if (_slotIcon != null)
            {
                _slotIcon.sprite = null;
                _slotIcon.gameObject.SetActive(false);
            }

            SetSelected(false);
        }

        public void SetSelected(bool selected)
        {
            if (_background != null)
                _background.color = selected
                    ? _selectedColor
                    : _normalColor;
        }
    }
}