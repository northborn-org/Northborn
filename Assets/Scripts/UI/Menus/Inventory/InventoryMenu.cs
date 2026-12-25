using NaughtyAttributes;
using TheNorth.GameEntities;
using TheNorth.Items;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using Zenject;

namespace TheNorth.UI
{
    public class InventoryMenu : Menu, IPauseMenu, IDragHandler, IScrollHandler
    {
        [Header("Setup")]
        [SerializeField, Required] private Creature _creature;
        [SerializeField, Required] private Transform _itemsParent; 

        [Header("Equipment")]
        [SerializeField] private RectTransform _equipmentContent;

        [Header("Container")]
        [SerializeField] private RectTransform _containerContent;
        [SerializeField] private GameObject _contentUnitPrefab;
        [SerializeField] private GameObject _inventoryItemContextMenuPrefab;

        [Header("Item View")]
        [SerializeField] private Transform _itemViewTransform;
        [SerializeField] private Camera _itemViewCamera;
        [SerializeField, MinMaxSlider(0, 100)] private Vector2Int _itemViewCameraFOV = new(0, 100);

        private GameObject _instantiatedItem;
        private float _itemViewCameraDefaultFOV;
        
        [Inject] readonly InputActions _input;
        [Inject] readonly GameFlowManager _gameFlowManager;
        //[Inject] readonly LevelData _levelData;

        public Creature Creature => _creature;
        //public LevelData LevelData => _levelData;
        public Transform ItemsParent => _itemsParent;

        protected override void Start()
        {
            base.Start();
            UpdateInventory();
            _itemViewCameraDefaultFOV = _itemViewCamera.fieldOfView;
        }
        void OnEnable()
        {
            _creature.Inventory.ItemAdded += OnInventoryChanged;
            _creature.Inventory.ItemRemoved += OnInventoryChanged;
            _creature.Inventory.EquipmentChanged += OnEquipmentChanged;
        }
        void OnDisable()
        {
            _creature.Inventory.ItemAdded -= OnInventoryChanged;
            _creature.Inventory.ItemRemoved -= OnInventoryChanged;
            _creature.Inventory.EquipmentChanged -= OnEquipmentChanged;
        }
        void Update()
        {
            if (_input.Player.Inventory.WasReleasedThisFrame())
            {
                ToggleMenuState(!IsMenuActive);
            }
        }

        public override void ToggleMenuState(bool isActive)
        {
            base.ToggleMenuState(isActive);
            InputManager.ToggleCursorState(!isActive);
            SelectItem(null);
            TogglePauseState(isActive);
        }
        public void TogglePauseState(bool isPause)
        {
            if (isPause)
                _gameFlowManager.PauseGame();
            else
                _gameFlowManager.ResumeGame();
        }
        public void OnDrag(PointerEventData eventData)
        {
            if (_instantiatedItem == null)
                return;

            _instantiatedItem.transform.eulerAngles += new Vector3(eventData.delta.y, -eventData.delta.x);
        }
        public void OnScroll(PointerEventData eventData)
        {
            if (_instantiatedItem == null)
                return;

            _itemViewCamera.fieldOfView = Mathf.Clamp(_itemViewCamera.fieldOfView + eventData.scrollDelta.y, _itemViewCameraFOV.x, _itemViewCameraFOV.y);
        }

        public void SelectItem(ItemData itemData)
        {
            if (_instantiatedItem != null)
                Destroy(_instantiatedItem);

            if (itemData == null || itemData.Model == null)
                return;

            _itemViewCamera.fieldOfView = _itemViewCameraDefaultFOV;
            _instantiatedItem = Instantiate(itemData.Model, _itemViewTransform.position, Quaternion.identity, _itemViewTransform);
            _instantiatedItem.layer = LayerMask.NameToLayer("UI");
            Transform[] childTransforms = _instantiatedItem.GetComponentsInChildren<Transform>();
            foreach (Transform transform in childTransforms)
                transform.gameObject.layer = LayerMask.NameToLayer("UI");
        }

        private void UpdateInventory()
        {
            ClearInventory();

            foreach (InventoryItem item in _creature.Inventory.Container)
            {
                GameObject contentUnit = Instantiate(_contentUnitPrefab, _containerContent);

                InventoryItemUnit inventoryItemUnit = contentUnit.GetComponent<InventoryItemUnit>();
                inventoryItemUnit.InventoryMenu = this;
                inventoryItemUnit.ItemData = item.ItemData;

                TextMeshProUGUI textComponent = contentUnit.GetComponentInChildren<TextMeshProUGUI>();
                textComponent.color = _creature.Inventory.IsEquipped(item.ItemData) ? Color.yellow : Color.white;
                textComponent.SetText($"{item.ItemData.Name} ({item.Amount})"); // TODO: Форматировать текст в зависимости от вида инвентаря
            }
        }
        private void ClearInventory()
        {
            foreach (RectTransform child in _containerContent.GetComponentsInChildren<RectTransform>())
            {
                if (child != _containerContent)
                    Destroy(child.gameObject);
            }
        }

        void OnInventoryChanged(InventoryItem obj)
        {
            UpdateInventory();
        }
        void OnEquipmentChanged()
        {
            UpdateInventory();
        }
    }
}