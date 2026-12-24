using UnityEngine;

namespace TheNorth.GameEntities
{
    public static class CombatDistance
    {
        public static float LimitMovement(
            Vector3 position,
            Vector3 direction,
            float requestedDistance,
            Vector3 targetPosition,
            float minimumDistance)
        {
            if (requestedDistance <= 0f)
                return 0f;

            direction.y = 0f;

            if (direction.sqrMagnitude < 0.0001f)
                return 0f;

            direction.Normalize();

            Vector3 offset = targetPosition - position;
            offset.y = 0f;

            float forwardDistance =
                Vector3.Dot(offset, direction);

            // Противник находится позади.
            if (forwardDistance <= 0f)
                return requestedDistance;

            Vector3 lateralOffset =
                offset - direction * forwardDistance;

            float lateralDistanceSquared =
                lateralOffset.sqrMagnitude;

            float minimumDistanceSquared =
                minimumDistance * minimumDistance;

            // Траектория проходит мимо противника.
            if (lateralDistanceSquared >= minimumDistanceSquared)
                return requestedDistance;

            // Вычисляем расстояние до границы столкновения.
            float requiredDistance = Mathf.Sqrt(
                minimumDistanceSquared -
                lateralDistanceSquared);

            float allowedDistance =
                forwardDistance - requiredDistance;

            return Mathf.Clamp(
                allowedDistance,
                0f,
                requestedDistance);
        }
    }
}