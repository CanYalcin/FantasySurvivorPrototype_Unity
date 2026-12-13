using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Game.Core;
using Game.Runtime;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Game.Tests
{
    /// <summary>
    /// Enforces the stateless behaviour rule (TECHNICAL_DESIGN.md, Sections 7.4 and 7.6) for every concrete enemy and
    /// skill behaviour in the loaded assemblies, including those in Game.Runtime.
    /// </summary>
    public sealed class StatelessBehaviourRulesTests
    {
        private static IEnumerable<Type> ConcreteBehaviourTypes(Type baseType)
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetName().Name.StartsWith("Game.", StringComparison.Ordinal))
                .SelectMany(a => a.GetTypes())
                .Where(t => baseType.IsAssignableFrom(t) && !t.IsAbstract)
                .OrderBy(t => t.FullName);
        }

        [TestCase(typeof(EnemyBehaviour))]
        [TestCase(typeof(SkillBehaviour))]
        [TestCase(typeof(BossAttack))]
        public void AtLeastOneConcreteBehaviourExists(Type baseType)
        {
            // Guards the rule tests below against passing vacuously.
            Assert.That(ConcreteBehaviourTypes(baseType), Is.Not.Empty);
        }

        [TestCase(typeof(EnemyBehaviour))]
        [TestCase(typeof(SkillBehaviour))]
        [TestCase(typeof(BossAttack))]
        public void BehavioursDeclareOnlyPrivateSerializedConfiguration(Type baseType)
        {
            var violations = new List<string>();
            foreach (Type behaviour in ConcreteBehaviourTypes(baseType))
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
                "Behaviours may only declare private [SerializeField] configuration; per-instance state belongs in CreateState().");
        }

        [TestCase(typeof(EnemyBehaviour))]
        [TestCase(typeof(SkillBehaviour))]
        public void CreateStateReturnsANewStateEachCall(Type baseType)
        {
            foreach (Type behaviourType in ConcreteBehaviourTypes(baseType))
            {
                ScriptableObject behaviour = ScriptableObject.CreateInstance(behaviourType);
                try
                {
                    MethodInfo createState = behaviourType.GetMethod("CreateState", BindingFlags.Instance | BindingFlags.Public);
                    object first = createState.Invoke(behaviour, null);
                    object second = createState.Invoke(behaviour, null);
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
