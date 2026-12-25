using System.Collections.Generic;
using UnityEngine;

namespace TheNorth.Utils
{
    public class PhysicsExtensions
    {
        private static int s_overlapCollidersArraySize;
        private static Collider[] s_overlapColliders;
        private static List<Collider> s_resultsList;

        [RuntimeInitializeOnLoadMethod]
        public static void Init()
        {
            s_overlapCollidersArraySize = 10;
            s_overlapColliders = new Collider[s_overlapCollidersArraySize];
            s_resultsList = new List<Collider>();
        }

        public static int OverlapCollidersArraySize
        {
            get => s_overlapCollidersArraySize;
            set
            {
                s_overlapCollidersArraySize = value;
                s_overlapColliders = new Collider[s_overlapCollidersArraySize];
            }
        }

        /// <summary>
        /// Вычисляет и сохраняет в буфер коллайдеры, касающиеся или находящиеся внутри конуса
        /// <br> Работает аналогично <see cref="Physics.OverlapSphereNonAlloc">OverlapSphereNonAlloc</see> </br>
        /// <br> (По факту это сегмент сферы, но для простоты пусть будет конус) </br>
        /// </summary>
        /// <param name="origin"> Вершина конуса </param>
        /// <param name="radius"> Радиус основания конуса </param>
        /// <param name="angle"> Угол в градусах между высотой и образующей конуса </param>
        /// <param name="results"> Буфер, в котором хранится результат </param>
        /// <param name="layerMask"> Какие слои коллайдеров сохранять в результат (-1 = все слои) </param>
        /// <returns>Возвращает количество коллайдеров в буфере</returns>
        public static int OverlapConeNonAlloc(Transform origin, float radius, float angle, out Collider[] results, int layerMask)
        {
            s_resultsList.Clear();
            int numColliders = Physics.OverlapSphereNonAlloc(origin.position, radius, s_overlapColliders, layerMask);

            for (int i = 0; i < numColliders; i++)
            {
                Vector3 directionToTarget = (s_overlapColliders[i].transform.position - origin.position);
                if (Vector3.Angle(origin.forward, directionToTarget) <= angle)
                {
                    s_resultsList.Add(s_overlapColliders[i]);
                }
            }

            results = s_resultsList.ToArray();
            return s_resultsList.Count;
        }
    }
}
