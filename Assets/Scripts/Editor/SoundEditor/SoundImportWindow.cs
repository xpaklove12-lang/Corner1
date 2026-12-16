using System.Collections.Generic;
using System.Linq;
using System.Text;

using UnityEditor;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 소리 가져오기 창. 가져오기 폴더에 넣은 wav를 보여 주고, 파일마다 반복과 출처를 적게 한 뒤
    /// "가져오기"를 누르면 FMOD 이벤트를 만들고 빌드한다. 결과와 FMOD 명령줄 기록을 창 아래에 보여 준다.
    /// </summary>
    public class SoundImportWindow : EditorWindow
    {
        private const float LOG_HEIGHT = 140f;

        private List<SoundImportItem> _items = new List<SoundImportItem>();
        private Vector2 _listScroll;
        private Vector2 _logScroll;
        private string _log = "";

        /// <summary>
        /// 메뉴에서 창을 연다.
        /// </summary>
        [MenuItem("EyeMaze/소리 가져오기")]
        private static void Open()
        {
            GetWindow<SoundImportWindow>("소리 가져오기");
        }

        void OnEnable()
        {
            Rescan();
        }

        void OnGUI()
        {
            EditorGUILayout.LabelField("소리 파일(wav)을 넣는 폴더", EditorStyles.boldLabel);
            EditorGUILayout.SelectableLabel(SoundImporter.ImportDir, EditorStyles.textField, GUILayout.Height(EditorGUIUtility.singleLineHeight));
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("폴더 열기")) EditorUtility.RevealInFinder(SoundImporter.ImportDir + "/");
                if (GUILayout.Button("다시 읽기")) Rescan();
            }
            EditorGUILayout.HelpBox(
                "파일 이름은 BGM_, SFX_, AMB_, UI_ 중 하나로 시작합니다. 예: BGM_Sadness2.wav → event:/BGM/Sadness2\n" +
                "음악(BGM)과 환경음(AMB)은 반복으로 들어갑니다. 이 폴더와 가져온 소리는 저장소에 올라가지 않고, 빌드된 뱅크만 올라갑니다.\n" +
                "가져오는 동안 FMOD Studio 창은 닫아 두세요.",
                MessageType.Info);

            _listScroll = EditorGUILayout.BeginScrollView(_listScroll);
            if (_items.Count == 0) EditorGUILayout.LabelField("폴더에 파일이 없습니다.");
            foreach (SoundImportItem item in _items) DrawItem(item);
            EditorGUILayout.EndScrollView();

            DrawImportButton();
            DrawLog();
        }

        /// <summary>
        /// 가져오기 폴더를 다시 읽어 목록을 새로 만든다. 적어 둔 출처는 지워진다.
        /// </summary>
        private void Rescan()
        {
            _items = SoundImporter.Scan();
            Repaint();
        }

        /// <summary>
        /// 파일 하나의 칸을 그린다. 가져올 수 없으면 이유만 보이고, 가져올 수 있으면 이벤트 경로와 반복, 출처 칸을 보이며 item에 입력을 저장한다.
        /// </summary>
        private void DrawItem(SoundImportItem item)
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField(item.FileName, EditorStyles.boldLabel);
                if (!item.IsValid)
                {
                    EditorGUILayout.HelpBox(item.Problem, MessageType.Warning);
                    return;
                }

                string state = item.Overwrites ? "이미 있는 이벤트를 덮어씀" : "새로 만듦";
                EditorGUILayout.LabelField("이벤트", $"{item.EventPath}   ({state}, {item.Seconds:0.0}초, {item.Channels}채널, {item.SampleRate}Hz)");
                item.Loop = EditorGUILayout.Toggle("반복", item.Loop);
                item.SourceIndex = EditorGUILayout.Popup("출처", item.SourceIndex, SoundImporter.SourceNames);
                item.Origin = EditorGUILayout.TextField("원본 이름·주소", item.Origin);
                item.License = EditorGUILayout.TextField("라이선스", item.License);
                item.NeedsCredit = EditorGUILayout.Toggle("크레딧 표기 필요", item.NeedsCredit);
                if (item.NeedsCredit)
                {
                    item.Author = EditorGUILayout.TextField("원작자", item.Author);
                    item.CreditText = EditorGUILayout.TextField("표기 문구", item.CreditText);
                }
            }
        }

        /// <summary>
        /// "가져오기" 버튼을 그린다. 가져올 파일이 없거나 출처를 고르지 않은 파일이 있거나 Play 중이면 누를 수 없다.
        /// 누르면 덮어쓸 이벤트가 있을 때 먼저 묻고, 가져오기를 돌린 뒤 결과를 기록 칸에 남기고 목록을 다시 읽는다.
        /// </summary>
        private void DrawImportButton()
        {
            List<SoundImportItem> todo = _items.Where(i => i.IsValid).ToList();
            bool missingSource = todo.Any(i => i.SourceIndex <= 0);
            bool missingCredit = todo.Any(SoundImporter.MissesCredit);
            // 게임은 Play를 켤 때 읽은 소리 묶음(뱅크)을 쓰므로, Play 중에 가져온 소리는 같은 Play에서 나지 않고 쓰는 중인 뱅크 파일을 덮어쓰게 된다.
            bool playing = EditorApplication.isPlayingOrWillChangePlaymode;
            if (missingSource) EditorGUILayout.HelpBox("출처를 고르지 않은 파일이 있습니다.", MessageType.Warning);
            if (missingCredit) EditorGUILayout.HelpBox("크레딧 표기가 필요한 파일에 원작자와 표기 문구를 적어 주세요.", MessageType.Warning);
            if (playing) EditorGUILayout.HelpBox("Play 중에는 가져올 수 없습니다. Play를 끈 뒤 가져와 주세요. 게임은 Play를 켤 때 읽은 소리만 냅니다.", MessageType.Info);

            using (new EditorGUI.DisabledScope(todo.Count == 0 || missingSource || missingCredit || playing))
            {
                if (!GUILayout.Button($"가져오기 ({todo.Count}개)", GUILayout.Height(28f))) return;
            }

            List<SoundImportItem> overwrites = todo.Where(i => i.Overwrites).ToList();
            if (overwrites.Count > 0)
            {
                string names = string.Join("\n", overwrites.Select(i => i.EventPath));
                if (!EditorUtility.DisplayDialog("덮어쓰기 확인", "이미 있는 이벤트의 소리를 바꿉니다.\n\n" + names, "덮어쓰기", "취소")) return;
            }

            var log = new StringBuilder();
            try
            {
                EditorUtility.DisplayProgressBar("소리 가져오기", "FMOD 이벤트를 만들고 빌드하는 중입니다.", 0.5f);
                SoundImporter.Run(_items, log);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            _log = log.ToString();
            Rescan();
            GUIUtility.ExitGUI();
        }

        /// <summary>
        /// 마지막 가져오기의 결과와 FMOD 명령줄 기록을 고를 수 있는 글로 보여 준다.
        /// </summary>
        private void DrawLog()
        {
            if (string.IsNullOrEmpty(_log)) return;
            EditorGUILayout.LabelField("기록", EditorStyles.boldLabel);
            _logScroll = EditorGUILayout.BeginScrollView(_logScroll, GUILayout.Height(LOG_HEIGHT));
            float height = EditorStyles.textArea.CalcHeight(new GUIContent(_log), position.width - 30f);
            EditorGUILayout.SelectableLabel(_log, EditorStyles.textArea, GUILayout.Height(height));
            EditorGUILayout.EndScrollView();
        }
    }
}
