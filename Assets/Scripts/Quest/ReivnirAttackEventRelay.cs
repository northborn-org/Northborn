using System;
using UnityEngine;

namespace TheNorth.Quest
{
    public class ReivnirAttackEventRelay : MonoBehaviour
    {
        public event Action HitFrameReached;

        public void ApplyAttackHit()
        {
            HitFrameReached?.Invoke();
        }
    }
}