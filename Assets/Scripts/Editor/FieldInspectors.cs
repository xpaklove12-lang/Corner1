using System.Linq;

using UnityEngine;

using UnityEditor;

namespace EyeMaze.EditorTools
{
    /// <summary>게임 흐름 인스펙터: 필드 화면과 눈 화면을 Play 없이 오가는 버튼을 보여준다.</summary>
    [CustomEditor(typeof(GameFlow))]
    public class GameFlowEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var f = (GameFlow)target;
            EditorGUILayout.LabelField($"지금 화면: {f.CurrentState}", EditorStyles.boldLabel);

            FieldNPC npc = f.CurrentNpc != null ? f.CurrentNpc
                : Object.FindObjectsByType<FieldNPC>(FindObjectsSortMode.None).FirstOrDefault(n => !n.TalkOnly);
            var roots = new Object[]
            {
                f, f.Cam != null ? f.Cam.transform : null,
                f.Director != null ? f.Director.gameObject : null,
                npc,
            };

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("필드 화면 보기", GUILayout.Height(26)))
                    EyeEditorOps.Run("필드 화면", () => { f.CurrentState = GameFlow.State.Encounter; f.ReturnToFieldNow(); }, roots);
                GUI.enabled = npc != null;
                if (GUILayout.Button(npc != null ? $"{npc.DisplayName} 눈 화면 보기" : "눈 화면 보기", GUILayout.Height(26)))
                    EyeEditorOps.Run("만남 화면", () => { f.CurrentState = GameFlow.State.Field; f.BeginEncounter(npc); }, roots);
                GUI.enabled = true;
            }

            // 필드 단서 표현 제거
            EditorGUILayout.HelpBox(
                "눈 화면에서는 '게임 디렉터'의 버튼으로 Play 없이 미로와 대화를 진행할 수 있다.", MessageType.None);
            EditorGUILayout.Space();
            DrawDefaultInspector();
        }
    }
}
