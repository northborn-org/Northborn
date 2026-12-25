using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheNorth.Dialogue
{
    /// <summary>
    /// NPC-актёр для Yarn-команд (anim и др.): id и Animator.
    /// Реестр ищет актёров по id без учёта регистра.
    /// </summary>
    public class DialogueActor : MonoBehaviour
    {
        [SerializeField] private string _id;
        [SerializeField] private Animator _animator;

        private static readonly Dictionary<string, DialogueActor> s_all =
            new Dictionary<string, DialogueActor>(StringComparer.OrdinalIgnoreCase);

        public string Id => _id;

        public Animator Animator
        {
            get
            {
                if (_animator == null) _animator = GetComponentInChildren<Animator>(true);
                return _animator;
            }
        }

        public static DialogueActor Get(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            return s_all.TryGetValue(id.Trim(), out DialogueActor actor) && actor != null ? actor : null;
        }

        private void OnEnable()
        {
            if (!string.IsNullOrWhiteSpace(_id)) s_all[_id.Trim()] = this;
        }

        private void OnDisable()
        {
            if (string.IsNullOrWhiteSpace(_id)) return;

            string key = _id.Trim();
            if (s_all.TryGetValue(key, out DialogueActor actor) && actor == this)
                s_all.Remove(key);
        }
    }
}
