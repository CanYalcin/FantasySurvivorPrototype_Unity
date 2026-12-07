using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Core;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// Enforces the stateless enemy behaviour rule (TECHNICAL_DESIGN.md, Section 7.4) for every concrete
    /// <see cref="EnemyBehaviour"/> in the loaded assemblies, including those in Game.Runtime.
    /// </summary>
    public sealed class EnemyBehaviourRulesTests
    {
        private static IEnumerable<Type> ConcreteBehaviourTypes()
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetName().Name.StartsWith("Game.", StringComparison.Ordinal))
                .SelectMany(a => a.GetTypes())
                .Where(t => typeof(EnemyBehaviour).IsAssignableFrom(t) && !t.IsAbstract)
                .OrderBy(t => t.FullName);
        }

        [Test]
        public void AtLeastOneConcreteBehaviourExists()
        {
            // Guards the rule tests below against passing vacuously.
            Assert.That(ConcreteBehaviourTypes(), Is.Not.Empty);
        }

        [Test]
        public void BehavioursDeclareOnlyPrivateSerializedConfiguration()
        {
            var violations = new List<string>();
            foreach (Type behaviour in ConcreteBehaviourTypes())
            {
                // Check every class from the concrete behaviour up to (not including) ScriptableObject.
                for (Type type = behaviour; type != null && type != typeof(ScriptableObject); type = type.BaseType)
                {
                    const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
                    foreach (FieldInfo field in type.GetFields(flags))
                    {
                        bool isConfiguration = field.IsPrivate
                            && !field.IsInitOnly
                            && field.IsDefined(typeof(SerializeField), false)
                            && !field.IsDefined(typeof(NonSerializedAttribute), false);

                        if (!isConfiguration)
                            violations.Add($"{behaviour.Name}: field '{field.Name}' declared in {type.Name}");
                    }
                }
            }

            Assert.That(violations, Is.Empty,
                "Enemy behaviours may only declare private [SerializeField] configuration; per-enemy state belongs in CreateState().");
        }

        [Test]
        public void CreateStateReturnsANewStateEachCall()
        {
            foreach (Type behaviourType in ConcreteBehaviourTypes())
            {
                var behaviour = (EnemyBehaviour)ScriptableObject.CreateInstance(behaviourType);
                try
                {
                    EnemyBehaviourState first = behaviour.CreateState();
                    EnemyBehaviourState second = behaviour.CreateState();
                    Assert.That(first, Is.Not.Null, $"{behaviourType.Name}.CreateState() returned null.");
                    Assert.That(second, Is.Not.SameAs(first), $"{behaviourType.Name}.CreateState() returned a shared state instance.");
                }
                finally
                {
                    Object.DestroyImmediate(behaviour);
                }
            }
        }
    }
}
