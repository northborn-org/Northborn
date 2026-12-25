using NaughtyAttributes;
using System;
using TheNorth.GameEntities;
using UnityEngine;
using UnityEngine.Events;
using System.Collections.Generic;
using Yarn.Unity;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace TheNorth.Quest
{
    [Serializable]
    public enum QuestRunnerType
    {
        Instant,
        Trigger,
        ProjectileTarget
    }

#if UNITY_EDITOR
    [ExecuteAlways]
#endif
    public class QuestRunner : MonoBehaviour
	{
        [SerializeField, ReadOnly] private Vector3 _savedPosition;
        [SerializeField] private Quest _quest;
        [SerializeField] private QuestRunnerType _type;

        [Header("Sphere Trigger")]
        [SerializeField, ShowIf(nameof(_type), QuestRunnerType.Trigger)] 
        private float _radius;

        [Header("Dialogue Settings")]
        [SerializeField] private string _startNode = "StartTraining";
        private DialogueRunner _dialogueRunner;

        public Quest Quest => _quest;

        private void Awake()
        {
            _dialogueRunner = FindObjectOfType<DialogueRunner>();
        }

#if UNITY_EDITOR
        public static readonly HashSet<QuestRunner> Instances = new HashSet<QuestRunner>();

        private bool _positionNeedsSave;
        private double _lastMoveTime;
#endif

        private void Start()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
                return;
#endif
            if (_quest == null)
            {
                Debug.LogError($"<color=red>Ошибка: Квест не назначен в {name}!</color>");
                return;
            }

            _quest.IsActive = false;
            transform.position = _savedPosition;

            if (_type == QuestRunnerType.Instant)
            {
                _quest.Init();
                _quest.QuestCompleted += Destroy;
            }
        }

        private void Update()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                if (transform.hasChanged)
                {
                    _positionNeedsSave = true;
                    _lastMoveTime = EditorApplication.timeSinceStartup;
                    transform.hasChanged = false;
                }

                if (_positionNeedsSave && (EditorApplication.timeSinceStartup - _lastMoveTime > 0.5f))
                {
                    _positionNeedsSave = false;

                    if (PrefabUtility.IsPartOfPrefabInstance(this))
                    {
                        _savedPosition = transform.position;

                        EditorUtility.SetDirty(this);
                        PrefabUtility.ApplyPrefabInstance(gameObject, InteractionMode.AutomatedAction);

                        Debug.Log($"<color=lime>Позиция {_savedPosition} сохранена в переменную скрипта!</color>");
                    }
                }
                return;
            }
#endif

            if (_quest == null)
                return;

            if (_type == QuestRunnerType.Trigger && !_quest.IsActive)
            {
                var distance = (transform.position - PlayerEntity.Instance.transform.position).sqrMagnitude;
                if (distance <= _radius * _radius)
                {
                    _quest.Init();

                    if (_dialogueRunner != null && !_dialogueRunner.IsDialogueRunning)
                    {
                        _dialogueRunner.StartDialogue(_startNode);
                    }

                    _quest.QuestCompleted += Destroy;
                }
            }
        }

        private void OnDrawGizmos()
        {
            if (_type == QuestRunnerType.Trigger)
                Gizmos.DrawWireSphere(transform.position, _radius);
        }

        private void Destroy()
        {
            Destroy(gameObject);
        }

#if UNITY_EDITOR
        private void OnEnable()
        {
            Instances.Add(this);
        }

        private void OnDisable()
        {
            Instances.Remove(this);
        }

        private void OnValidate()
        {
            if (!Application.isPlaying && PrefabUtility.IsPartOfPrefabInstance(this))
                EditorApplication.delayCall += EditorDelayCall;
        }

        private void EditorDelayCall()
        {
            if (this == null || gameObject == null)
                return;

            PrefabUtility.RecordPrefabInstancePropertyModifications(this);
            PrefabUtility.ApplyPrefabInstance(gameObject, InteractionMode.AutomatedAction);
        }


        private void OnDestroy()
        {
            /*EditorApplication.delayCall -= EditorDelayCall;
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                !EditorApplication.isUpdating &&
                !EditorApplication.isCompiling &&
                BuildPipeline.isBuildingPlayer == false)
            {
                if (PrefabUtility.IsPartOfPrefabInstance(this))
                {
                    var assetPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(gameObject);

                    if (!string.IsNullOrEmpty(assetPath))
                    {
                        AssetDatabase.MoveAssetToTrash(assetPath);
                        Debug.Log($"<color=red>Префаб {assetPath} был удален, так как объект удален со сцены.</color>");
                    }
                }
            }*/
        }
#endif
    }
}