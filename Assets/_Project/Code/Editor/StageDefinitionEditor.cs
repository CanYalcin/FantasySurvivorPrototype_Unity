using Game.Core;
using UnityEditor;
using UnityEngine;

namespace Game.Editor
{
    /// <summary>
    /// Stage Inspector with the obstacle layout tool: generates the layout from the stage's rules, saves it into the
    /// asset and previews it as a small map (TECHNICAL_DESIGN.md, Section 7.10).
    /// </summary>
    /// <remarks>The saved layout is plain data: it can be edited by hand afterwards and later code changes never move it.</remarks>
    [CustomEditor(typeof(StageDefinition))]
    public sealed class StageDefinitionEditor : UnityEditor.Editor
    {
        private const float k_MaxPreviewSize = 360f;
        private static readonly Color s_Ground = new Color(0.16f, 0.17f, 0.19f);
        private static readonly Color s_Border = new Color(0.85f, 0.85f, 0.85f);
        private static readonly Color s_Clear = new Color(0.4f, 0.75f, 0.45f, 0.6f);
        private static readonly Color s_Obstacle = new Color(0.75f, 0.72f, 0.65f);

        /// <summary>Generates the stage's layout from its rules and saves the asset. Returns the number placed.</summary>
        public static int Generate(StageDefinition stage)
        {
            ObstacleData[] obstacles = ObstacleLayoutGenerator.Generate(stage.LayoutSettings, stage.PlayAreaSize);
            Undo.RecordObject(stage, "Generate Obstacles");
            stage.SetObstacles(obstacles);
            EditorUtility.SetDirty(stage);
            AssetDatabase.SaveAssetIfDirty(stage);
            return obstacles.Length;
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var stage = (StageDefinition)target;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Obstacle layout", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Generate Obstacles"))
                    Generate(stage);

                if (GUILayout.Button("Clear Obstacles"))
                {
                    Undo.RecordObject(stage, "Clear Obstacles");
                    stage.SetObstacles(new ObstacleData[0]);
                    EditorUtility.SetDirty(stage);
                    AssetDatabase.SaveAssetIfDirty(stage);
                }
            }

            int placed = stage.Obstacles.Count;
            int requested = stage.LayoutSettings.Count;
            string status = $"Placed {placed} of {requested}";
            if (placed < requested)
                EditorGUILayout.HelpBox(status + ". The area is too small or the gap too large for the requested count.", placed == 0 ? MessageType.Info : MessageType.Warning);
            else
                EditorGUILayout.LabelField(status);

            DrawPreview(stage);
        }

        private static void DrawPreview(StageDefinition stage)
        {
            Vector2 area = stage.PlayAreaSize;
            if (area.x <= 0f || area.y <= 0f)
                return;

            float width = Mathf.Min(EditorGUIUtility.currentViewWidth - 40f, k_MaxPreviewSize);
            float height = width * area.y / area.x;
            Rect rect = GUILayoutUtility.GetRect(width, height, GUILayout.ExpandWidth(false));
            if (Event.current.type != EventType.Repaint)
                return;

            float scale = rect.width / area.x;
            Vector2 centre = rect.center;
            Vector2 ToPreview(Vector2 world) => new Vector2(centre.x + world.x * scale, centre.y - world.y * scale);

            EditorGUI.DrawRect(rect, s_Ground);
            Handles.color = s_Border;
            Handles.DrawSolidRectangleWithOutline(rect, Color.clear, s_Border);

            Handles.color = s_Clear;
            Handles.DrawWireDisc(ToPreview(Vector2.zero), Vector3.forward, stage.LayoutSettings.StartClearRadius * scale);

            Handles.color = s_Obstacle;
            for (int i = 0; i < stage.Obstacles.Count; i++)
            {
                ObstacleData obstacle = stage.Obstacles[i];
                Handles.DrawSolidDisc(ToPreview(obstacle.Position), Vector3.forward, Mathf.Max(1f, obstacle.Radius * scale));
            }
        }
    }
}
