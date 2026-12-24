using System;
using System.Collections.Generic;

using UnityEditor;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 대사 편집기 오른쪽의 속성 칸. 고른 항목의 ID, 대사, 설정, 이동 대상, 반응을 보여 주고 고친다.
    /// 고칠 때는 Edit를 불러 창이 되돌리기 기록을 남기게 한다.
    /// </summary>
    public class DialogueEntryInspector
    {
        private const string NONE = "(없음)";
        private const string ID_KEY = "ID";
        private const string TEXT_CONTROL = "DialogueInspectorText";
        private const string FIELD_CONTROL = "DialogueInspectorField/";
        private const float LABEL_WIDTH = 96f;
        private const float FLAG_TEXT_HEIGHT = 120f;

        // 글이 길어 이름표 아래에 여러 줄로 보이는 설정
        private static readonly string[] LONG_KEYS = { "voice", "description", "memo", "note", "context", "en", "ja" };

        private Vector2 _scroll;
        private GUIStyle _wrap;
        // 설정 추가에서 고른 이름. 값을 쓰기 전까지 빈 칸으로 보인다.
        private string _pendingKey;
        private int _pendingEntry = -1;
        // 쓰는 중이라 아직 문서에 넣지 않은 설정 값과, 그 값을 쓰기 시작한 항목. 다른 항목을 골라도 원래 항목에 넣는다.
        private int _draftEntry = -1;
        private string _draftKey;
        private string _draftText;
        private string _draftOld;
        private bool _draftDone;
        // 줄을 나눠 새로 생긴 빈 줄. 다음에 그릴 때 그 칸에 입력을 준다.
        private int _focusText = -1;

        public Action<string, Action<DialogueSourceDocument>> Edit { get; set; }
        public Action<int> DeleteRequested { get; set; }
        public Action<int> SelectRequested { get; set; }
        /// <summary>순서를 다른 화면이 옮겼으면 true를 반환한다. false면 문서 순서로 한 칸 옮긴다</summary>
        public Func<int, int, bool> MoveRequested { get; set; }
        public Action<string> Notify { get; set; }

        /// <summary>쓰는 중이라 아직 문서에 넣지 않은 설정 값이 있는지</summary>
        public bool HasDraft => _draftEntry >= 0 && _draftText != _draftOld;

        /// <summary>
        /// 고른 항목의 속성을 그린다.
        /// rect, doc, selected, editable을 사용하며, 고칠 때는 Edit를, 다른 항목으로 갈 때는 SelectRequested를 부른다.
        /// </summary>
        public void Draw(Rect rect, DialogueSourceDocument doc, int selected, bool editable)
        {
            if (_wrap == null) _wrap = new GUIStyle(EditorStyles.textArea) { wordWrap = true };
            // 이름표 너비의 기본값은 창 전체 너비를 따라 커져 글 칸을 밀어내므로, 이 칸에 맞게 정한다.
            float labelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = LABEL_WIDTH;
            GUILayout.BeginArea(rect);
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            if (doc == null || selected < 0 || selected >= doc.Entries.Count) DrawHelp();
            else
            {
                using (new EditorGUI.DisabledScope(!editable))
                    DrawEntry(doc, selected);
            }
            EditorGUILayout.EndScrollView();
            GUILayout.EndArea();
            EditorGUIUtility.labelWidth = labelWidth;
            // 그리는 도중에 칸의 수가 바뀌지 않게 다 그린 뒤에 넣는다.
            if (_draftDone) CommitDraft();
        }

        /// <summary>
        /// 쓰던 설정 값을 그 값을 쓰기 시작한 항목에 넣는다. 고른 항목이나 문서의 구조가 바뀌기 전에 부른다.
        /// 쓰던 값과 항목을 사용하며, 값이 바뀌었으면 Edit를 부르고 쓰던 값을 비운다.
        /// </summary>
        public void CommitDraft()
        {
            int index = _draftEntry;
            string key = _draftKey, text = _draftText;
            bool changed = HasDraft;
            DropDraft();
            if (!changed) return;
            if (key == ID_KEY)
            {
                Rename(index, text);
                return;
            }
            if (_pendingEntry == index && _pendingKey == key && text.Trim().Length > 0) _pendingKey = null;
            Edit?.Invoke("설정 수정", d => SetSetting(d, index, key, text));
        }

        /// <summary>
        /// 쓰던 설정 값을 문서에 넣지 않고 버린다. 문서를 새로 읽을 때 부른다.
        /// 입력값은 없으며, 쓰던 값을 비운다.
        /// </summary>
        public void DropDraft()
        {
            _draftEntry = -1;
            _draftDone = false;
        }

        /// <summary>
        /// 글 칸의 입력을 끝낸다. 글 칸은 화면에서의 순서로 쓰던 글을 기억하므로, 보이는 내용이 바뀌기 전에 끝내야 앞의 글이 다른 줄에 들어가지 않는다.
        /// 입력값은 없으며, 키보드 입력을 받는 칸을 비운다.
        /// </summary>
        public static void StopTyping()
        {
            GUIUtility.keyboardControl = 0;
            EditorGUIUtility.editingTextField = false;
        }

        /// <summary>
        /// 항목의 구조나 순서를 바꾼다. 쓰던 글이 바뀐 자리의 다른 줄에 들어가지 않게 먼저 입력을 끝낸다.
        /// label과 action을 사용하며, 쓰던 값을 넣고 Edit를 부른다.
        /// </summary>
        private void Change(string label, Action<DialogueSourceDocument> action)
        {
            CommitDraft();
            StopTyping();
            Edit?.Invoke(label, action);
        }

        /// <summary>
        /// 설정 값이나 ID를 쓰는 칸을 그린다. Enter를 누르거나 칸을 벗어나면 쓰기 시작한 항목에 확정된다. 긴 글 설정은 여러 줄로 보인다.
        /// index(항목), key(설정 이름), value(지금 값)를 사용하며, 쓰던 값을 바꾼다.
        /// </summary>
        private void DrawField(int index, string key, string value)
        {
            bool drafting = _draftEntry == index && _draftKey == key;
            string shown = drafting ? _draftText : value;
            string control = FIELD_CONTROL + key;
            string text;
            if (IsLong(key))
            {
                Rect rect = GUILayoutUtility.GetRect(new GUIContent(shown + "\n "), _wrap, GUILayout.ExpandWidth(true));
                GUI.SetNextControlName(control);
                text = EditorGUI.TextField(rect, shown, _wrap);
            }
            else
            {
                GUI.SetNextControlName(control);
                text = EditorGUILayout.TextField(key, shown);
            }
            if (text != shown)
            {
                if (!drafting)
                {
                    CommitDraft();
                    _draftEntry = index;
                    _draftKey = key;
                    _draftOld = value;
                }
                _draftText = text;
                return;
            }
            if (drafting && Event.current.type != EventType.Layout)
                _draftDone = !EditorGUIUtility.editingTextField || GUI.GetNameOfFocusedControl() != control;
        }

        /// <summary>
        /// 아무것도 고르지 않았을 때 사용법을 보여 준다.
        /// 입력값은 없다.
        /// </summary>
        private static void DrawHelp()
        {
            EditorGUILayout.HelpBox(
                "노드나 줄을 클릭하면 여기서 고친다. 이 칸의 왼쪽 경계를 끌면 너비가 바뀐다.\n\n" +
                "· 휠: 확대·축소, Space+끌기, 가운데 단추, Alt+끌기: 화면 이동, F: 모두 보기\n" +
                "· 빈 곳 끌기: 범위 선택, Shift+클릭: 노드 더하기·빼기. 고른 노드를 끌면 함께 옮겨진다.\n" +
                "· 노드 오른쪽 아래 모서리를 끌면 크기가 바뀐다. 우클릭 '크기 자동으로'로 되돌린다. 빈 곳 우클릭으로 모든 노드의 위치와 크기를 한꺼번에 되돌린다.\n" +
                "· 장면(대사) → 선택지(주황) → 반응(대사) 순서로 노드가 이어진다. 위에서 아래로 내려간다. 노드 아래쪽 점을 끌어 대상 노드에 놓으면 연결되고, 빈 곳에 놓으면 연결이 끊어진다.\n" +
                "· 이미 그려진 화살표의 선이나 끝점을 직접 잡아 다른 노드로 옮기거나 빈 곳에 놓아 뗄 수 있다.\n" +
                "· 오프닝 장소 선택지와 오프닝 독백(@wake) 노드도 같은 방식으로 분기 대사창과 메인 독백을 잇고 뗄 수 있다.\n" +
                "· 대사 줄 끌기: 같은 노드 안에서 순서 바꾸기 (Esc 취소). 대사가 여러 줄인 노드는 제목을 끌어 옮긴다.\n" +
                "· 줄 더블클릭: 그 자리에서 글 고치기 (Enter 확정, Shift+Enter 줄바꿈, Esc 취소)\n" +
                "· 우클릭: 추가, 순서, 삭제\n" +
                "· UI와 Flags 문서는 목록으로 나온다. 위 칸에서 검색하고, 방향키 위아래로 앞뒤 글을 고르고, 묶음 제목을 눌러 접는다.\n" +
                "· Ctrl+S: Markdown 저장, Ctrl+Z / Ctrl+Y: 되돌리기\n\n" +
                "게임 CSV는 '게임에 반영'을 눌러야 바뀐다.", MessageType.Info);
        }

        /// <summary>
        /// 항목 하나의 속성 칸을 그린다.
        /// doc과 index를 사용한다.
        /// </summary>
        private void DrawEntry(DialogueSourceDocument doc, int index)
        {
            DialogueSourceEntry e = doc.Entries[index];
            bool top = DialogueSourceDocument.IsTopSection(e.Section);
            EditorGUILayout.LabelField($"{e.Section} {e.Id}", EditorStyles.boldLabel);
            if (e.SourceLine > 0) EditorGUILayout.LabelField($"Markdown {e.SourceLine}줄", EditorStyles.miniLabel);
            if (!top) DrawOwnerLink(doc, index);

            if (top) DrawId(doc, index);
            EditorGUILayout.Space(4f);
            DrawTexts(doc, index);
            EditorGUILayout.Space(4f);
            DrawSettings(doc, index);

            if (e.Section == DialogueSourceDocument.SECTION_CHOICE)
            {
                EditorGUILayout.Space(4f);
                DrawReplies(doc, index);
            }
            if (e.Section == DialogueSourceDocument.SECTION_SCENE)
            {
                EditorGUILayout.Space(4f);
                DrawChoices(doc, index);
            }
            if (e.Section == DialogueSourceDocument.SECTION_SCENE || e.Section == DialogueSourceDocument.SECTION_ENDING
                || (e.Section == DialogueSourceDocument.SECTION_LINE && DialogueSourceDocument.IsWakeId(e.Id)))
            {
                EditorGUILayout.Space(4f);
                DrawIncoming(doc, index);
            }

            EditorGUILayout.Space(8f);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("위로")) Move(doc, index, -1);
            if (GUILayout.Button("아래로")) Move(doc, index, 1);
            if (GUILayout.Button("삭제")) DeleteRequested?.Invoke(index);
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// 선택지나 반응이 속한 장면으로 가는 단추를 그린다.
        /// doc과 index를 사용한다.
        /// </summary>
        private void DrawOwnerLink(DialogueSourceDocument doc, int index)
        {
            int owner = doc.OwnerOf(index);
            if (owner < 0) return;
            if (GUILayout.Button($"↑ scene {doc.Entries[owner].Id}", EditorStyles.miniButton)) SelectRequested?.Invoke(owner);
            if (doc.Entries[index].Section != DialogueSourceDocument.SECTION_REPLY) return;
            int choice = index - 1;
            while (choice > owner && doc.Entries[choice].Section == DialogueSourceDocument.SECTION_REPLY) choice--;
            if (GUILayout.Button($"↑ choice {Short(doc.Entries[choice].Text)}", EditorStyles.miniButton)) SelectRequested?.Invoke(choice);
        }

        /// <summary>
        /// 2단계 항목의 ID 칸을 그린다. 장면과 결말의 ID를 바꾸면 같은 문서의 이동 대상도 바뀐다. line은 정해진 문구 ID에서 고른다.
        /// doc과 index를 사용한다.
        /// </summary>
        private void DrawId(DialogueSourceDocument doc, int index)
        {
            DialogueSourceEntry e = doc.Entries[index];
            EditorGUILayout.BeginHorizontal();
            DrawField(index, ID_KEY, e.Id);
            if (e.Section == DialogueSourceDocument.SECTION_LINE && GUILayout.Button("▼", EditorStyles.miniButton, GUILayout.Width(22f)))
            {
                var menu = new GenericMenu();
                foreach (string option in DialogueSourceEdits.LINE_IDS)
                {
                    string value = option;
                    menu.AddItem(new GUIContent(value), value == e.Id, () => Rename(index, value));
                }
                menu.ShowAsContext();
            }
            EditorGUILayout.EndHorizontal();
        }

        /// <summary>
        /// ID를 바꾸고, 못 바꾸면 이유를 알린다.
        /// index와 id를 사용하며, Edit를 부른다.
        /// </summary>
        private void Rename(int index, string id)
        {
            string error = null;
            Change("ID 변경", d => error = DialogueSourceEdits.Rename(d, index, id));
            if (error != null) Notify?.Invoke(error);
        }

        /// <summary>
        /// 대사 칸을 그린다. line·ending·talk·wake_choice는 문단마다 칸을 두고 줄을 더하거나 빼고 옮길 수 있다.
        /// 여러 줄 대사 칸에서 Enter로 줄을 나누면 그 자리에서 다음 줄로 나뉜다.
        /// doc과 index를 사용한다.
        /// </summary>
        private void DrawTexts(DialogueSourceDocument doc, int index)
        {
            DialogueSourceEntry e = doc.Entries[index];
            if (!DialogueSourceDocument.IsMultiRow(e.Section))
            {
                string label = e.Section == DialogueSourceDocument.SECTION_SCENE ? "상황 글"
                    : e.Section == DialogueSourceDocument.SECTION_CHOICE ? "선택지 글"
                    : e.Section == DialogueSourceDocument.SECTION_FLAG ? "파편 조사·설명 글"
                    : "반응 글";
                EditorGUILayout.LabelField(label);
                string text = EditorGUILayout.TextArea(e.Text, _wrap, GUILayout.MinHeight(e.Section == DialogueSourceDocument.SECTION_FLAG ? FLAG_TEXT_HEIGHT : 48f));
                if (text != e.Text) Edit?.Invoke("대사 수정", d => d.Entries[index].SetText(Flatten(text)));
                return;
            }

            string multiLabel = e.Section == DialogueSourceDocument.SECTION_WAKE_CHOICE ? "장소 선택지 (한 칸이 선택지 하나)"
                : e.Section == DialogueSourceDocument.SECTION_SCENE ? "상황 글 (한 칸이 CSV 한 줄)"
                : e.Section == DialogueSourceDocument.SECTION_FUSION ? "대화 중 심정 (한 칸이 CSV 한 줄)"
                : e.Section == DialogueSourceDocument.SECTION_UI ? "한국어 문구 (한 칸이 CSV 한 줄)"
                : "대사 (한 칸이 CSV 한 줄)";
            EditorGUILayout.LabelField(multiLabel);
            for (int t = 0; t < e.Texts.Count; t++)
            {
                int k = t;
                EditorGUILayout.BeginHorizontal();
                // 아래 단추가 줄을 옮기거나 지운 뒤의 글과 견주면 앞의 글을 다시 써넣게 되므로, 그리기 전의 글과 견준다.
                string before = e.Texts[k];
                GUI.SetNextControlName(TEXT_CONTROL + k);
                string text = EditorGUILayout.TextArea(before, _wrap, GUILayout.MinHeight(34f));
                EditorGUILayout.BeginVertical(GUILayout.Width(22f));
                if (GUILayout.Button("↑", EditorStyles.miniButton) && k > 0)
                    Change("대사 순서", d => Swap(d.Entries[index].Texts, k, k - 1));
                if (GUILayout.Button("↓", EditorStyles.miniButton) && k < e.Texts.Count - 1)
                    Change("대사 순서", d => Swap(d.Entries[index].Texts, k, k + 1));
                if (e.Section == DialogueSourceDocument.SECTION_LINE)
                {
                    string currentSound = k == 0 ? e.Get("sound") : "";
                    string tip = currentSound.Length > 0 ? $"효과음: {currentSound} (클릭해 변경·해제)" : "이 줄에 효과음(sound) 지정";
                    if (GUILayout.Button(new GUIContent("♪", tip), EditorStyles.miniButton))
                        ShowSoundMenu(index, k, currentSound);
                }
                if (GUILayout.Button("✕", EditorStyles.miniButton))
                    Change("대사 삭제", d => d.Entries[index].Texts.RemoveAt(k));
                EditorGUILayout.EndVertical();
                EditorGUILayout.EndHorizontal();
                if (text == before) continue;
                Edit?.Invoke("대사 수정", d => SetParagraph(d.Entries[index], k, text));
                if (!text.Contains("\n")) continue;
                // 글 칸에는 나누기 전의 글이 남아 있어, 그대로 이어 쓰면 나눈 글이 한 번 더 들어간다.
                StopTyping();
                // 입력을 주면 글이 모두 선택되므로, 지워질 글이 없는 빈 줄에만 준다.
                if (doc.Entries[index].Texts[k + 1].Length == 0) _focusText = k + 1;
                break;
            }
            if (_focusText >= 0 && Event.current.type == EventType.Repaint)
            {
                EditorGUI.FocusTextInControl(TEXT_CONTROL + _focusText);
                _focusText = -1;
                HandleUtility.Repaint();
            }
            if (GUILayout.Button("+ 줄 추가")) Change("대사 추가", d => d.Entries[index].Texts.Add("새 대사"));
            if (e.Settings.Count > 0 && e.Texts.Count > 1)
                EditorGUILayout.HelpBox("설정은 첫 줄에만 붙는다.", MessageType.None);
        }

        /// <summary>
        /// 설정 칸을 그린다. goto와 ending은 문서의 장면과 결말에서, emotion은 정해진 감정에서 고를 수 있다.
        /// doc과 index를 사용한다.
        /// </summary>
        private void DrawSettings(DialogueSourceDocument doc, int index)
        {
            DialogueSourceEntry e = doc.Entries[index];
            EditorGUILayout.LabelField("설정", EditorStyles.boldLabel);
            foreach (DialogueSourceSetting s in e.Settings.ToArray())
            {
                string key = s.Key;
                if (IsLong(key)) EditorGUILayout.LabelField(key);
                EditorGUILayout.BeginHorizontal();
                DrawField(index, key, s.Value);
                List<string> options = OptionsOf(doc, key, e);
                if (options != null && GUILayout.Button("▼", EditorStyles.miniButton, GUILayout.Width(22f))) ShowOptions(doc, index, key, options);
                if (GUILayout.Button("✕", EditorStyles.miniButton, GUILayout.Width(22f))) Change("설정 삭제", d => d.Entries[index].Set(key, ""));
                EditorGUILayout.EndHorizontal();
            }

            if (_pendingEntry == index && _pendingKey != null && !e.Settings.Exists(s => s.Key == _pendingKey))
            {
                string key = _pendingKey;
                if (IsLong(key)) EditorGUILayout.LabelField(key);
                DrawField(index, key, "");
            }

            if (EditorGUILayout.DropdownButton(new GUIContent("+ 설정 추가"), FocusType.Passive))
            {
                var menu = new GenericMenu();
                foreach (string key in DialogueSourceDocument.KNOWN_KEYS)
                {
                    if (e.Settings.Exists(s => s.Key == key)) continue;
                    string k = key;
                    List<string> options = OptionsOf(doc, k, e);
                    if (options != null && options.Count > 0)
                        foreach (string option in options) { string v = option; menu.AddItem(new GUIContent($"{k}/{v}"), false, () => Change("설정 추가", d => SetSetting(d, index, k, v))); }
                    else menu.AddItem(new GUIContent(k), false, () => { _pendingKey = k; _pendingEntry = index; });
                }
                menu.ShowAsContext();
            }
        }

        /// <summary>
        /// 긴 글을 쓰는 설정인지 본다.
        /// key를 사용하며, 여러 줄로 보일 설정이면 true를 반환한다.
        /// </summary>
        private static bool IsLong(string key) => Array.IndexOf(LONG_KEYS, key) >= 0;

        /// <summary>
        /// 설정 값을 바꾼다. goto나 ending은 결과 분기 조건이 없을 때 서로를 비우는 연결 규칙을 따른다.
        /// d, index, key, value를 사용하며, 항목 설정을 바꾼다.
        /// </summary>
        private static void SetSetting(DialogueSourceDocument d, int index, string key, string value)
        {
            if (key == "goto" && value.Length > 0 && d.Entries[index].Section == DialogueSourceDocument.SECTION_CHOICE) DialogueSourceEdits.Link(d, index, DialogueSourceDocument.SECTION_SCENE, value);
            else if (key == "ending" && value.Length > 0 && d.Entries[index].Section == DialogueSourceDocument.SECTION_CHOICE) DialogueSourceEdits.Link(d, index, DialogueSourceDocument.SECTION_ENDING, value);
            else d.Entries[index].Set(key, value);
        }

        /// <summary>
        /// 설정에서 고를 수 있는 값을 모은다.
        /// doc, key, entry를 사용하며, 값 목록 또는 (자유 입력이면) null을 반환한다.
        /// </summary>
        private static List<string> OptionsOf(DialogueSourceDocument doc, string key, DialogueSourceEntry entry)
        {
            switch (key)
            {
                case "goto":
                    if (entry.Section == DialogueSourceDocument.SECTION_WAKE_CHOICE || entry.Section == DialogueSourceDocument.SECTION_LINE)
                    {
                        var targets = new List<string>();
                        foreach (DialogueSourceEntry e in doc.Entries)
                            if (e.Section == DialogueSourceDocument.SECTION_LINE && e.Id.Length > 0 && !targets.Contains(e.Id)) targets.Add(e.Id);
                        foreach (string sceneId in doc.IdsOf(DialogueSourceDocument.SECTION_SCENE))
                            if (!targets.Contains(sceneId)) targets.Add(sceneId);
                        targets.Add(DialogueSourceEdits.END_GOTO);
                        return targets;
                    }
                    var gotos = doc.IdsOf(DialogueSourceDocument.SECTION_SCENE);
                    gotos.Add(DialogueSourceEdits.MAZE_GOTO);
                    gotos.Add(DialogueSourceEdits.NEXT_SCENE_GOTO);
                    return gotos;
                case "ending": return doc.IdsOf(DialogueSourceDocument.SECTION_ENDING);
                case "emotion": return new List<string>(Array.ConvertAll(ClientEmotionCsv.VALUES.Split(','), v => v.Trim()));
                case "sound": return new List<string>(Enum.GetNames(typeof(SoundCue)));
                case "speaker": return new List<string> { DialogueScript.PlayerSpeaker, TalkScript.Narration, TalkScript.Unknown };
                case "back": return new List<string> { DialogueScript.NoBack, DialogueScript.NoExit };
                default: return null;
            }
        }

        /// <summary>
        /// 대사 한 줄에 붙일 효과음(SoundCue) 고르기 메뉴를 띄운다.
        /// index, textIndex, current(현재 지정된 효과음 이름)를 사용하며, 고르면 Edit와 SelectRequested를 부른다.
        /// </summary>
        private void ShowSoundMenu(int index, int textIndex, string current)
        {
            var menu = new GenericMenu();
            menu.AddItem(new GUIContent(NONE), current.Length == 0, () =>
            {
                int selected = index;
                Change("효과음 해제", d => selected = DialogueSourceEdits.SetLineSound(d, index, textIndex, ""));
                SelectRequested?.Invoke(selected);
            });
            menu.AddSeparator("");
            foreach (string name in Enum.GetNames(typeof(SoundCue)))
            {
                string cue = name;
                menu.AddItem(new GUIContent(cue), cue == current, () =>
                {
                    int selected = index;
                    Change("효과음 지정", d => selected = DialogueSourceEdits.SetLineSound(d, index, textIndex, cue));
                    SelectRequested?.Invoke(selected);
                });
            }
            menu.ShowAsContext();
        }

        /// <summary>
        /// 설정 값 고르기 메뉴를 띄운다.
        /// doc, index, key, options를 사용하며, 고르면 Edit를 부른다.
        /// </summary>
        private void ShowOptions(DialogueSourceDocument doc, int index, string key, List<string> options)
        {
            var menu = new GenericMenu();
            string current = doc.Entries[index].Get(key);
            foreach (string option in options)
            {
                string v = option;
                menu.AddItem(new GUIContent(v), v == current, () => Change("설정 수정", d => SetSetting(d, index, key, v)));
            }
            menu.ShowAsContext();
        }

        /// <summary>
        /// 선택지의 반응 줄 목록을 그린다. 줄마다 글, 주인공의 생각 표시, 순서, 삭제가 있다.
        /// doc과 index(선택지 위치)를 사용한다.
        /// </summary>
        private void DrawReplies(DialogueSourceDocument doc, int index)
        {
            EditorGUILayout.LabelField("반응 (한 칸이 한 줄)", EditorStyles.boldLabel);
            foreach (int r in doc.RepliesOf(index))
            {
                int reply = r;
                DialogueSourceEntry e = doc.Entries[reply];
                EditorGUILayout.BeginHorizontal();
                string text = EditorGUILayout.TextArea(e.Text, _wrap, GUILayout.MinHeight(34f));
                EditorGUILayout.BeginVertical(GUILayout.Width(44f));
                bool thought = GUILayout.Toggle(e.Get("speaker") == DialogueScript.PlayerSpeaker, "생각", EditorStyles.miniButton);
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("↑", EditorStyles.miniButtonLeft)) Change("반응 순서", d => DialogueSourceEdits.MoveReply(d, reply, -1));
                if (GUILayout.Button("↓", EditorStyles.miniButtonRight)) Change("반응 순서", d => DialogueSourceEdits.MoveReply(d, reply, 1));
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("…", EditorStyles.miniButtonLeft)) SelectRequested?.Invoke(reply);
                if (GUILayout.Button("✕", EditorStyles.miniButtonRight)) Change("반응 삭제", d => DialogueSourceEdits.Remove(d, reply));
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.EndVertical();
                EditorGUILayout.EndHorizontal();
                if (text != e.Text) Edit?.Invoke("반응 수정", d => d.Entries[reply].SetText(Flatten(text)));
                if (thought != (e.Get("speaker") == DialogueScript.PlayerSpeaker))
                    Change("반응 화자", d => d.Entries[reply].Set("speaker", thought ? DialogueScript.PlayerSpeaker : ""));
            }
            if (GUILayout.Button("+ 반응 추가")) Change("반응 추가", d => DialogueSourceEdits.AddReply(d, index, -1));
        }

        /// <summary>
        /// 장면의 선택지 목록을 그린다. 누르면 그 선택지를 고른다.
        /// doc과 index(장면 위치)를 사용한다.
        /// </summary>
        private void DrawChoices(DialogueSourceDocument doc, int index)
        {
            EditorGUILayout.LabelField("선택지", EditorStyles.boldLabel);
            List<int> choices = doc.ChoicesOf(index);
            for (int k = 0; k < choices.Count; k++)
                if (GUILayout.Button($"{k + 1}. {Short(doc.Entries[choices[k]].Text)}", EditorStyles.miniButton)) SelectRequested?.Invoke(choices[k]);
            if (choices.Count > 3) EditorGUILayout.HelpBox("선택지는 3개까지 넣을 수 있다.", MessageType.Warning);
            if (GUILayout.Button("+ 선택지 추가"))
            {
                int added = -1;
                Change("선택지 추가", d => added = DialogueSourceEdits.AddChoice(d, index));
                if (added >= 0) SelectRequested?.Invoke(added);
            }
        }

        /// <summary>
        /// 이 장면, 결말, 또는 오프닝 대사창으로 오는 연결 목록을 그린다.
        /// doc과 index를 사용한다.
        /// </summary>
        private void DrawIncoming(DialogueSourceDocument doc, int index)
        {
            List<int> refs = DialogueSourceEdits.ReferencesTo(doc, index);
            EditorGUILayout.LabelField($"여기로 오는 연결 {refs.Count}개", EditorStyles.boldLabel);
            foreach (int c in refs)
            {
                DialogueSourceEntry e = doc.Entries[c];
                string label;
                if (e.Section == DialogueSourceDocument.SECTION_CHOICE)
                {
                    int owner = doc.OwnerOf(c);
                    string from = owner >= 0 ? doc.Entries[owner].Id : NONE;
                    label = $"{from}: {Short(e.Text)}";
                }
                else if (e.Section == DialogueSourceDocument.SECTION_WAKE_CHOICE)
                {
                    label = $"장소 선택: {Short(e.Text)}";
                }
                else
                {
                    label = $"{e.Section} {e.Id}: {Short(e.Text)}";
                }
                if (GUILayout.Button(label, EditorStyles.miniButton)) SelectRequested?.Invoke(c);
            }
        }

        /// <summary>
        /// 항목을 종류에 맞게 한 칸 옮기고 옮긴 항목을 계속 고른다.
        /// doc, index, direction을 사용하며, Edit와 SelectRequested를 부른다.
        /// </summary>
        private void Move(DialogueSourceDocument doc, int index, int direction)
        {
            if (MoveRequested != null && MoveRequested(index, direction)) return;
            int moved = index;
            Change("순서 변경", d => moved = DialogueGraphView.MoveEntry(d, index, direction));
            SelectRequested?.Invoke(moved);
        }

        /// <summary>
        /// 여러 줄 대사의 한 칸을 바꾼다. 칸 안에서 줄을 나눴으면 그 자리에서 다음 칸으로 나눈다.
        /// e, k, text를 사용하며, e.Texts를 바꾼다.
        /// </summary>
        private static void SetParagraph(DialogueSourceEntry e, int k, string text)
        {
            string[] parts = text.Replace("\r", "").Split('\n');
            e.Texts[k] = parts[0].Trim();
            for (int p = 1; p < parts.Length; p++) e.Texts.Insert(k + p, parts[p].Trim());
        }

        /// <summary>
        /// 한 줄 대사 칸의 줄바꿈을 띄어쓰기로 바꾼다.
        /// text를 사용하며, 한 줄 글을 반환한다.
        /// </summary>
        private static string Flatten(string text) => text.Replace("\r", "").Replace("\n", " ");

        /// <summary>
        /// 목록의 두 칸을 바꾼다.
        /// list, a, b를 사용하며, list를 바꾼다.
        /// </summary>
        private static void Swap(List<string> list, int a, int b) => (list[a], list[b]) = (list[b], list[a]);

        /// <summary>
        /// 단추에 보일 글을 줄인다.
        /// s를 사용하며, 30자 이하로 줄인 글을 반환한다.
        /// </summary>
        private static string Short(string s) => s.Length > 30 ? s.Substring(0, 30) + "…" : s;
    }
}
