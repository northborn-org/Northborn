using UnityEngine;

namespace TheNorth
{
    /// <summary>
    /// Интерфейс для объектов, которые могут двигать игрока (платформы, транспорт и т.д.)
    /// </summary>
    public interface IMovingObject
    {
        /// <summary>
        /// Возвращает линейную скорость движения объекта в мировых координатах
        /// </summary>
        Vector3 GetVelocity();
        
        /// <summary>
        /// Возвращает угловую скорость вращения объекта (в радианах/сек)
        /// </summary>
        Vector3 GetAngularVelocity();
        
        /// <summary>
        /// Возвращает центр масс объекта для расчета скорости вращения
        /// </summary>
        Vector3 GetCenterOfMass();
    }
}



