using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>The swing visual shows exactly the area the melee arc hits (TECHNICAL_DESIGN.md, Section 9.1).</summary>
    public sealed class MeleeArcViewTests
    {
        [Test]
        public void FanMeshMatchesTheHitArea()
        {
            var mesh = new Mesh();
            try
            {
                MeleeArcView.BuildFan(mesh, 2f, 120f, 16);

                Vector3[] vertices = mesh.vertices;
                Assert.That(vertices.Length, Is.EqualTo(18));
                Assert.That(mesh.triangles.Length / 3, Is.EqualTo(16));

                float cos60 = Mathf.Cos(60f * Mathf.Deg2Rad);
                foreach (Vector3 vertex in vertices)
                    Assert.That(ArcRules.Contains(Vector2.zero, Vector2.right, 2f, cos60, vertex), Is.True, vertex.ToString());

                Vector2 first = vertices[1];
                Vector2 last = vertices[17];
                Assert.That(first.magnitude, Is.EqualTo(2f).Within(1e-4f));
                Assert.That(last.magnitude, Is.EqualTo(2f).Within(1e-4f));
                Assert.That(Mathf.Abs(Vector2.SignedAngle(Vector2.right, first)), Is.EqualTo(60f).Within(1e-3f));
                Assert.That(Vector2.SignedAngle(Vector2.right, first), Is.EqualTo(-Vector2.SignedAngle(Vector2.right, last)).Within(1e-3f));
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }
    }
}
