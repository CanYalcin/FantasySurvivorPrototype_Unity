using Game.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Tremor's ring: thin, and its rim is the pulse's reach (TECHNICAL_DESIGN.md, Section 7.6).</summary>
    public sealed class PulseRingViewTests
    {
        [Test]
        public void TheRingIsThinAndOneUnitWide()
        {
            var mesh = new Mesh();
            try
            {
                PulseRingView.BuildRing(mesh);

                float nearest = float.MaxValue, farthest = 0f;
                foreach (Vector3 vertex in mesh.vertices)
                {
                    nearest = Mathf.Min(nearest, vertex.magnitude);
                    farthest = Mathf.Max(farthest, vertex.magnitude);
                }

                Assert.That(farthest, Is.EqualTo(1f).Within(1e-4f));
                Assert.That(nearest, Is.InRange(0.9f, 0.97f));
                Assert.That(mesh.triangles.Length, Is.GreaterThan(0));
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }
    }
}
