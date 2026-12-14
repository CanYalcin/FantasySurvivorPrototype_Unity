using Game.Core;
using Game.Runtime;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    /// <summary>Test-only boss attack that does nothing for a set time. Its begins are read through the boss's current attack.</summary>
    public sealed class TestAttack : BossAttack
    {
        [SerializeField] private float m_Seconds = 0.5f;
        [SerializeField] private bool m_Refuses;

        public static TestAttack Create(float recover = 0.5f, bool refuses = false, bool mayStartOffScreen = false)
        {
            var attack = CreateInstance<TestAttack>();
            Set(attack, ("m_RecoverSeconds", recover), ("m_Refuses", refuses), ("m_MayStartOffScreen", mayStartOffScreen));
            return attack;
        }

        /// <summary>Sets private configuration fields on any asset.</summary>
        public static void Set(Object target, params (string name, object value)[] fields)
        {
            var serialized = new SerializedObject(target);
            foreach ((string name, object value) in fields)
            {
                SerializedProperty property = serialized.FindProperty(name);
                switch (value)
                {
                    case int number when property.propertyType == SerializedPropertyType.Enum: property.enumValueIndex = number; break;
                    case int number: property.intValue = number; break;
                    case float number: property.floatValue = number; break;
                    case string text: property.stringValue = text; break;
                    case bool flag: property.boolValue = flag; break;
                    case Object reference: property.objectReferenceValue = reference; break;
                    case Vector2[] points:
                        property.arraySize = points.Length;
                        for (int i = 0; i < points.Length; i++)
                            property.GetArrayElementAtIndex(i).vector2Value = points[i];
                        break;
                    case Object[] references:
                        property.arraySize = references.Length;
                        for (int i = 0; i < references.Length; i++)
                            property.GetArrayElementAtIndex(i).objectReferenceValue = references[i];
                        break;
                    default: throw new System.ArgumentException($"{name}: unsupported value {value}");
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        public override bool CanBegin(Enemy boss, in EnemyTickContext context) => !m_Refuses;

        public override void Begin(Enemy boss, BossAttackState state, in EnemyTickContext context) => state.EndTime = context.RunTime + m_Seconds;

        public override bool Tick(Enemy boss, BossAttackState state, in EnemyTickContext context, float deltaTime) => context.RunTime >= state.EndTime;
    }
}
