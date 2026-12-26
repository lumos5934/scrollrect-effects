using UnityEngine;

namespace LLib.UI
{
    public struct ScrollItem
    {
        public RectTransform RectTransform;
        public bool IsActive;
        public float Distance;
        public float NormalizedDistance;
        public Vector2 Direction;
    }
}