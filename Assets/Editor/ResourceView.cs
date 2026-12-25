using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace TheNorth.Assets.Editor
{
    internal class ResourceView
    {
        private class TreeItem
        {
            public string Name;
            public Quest.Quest QuestAsset;
            public string GUID;
            public bool IsFolder => QuestAsset == null;

            public TreeItem(string name, Quest.Quest questAsset = null, string id = default)
            {
                Name = name;
                QuestAsset = questAsset;
                GUID = id;
            }
        }

        private readonly QuestGraphView _graphView;
        private readonly InspectorView _inspectorView;
        private readonly TreeView _treeView;
        private List<TreeViewItemData<TreeItem>> _rootItems = new();

        public ResourceView(QuestGraphView graphView, InspectorView inspectorView, TreeView treeView)
        {
            _graphView = graphView;
            _inspectorView = inspectorView;
            _treeView = treeView;
        }

        private void OnMouseDown(MouseDownEvent mouseDownEvent)
        {
            if (mouseDownEvent.button != 1)
                return;

            mouseDownEvent.StopImmediatePropagation();
        }

        public void LoadQuestsTreeView(VisualElement root)
        {
            _treeView.style.flexGrow = 1;
            _treeView.style.marginTop = 5;
            _treeView.RegisterCallback<MouseDownEvent>(OnMouseDown, TrickleDown.TrickleDown);

            var parentContainer = _treeView.parent;
            var treeIndex = parentContainer.IndexOf(_treeView);

            var headerLabel = new Label("Hierarchy")
            {
                style = { unityFontStyleAndWeight = FontStyle.Bold, paddingTop = 5, paddingBottom = 5, unityTextAlign = TextAnchor.UpperCenter }
            };

            parentContainer.Insert(treeIndex, headerLabel);

            _treeView.makeItem = () =>
            {
                var box = new VisualElement { style = { flexDirection = FlexDirection.Row, alignItems = Align.Center, paddingLeft = 5, paddingTop = 2, paddingBottom = 2, flexGrow = 1, flexShrink = 1 } };
                var icon = new Image { name = "icon", style = { width = 16, height = 16, marginRight = 5, flexShrink = 0 } };
                var label = new Label
                {
                    name = "label",
                    style =
                    {
                        flexGrow = 1,
                        flexShrink = 1,
                        unityTextAlign = TextAnchor.MiddleLeft,
                        overflow = Overflow.Hidden,
                        textOverflow = TextOverflow.Ellipsis
                    }
                };

                box.Add(icon);
                box.Add(label);
                return box;
            };

            _treeView.bindItem = (element, index) =>
            {
                var itemData = _treeView.GetItemDataForIndex<TreeItem>(index);
                var label = element.Q<Label>("label");
                var icon = element.Q<Image>("icon");

                label.text = itemData.Name;

                if (itemData.IsFolder)
                    icon.image = EditorGUIUtility.IconContent("Folder Icon").image;
                else
                    icon.image = EditorGUIUtility.IconContent("ScriptableObject Icon").image;
            };

            _treeView.selectionChanged += (objects) =>
            {
                var selectedItem = objects.FirstOrDefault() as TreeItem;
                if (selectedItem != null && !selectedItem.IsFolder)
                    Selection.activeObject = selectedItem.QuestAsset;
            };

            _treeView.itemsChosen += (items) =>
            {
                var selectedItem = items.FirstOrDefault() as TreeItem;
                if (selectedItem != null && !selectedItem.IsFolder)
                {
                    var path = AssetDatabase.GUIDToAssetPath(selectedItem.GUID);
                    _inspectorView.ClearInspector();
                    _graphView.OpenQuest(selectedItem.QuestAsset, RemoveQuestRootPath(path));
                }
            };

            _treeView.AddManipulator(new ContextualMenuManipulator(context =>
            {
                var selectedData = _treeView.selectedItem as TreeItem;

                context.menu.AppendAction("Создать квест", 
                    (action) => CreateQuestAtFolder(selectedData));
                context.menu.AppendAction("Создать папку", 
                    (action) => CreateFolderAtLocation(selectedData));

                if (selectedData != null)
                {
                    context.menu.AppendAction("Удалить", (action) => DeleteItem(selectedData),
                        DropdownMenuAction.Status.Normal);
                    context.menu.AppendAction("Изменить название", (action) => RenameItem(selectedData),
                        DropdownMenuAction.Status.Normal);
                }
            }));

            // drag and drop
            _treeView.canStartDrag += (items) => true;
            _treeView.reorderable = true;

            _treeView.setupDragAndDrop += (args) =>
            {
                DragAndDrop.PrepareStartDrag();

                var treeItem = _treeView.GetItemDataForId<TreeItem>(args.selectedIds.First());
                var asset = AssetDatabase.LoadAssetAtPath<Object>(
                    AssetDatabase.GUIDToAssetPath(treeItem.GUID)
                );
                
                DragAndDrop.objectReferences = new[] { asset };
                DragAndDrop.SetGenericData("DraggedItem", treeItem);

                return new StartDragArgs(treeItem.Name, DragVisualMode.Move);
            };

            _treeView.handleDrop += (args) =>
            {
                DragAndDrop.AcceptDrag();

                var draggedItem = _treeView.selectedItem as TreeItem; //DragAndDrop.GetGenericData("DraggedItem") as TreeItem;
                var parentItem = args.target as TreeItem;

                if (draggedItem == null)
                    return DragVisualMode.None;

                var parentPath = "Assets/Resources/Quest";
                if (parentItem != null && parentItem.IsFolder)
                    parentPath = AssetDatabase.GUIDToAssetPath(parentItem.GUID);

                var oldPath = AssetDatabase.GUIDToAssetPath(draggedItem.GUID);
                var newPath = $"{parentPath}/{Path.GetFileName(oldPath)}";

                if (oldPath == newPath) 
                    return DragVisualMode.None;

                var error = AssetDatabase.MoveAsset(oldPath, newPath);

                if (string.IsNullOrEmpty(error))
                {
                    if (_treeView.TryRemoveItem(draggedItem.GUID.GetHashCode()))
                        AddItemToData(draggedItem, parentItem != null ? parentItem.GUID : AssetDatabase.AssetPathToGUID(parentPath));
                    AssetDatabase.SaveAssets();
                    return DragVisualMode.Move;
                }

                Debug.LogError($"Failed to move asset: {error}");
                return DragVisualMode.None;
            };

            RefreshQuestList();
        }

        private void UpdateSelectionExpanded()
        {
            var expandedIds = new List<int>(_treeView.selectedIds);
            _treeView.SetRootItems(_rootItems);
            _treeView.Rebuild();
            _treeView.SetSelectionByIdWithoutNotify(expandedIds);
        }

        public void RefreshQuestList()
        {
            var rootPath = "Assets/Resources/Quest";

            _rootItems.Clear();

            if (!AssetDatabase.IsValidFolder(rootPath))
            {
                Debug.LogWarning($"Путь {rootPath} не найден. Проверьте структуру папок.");
                return;
            }

            _rootItems = BuildTreeRecursive(rootPath);
            UpdateSelectionExpanded();
        }

        private List<TreeViewItemData<TreeItem>> BuildTreeRecursive(string currentPath)
        {
            var items = new List<TreeViewItemData<TreeItem>>();

            var subFolders = AssetDatabase.GetSubFolders(currentPath);
            foreach (var folderPath in subFolders)
            {
                var folderName = Path.GetFileName(folderPath);
                var guid = AssetDatabase.AssetPathToGUID(folderPath);

                var children = BuildTreeRecursive(folderPath);

                items.Add(new TreeViewItemData<TreeItem>(
                    guid.GetHashCode(),
                    new TreeItem(folderName, null, guid),
                    children
                ));
            }

            var assetGuids = AssetDatabase.FindAssets("t:Quest", new[] { currentPath });

            foreach (var guid in assetGuids)
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);

                if (Path.GetDirectoryName(path).Replace('\\', '/') != currentPath.Replace('\\', '/'))
                    continue;

                var quest = AssetDatabase.LoadAssetAtPath<Quest.Quest>(path);
                
                if (quest == null) 
                    continue;

                items.Add(new TreeViewItemData<TreeItem>(
                    guid.GetHashCode(),
                    new TreeItem(quest.name, quest, guid)
                ));
            }

            return items;
        }

        private void AddItemToData(TreeItem newItem, string parentGuid)
        {
            var newItemData = new TreeViewItemData<TreeItem>(newItem.GUID.GetHashCode(), newItem);
            _treeView.AddItem(newItemData, parentGuid.GetHashCode());
        }

        private void CreateQuestAtFolder(TreeItem parent)
        {
            InputWindow.ShowWindow("Создание квеста", "NewQuest", (questName) =>
            {
                var path = "Assets/Resources/Quest";
                var parentGuid = AssetDatabase.AssetPathToGUID(path);

                if (parent != null && parent.IsFolder)
                {
                    path = AssetDatabase.GUIDToAssetPath(parent.GUID);
                    parentGuid = parent.GUID;
                }

                var newQuest = ScriptableObject.CreateInstance<Quest.Quest>();
                var uniquePath = AssetDatabase.GenerateUniqueAssetPath($"{path}/{questName}.asset");
                AssetDatabase.CreateAsset(newQuest, uniquePath);

                Undo.RegisterCreatedObjectUndo(newQuest, "Create Quest");

                var newGuid = AssetDatabase.AssetPathToGUID(uniquePath);
                AddItemToData(new TreeItem(Path.GetFileNameWithoutExtension(uniquePath), newQuest, newGuid), parentGuid);

                AssetDatabase.SaveAssets();
            });
        }

        private void CreateFolderAtLocation(TreeItem parent)
        {
            InputWindow.ShowWindow("Создание папки", "NewFolder", (folderName) => { 
                var root = "Assets/Resources/Quest";
                var parentGuid = AssetDatabase.AssetPathToGUID(root);

                if (parent != null && parent.IsFolder)
                {
                    root = AssetDatabase.GUIDToAssetPath(parent.GUID);
                    parentGuid = parent.GUID;
                }

                var guid = AssetDatabase.CreateFolder(root, folderName);
                var newFolderPath = AssetDatabase.GUIDToAssetPath(guid);
                var folderAsset = AssetDatabase.LoadAssetAtPath<Object>(newFolderPath);

                if (folderAsset != null)
                    Undo.RegisterCreatedObjectUndo(folderAsset, "Create Folder");

                AddItemToData(new TreeItem(folderName, null, guid), parentGuid);

                AssetDatabase.SaveAssets();
            });
        }

        private string RemoveQuestRootPath(string uniquePath)
        {
            var rootPath = "Assets/Resources/Quest";
            var savePath = $"{Path.ChangeExtension(uniquePath.Remove(0, rootPath.Length + 1), null)}";
            return savePath;
        }

        private void DeleteItem(TreeItem item)
        {
            string path = "";
            Object assetToDelete = null;

            if (item.QuestAsset != null)
            {
                assetToDelete = item.QuestAsset;
                path = AssetDatabase.GetAssetPath(item.QuestAsset);
            }
            else if (item.IsFolder)
            {
                path = AssetDatabase.GUIDToAssetPath(item.GUID);
                assetToDelete = AssetDatabase.LoadAssetAtPath<Object>(path);
            }

            if (assetToDelete == null || string.IsNullOrEmpty(path)) 
                return;

            if (EditorUtility.DisplayDialog("Удаление ассета",
                $"Вы уверены, что хотите удалить '{item.Name}'?\nЭто действие может быть отменено", "Да", "Отмена"))
            {
                Undo.DestroyObjectImmediate(assetToDelete);
                AssetDatabase.DeleteAsset(path);

                var savePath = $"Assets/Editor/Saves/{RemoveQuestRootPath(path)}";
                if (Path.HasExtension(path))
                    savePath = savePath + ".dat";

                AssetDatabase.DeleteAsset(savePath);
                _treeView.TryRemoveItem(item.GUID.GetHashCode());

                AssetDatabase.SaveAssets();

                if (_graphView.CurrentQuest == assetToDelete)
                    _graphView.ClearGraph();
            }
        }

        private void RenameItem(TreeItem item)
        {
            InputWindow.ShowWindow("Изменить название", "NewName", (itemName) =>
            {
                var oldPath = AssetDatabase.GUIDToAssetPath(item.GUID);
                AssetDatabase.RenameAsset(oldPath, itemName);
                AssetDatabase.SaveAssets();
            });
        }
    }
}
