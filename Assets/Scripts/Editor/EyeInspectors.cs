using UnityEngine;

using UnityEditor;

namespace EyeMaze.EditorTools
{
    /// <summary>디렉터 인스펙터: Play 없이 대화와 엔딩을 진행하는 버튼을 보여준다.</summary>
    [CustomEditor(typeof(EyeMazeDirector))]
    public class EyeMazeDirectorEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            var d = (EyeMazeDirector)target;
            Person p = d.Person;
            Object[] roots = EyeEditorOps.Roots(d);

            EditorGUILayout.LabelField("Play 없이 바로 플레이", EditorStyles.boldLabel);
            // 신뢰와 부담감을 없애며 상태 줄에서 신뢰와 부담감을 뺌
            if (p != null)
                EditorGUILayout.LabelField($"모드 {d.CurrentMode} · 동공 {p.Dilation * 100f:0}%", EditorStyles.miniBoldLabel);

            DialogueScript.Node node = d.Dialogue.CurrentNode;
            if (d.CurrentMode == EyeMazeDirector.Mode.Talk && node != null) GUILayout.Label(node.Situation, EyeEditorOps.Box);
            if (!string.IsNullOrEmpty(d.Messages.Text)) GUILayout.Label("<i>" + d.Messages.Text + "</i>", EyeEditorOps.Box);

            // 대화
            if (d.CurrentMode == EyeMazeDirector.Mode.Talk && node != null)
            {
                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField($"장면 '{node.Id}'  ·  {d.Client.Script?.Name}.csv", EditorStyles.miniLabel);
                var choices = d.Dialogue.CurrentChoices();
                for (int i = 0; i < choices.Count; i++)
                {
                    DialogueRunner.ChoiceView c = choices[i];
                    int idx = i;
                    string label = c.Available ? $"{i + 1}. {c.Text}" : $"{i + 1}. ??? (플래그 {c.Missing} 필요)";
                    if (GUILayout.Button(label)) EyeEditorOps.Run("대화 선택", () => d.Dialogue.ChooseOption(idx), roots);
                }
            }
            // 공통 선택지를 보이는 선택지 다음 번호로 표시
            if (d.Dialogue.CanReturnToStart && GUILayout.Button($"{d.Dialogue.CurrentChoices().Count + 1}. {d.Dialogue.ReturnText}"))
                EyeEditorOps.Run("처음 이야기로", d.Dialogue.ReturnToStart, roots);

            EditorGUILayout.Space(4);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("처음부터")) EyeEditorOps.Run("리셋", d.ResetAll, roots);
                using (new EditorGUI.DisabledScope(d.CurrentMode != EyeMazeDirector.Mode.Ending || d.Ending.HeartFinished))
                    if (GUILayout.Button("마음 다음 줄 ▶")) EyeEditorOps.Run("마음 다음 줄", d.Ending.NextHeartLine, roots);
            }
            if (d.Client.Endings != null && d.Client.Endings.Count > 0)
            {
                EditorGUILayout.LabelField("엔딩 바로 보기", EditorStyles.miniBoldLabel);
                using (new EditorGUILayout.HorizontalScope())
                    foreach (EndingDef e in d.Client.Endings)
                    {
                        if (e == null) continue;
                        string id = e.Id;
                        if (GUILayout.Button(id)) EyeEditorOps.Run("엔딩 보기", () => d.Ending.StartEnding(id, null), roots);
                    }
            }
            EditorGUILayout.HelpBox("모든 버튼은 Ctrl+Z로 되돌릴 수 있다.", MessageType.None);

            EditorGUILayout.Space();
            DrawDefaultInspector();
        }
    }
}
