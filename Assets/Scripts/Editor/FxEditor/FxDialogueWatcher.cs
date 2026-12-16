using UnityEditor;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 대사 CSV가 들어오거나 바뀌거나 지워지면 연출 편집기 줄 목록이 낡았다고 표시하고 열린 편집기 창을 다시 그린다.
    /// 작가가 고친 대사나 받아 온 대사를 "새로 읽기"를 누르지 않아도 줄 목록에 바로 반영하게 한다.
    /// </summary>
    public class FxDialogueWatcher : AssetPostprocessor
    {
        /// <summary>
        /// 애셋 가져오기가 끝날 때 바뀐 경로 중 대사 CSV가 있는지 본다.
        /// imported, deleted, moved, movedFrom 경로를 사용하며, 대사 CSV가 있으면 FxLineSource의 번호를 올리고 편집기 창을 다시 그린다.
        /// </summary>
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (!HasDialogue(imported) && !HasDialogue(deleted) && !HasDialogue(moved) && !HasDialogue(movedFrom)) return;
            FxLineSource.MarkChanged();
            foreach (FxEditorWindow window in Resources.FindObjectsOfTypeAll<FxEditorWindow>()) window.Repaint();
        }

        /// <summary>
        /// 경로 목록에 대사 폴더의 CSV가 있는지 본다.
        /// paths를 사용하며, 있으면 true를 반환한다.
        /// </summary>
        private static bool HasDialogue(string[] paths)
        {
            foreach (string path in paths)
            {
                if (path.StartsWith(FxLineSource.FOLDER + "/") && path.EndsWith(".csv", System.StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
    }
}
