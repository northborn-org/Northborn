using System;
using System.Collections.Generic;
using System.Linq;
using TheNorth.Attributes;
using Unity.VisualScripting;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

namespace TheNorth.Assets.Editor
{
    internal class QuestSearchWindow : ScriptableObject, ISearchWindowProvider
    {
        private QuestGraphView _graphView;

        public void Init(QuestGraphView graphView)
        {
            _graphView = graphView;
        }

        public List<SearchTreeEntry> CreateSearchTree(SearchWindowContext context)
        {
            var folderIcon = EditorGUIUtility.IconContent("Folder Icon").image;
            var taskIcon = EditorGUIUtility.IconContent("ScriptableObject Icon").image;

            var tree = new List<SearchTreeEntry>
            {
                new SearchTreeGroupEntry(new GUIContent("Создать задачу"), 0)
            };

            var types = TypeCache.GetTypesWithAttribute<TaskInfoAttribute>().ToList();
            var groups = types.GroupBy(t => t.GetAttribute<TaskInfoAttribute>().MenuName);

            foreach (var group in groups)
            {
                tree.Add(new SearchTreeGroupEntry(new GUIContent("Tasks", folderIcon), 1));
                var taskWordFormat = "Task";

                foreach (var type in group)
                {
                    var attribute = type.GetAttribute<TaskInfoAttribute>();
                    var name = string.IsNullOrEmpty(attribute.Name) ? type.Name : attribute.Name;

                    if (name.EndsWith(taskWordFormat))
                        name = name.Substring(0, name.Length - taskWordFormat.Length).TrimEnd();

                    tree.Add(new SearchTreeEntry(new GUIContent(name, taskIcon))
                    {
                        level = 2,
                        userData = type
                    });
                }
            }

            return tree;
        }

        public bool OnSelectEntry(SearchTreeEntry SearchTreeEntry, SearchWindowContext context)
        {
            var type = SearchTreeEntry.userData as Type;
            var window = QuestEditor.Instance;

            if (window == null) 
                return false;

            var windowMousePosition = window.rootVisualElement.ChangeCoordinatesTo(
                window.rootVisualElement.parent,
                context.screenMousePosition - window.position.position);

            var graphMousePosition = _graphView.contentViewContainer.WorldToLocal(windowMousePosition);

            _graphView.CreateTask(type, graphMousePosition);

            return true;
        }
    }
}
