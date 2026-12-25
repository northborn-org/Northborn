using UnityEngine;

namespace TheNorth
{
    /// <summary>
    /// Описание и данные уровня
    /// <br> Хранит ссылки на родительские трансформы объектов </br>
    /// </summary>
    public class LevelData : MonoBehaviour
    {
        [Header("Level")]
        [SerializeField] private string _idName;
        [SerializeField, Multiline] private string _description;
        [SerializeField] private GameObject _prefab;

        [Header("Parent Objects")]
        [SerializeField] private Transform _lights;
        [SerializeField] private Transform _terrain;
        [SerializeField] private Transform _rigidbodys;
        [SerializeField] private Transform _items;
        [SerializeField] private Transform _containers;

        public string IdName => _idName;
        public string Description => _description;
        public GameObject Prefab => _prefab;
        public Transform Lights => _lights;
        public Transform Terrain => _terrain;
        public Transform Rigidbodys => _rigidbodys;
        public Transform Items => _items;
        public Transform Containers => _containers;
    }
}
