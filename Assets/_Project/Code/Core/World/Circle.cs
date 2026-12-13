using UnityEngine;

namespace Game.Core
{
    public readonly struct Circle
    {
        public readonly Vector2 Centre;
        public readonly float Radius;

        public Circle(Vector2 centre, float radius)
        {
            Centre = centre;
            Radius = radius;
        }
    }
}
