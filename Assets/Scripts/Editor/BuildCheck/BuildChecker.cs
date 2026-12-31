using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;

using UnityEngine;
using UnityEngine.Localization.Tables;
using UnityEngine.SceneManagement;

using UnityEditor;
using UnityEditor.Build.Player;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;

using FMODUnity;

using Object = UnityEngine.Object;

namespace EyeMaze.EditorTools
{
    /// <summary>
    /// 게임을 켜지 않고 빌드에 들어갈 씬, 연결, 소리, 번역, 눈 퍼즐을 검사해 문제 목록을 만든다. 씬과 에셋은 읽기만 하고 바꾸지 않는다.
    /// </summary>
    internal sealed class BuildChecker
    {
        private const string PRODUCT_NAME = "Inside_The_Eyes";
        private const string BASE_LANGUAGE = "ko";
        private const string BANK_FOLDER = "Desktop";
        private const string GUID_FILE = "GUIDs.txt";
        private const string COMPILE_FOLDER = "Temp/BuildCheckScripts";
        private const int SAMPLE_COUNT = 5;

        private static readonly string[] Languages = { "en", "ja" };

        private readonly List<BuildIssue> _issues = new List<BuildIssue>();
        private readonly HashSet<string> _buildScenes = new HashSet<string>();
        private readonly HashSet<string> _soundIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private DialogueTables _texts;

        private static string BankRoot => Settings.Instance.SourceBankPath;

        /// <summary>
        /// 빌드에 들어갈 것을 모두 검사한다.
        /// development(개발용 빌드인지)와 빌드 설정, 씬, 소리, 번역 표를 사용하며, 오류를 앞에 둔 문제 목록을 반환한다.
        /// </summary>
        internal static List<BuildIssue> Run(bool development)
        {
            var checker = new BuildChecker();
            checker.CheckProduct(development);
            checker.CheckTexts();
            checker.CheckBanks();
            checker.CheckScenes();
            return checker._issues.OrderBy(issue => issue.IsError ? 0 : 1).ToList();
        }

        /// <summary>
        /// 만들어진 게임의 소리 파일이 지금 프로젝트의 것과 같은지 견준다.
        /// playerPath(만들어진 실행 파일)를 사용하며, 빠졌거나 내용이 다른 소리 파일의 문제 목록을 반환한다.
        /// </summary>
        internal static List<BuildIssue> CompareBanks(string playerPath)
        {
            var issues = new List<BuildIssue>();
            string data = Path.Combine(Path.GetDirectoryName(playerPath), Path.GetFileNameWithoutExtension(playerPath) + "_Data");
            string[] built = Directory.Exists(data) ? Directory.GetFiles(data, "*.bank", SearchOption.AllDirectories) : new string[0];
            foreach (string source in Directory.GetFiles(Path.Combine(BankRoot, BANK_FOLDER), "*.bank"))
            {
                string name = Path.GetFileName(source);
                string copy = built.FirstOrDefault(path => Path.GetFileName(path) == name);
                if (copy == null) issues.Add(new BuildIssue(true, "만들어진 게임에 소리 파일 " + name + "이 없습니다.", ""));
                else if (HashOf(source) != HashOf(copy)) issues.Add(new BuildIssue(true, "만들어진 게임의 소리 파일 " + name + "이 지금 프로젝트의 것과 다릅니다. 소리 파일을 새로 고친 뒤 다시 빌드하세요.", ""));
            }
            return issues;
        }

        /// <summary>
        /// 스크립트를 빌드와 같은 조건으로 컴파일해 본다. 편집기에서만 되는 코드가 있으면 실패하고 까닭은 Console에 남는다.
        /// 입력값은 없으며, 컴파일이 되면 true를 반환하고 임시 폴더에 결과를 쓴다.
        /// </summary>
        internal static bool CompileForPlayer()
        {
            var settings = new ScriptCompilationSettings { target = BuildTarget.StandaloneWindows64, group = BuildTargetGroup.Standalone };
            ScriptCompilationResult result = PlayerBuildInterface.CompilePlayerScripts(settings, COMPILE_FOLDER);
            return result.assemblies != null && result.assemblies.Count > 0;
        }

        /// <summary>파일 path의 내용을 짧은 글로 요약해 반환한다. 내용이 같으면 같은 글이 나온다.</summary>
        private static string HashOf(string path)
        {
            using (MD5 md5 = MD5.Create())
            using (FileStream stream = File.OpenRead(path))
                return BitConverter.ToString(md5.ComputeHash(stream));
        }

        /// <summary>오류 하나를 목록에 더한다. message와 path(문제가 있는 파일)를 사용하며, _issues를 바꾼다.</summary>
        private void Error(string message, string path = "") => _issues.Add(new BuildIssue(true, message, path));

        /// <summary>경고 하나를 목록에 더한다. message와 path(문제가 있는 파일)를 사용하며, _issues를 바꾼다.</summary>
        private void Warn(string message, string path = "") => _issues.Add(new BuildIssue(false, message, path));

        /// <summary>
        /// 제품 이름과 빌드 종류를 본다. 이름이 달라지면 저장 폴더가 바뀌어 앞의 저장을 찾지 못한다.
        /// development를 사용하며, _issues를 바꾼다.
        /// </summary>
        private void CheckProduct(bool development)
        {
            // Windows의 폴더 이름은 대소문자를 가리지 않으므로 대소문자만 다른 것은 세지 않는다.
            if (!string.Equals(PlayerSettings.productName, PRODUCT_NAME, StringComparison.OrdinalIgnoreCase))
                Warn("제품 이름이 " + PRODUCT_NAME + "가 아니라 " + PlayerSettings.productName + "입니다. 저장 폴더가 달라집니다.");
            if (development) Warn("개발용 빌드입니다. 출시용이면 Build Settings에서 Development Build를 끄세요.");
        }

        /// <summary>
        /// 한국어 글이 있는데 번역이 없는 줄을 언어마다 센다.
        /// 번역 표를 사용하며, _texts와 _issues를 바꾼다.
        /// </summary>
        private void CheckTexts()
        {
            _texts = new DialogueTables();
            foreach (var collection in LocalizationEditorSettings.GetStringTableCollections())
            {
                var source = (StringTable)collection.GetTable(BASE_LANGUAGE);
                foreach (string language in Languages)
                {
                    var table = (StringTable)collection.GetTable(language);
                    List<string> missing = collection.SharedData.Entries.Where(entry => HasText(source, entry.Id) && !HasText(table, entry.Id)).Select(entry => entry.Key).ToList();
                    if (missing.Count > 0)
                        Warn(language + " 번역이 없는 글이 " + missing.Count + "개입니다. " + string.Join(", ", missing.Take(SAMPLE_COUNT)) + (missing.Count > SAMPLE_COUNT ? " 등" : ""), AssetDatabase.GetAssetPath(table));
                }
            }
        }

        /// <summary>표 table의 id번 줄에 글이 들어 있는지 반환한다.</summary>
        private static bool HasText(StringTable table, long id) => !string.IsNullOrEmpty(table.GetEntry(id)?.LocalizedValue);

        /// <summary>
        /// 소리 파일이 있는지 보고, 파일에 든 소리의 번호를 모은다.
        /// 소리 파일 폴더와 번호 목록을 사용하며, _soundIds와 _issues를 바꾼다.
        /// </summary>
        private void CheckBanks()
        {
            string folder = Path.Combine(BankRoot, BANK_FOLDER);
            foreach (string name in new[] { "Master.bank", "Master.strings.bank", "Music.bank", "SFX.bank", "Door.bank" })
                if (!File.Exists(Path.Combine(folder, name))) Error("소리 파일 " + name + "이 없습니다. FMOD에서 빌드해야 합니다.");
            string list = Path.Combine(BankRoot, GUID_FILE);
            if (!File.Exists(list))
            {
                Error("소리 번호 목록 " + GUID_FILE + "가 없어 소리 연결을 확인할 수 없습니다.");
                return;
            }
            foreach (string line in File.ReadLines(list))
                if (line.Contains(" event:/")) _soundIds.Add(line.Substring(0, line.IndexOf(' ')));
        }

        /// <summary>
        /// 빌드에 넣은 씬을 하나씩 열어 보고, 씬이 쓰는 프리팹과 데이터, 실행 중에 불러오는 데이터까지 검사한다.
        /// 빌드 설정의 씬 목록을 사용하며, _buildScenes와 _issues를 바꾼다.
        /// </summary>
        private void CheckScenes()
        {
            List<string> paths = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToList();
            if (paths.Count == 0) Error("빌드에 넣은 씬이 없습니다.");
            foreach (string path in paths.Where(path => !File.Exists(path)).ToList())
            {
                Error("빌드에 넣은 씬 " + path + "이 없습니다.");
                paths.Remove(path);
            }
            foreach (string path in paths) _buildScenes.Add(Path.GetFileNameWithoutExtension(path));
            foreach (string path in paths) CheckScene(path);

            IEnumerable<string> loaded = AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/Resources" }).Select(AssetDatabase.GUIDToAssetPath);
            foreach (string path in AssetDatabase.GetDependencies(paths.Concat(loaded).ToArray(), true))
            {
                if (!path.StartsWith("Assets/", StringComparison.Ordinal)) continue;
                if (path.EndsWith(".prefab", StringComparison.Ordinal)) CheckObject(AssetDatabase.LoadAssetAtPath<GameObject>(path), path);
                else if (path.EndsWith(".asset", StringComparison.Ordinal) && AssetDatabase.LoadMainAssetAtPath(path) is ScriptableObject data)
                {
                    CheckLinks(data, data.name, path);
                    if (data is CaseDay day) CheckPuzzles(day, path);
                }
            }
        }

        /// <summary>
        /// 사건의 눈 퍼즐 가운데 게임에서 푸는 판을 모두 돌려 보고 풀 수 없는 판과 시작부터 풀린 판을 찾는다.
        /// day와 path(들어 있는 파일)를 사용하며, _issues를 바꾼다.
        /// </summary>
        private void CheckPuzzles(CaseDay day, string path)
        {
            foreach (IrisPuzzleResult result in IrisPuzzleResult.Check(day, true))
            {
                if (result.Problem == null) continue;
                string message = day.name + "의 눈 퍼즐 " + (result.Plate + 1) + "번 판: " + result.Problem + " EyeMaze/눈 퍼즐 편집기에서 고쳐 주세요.";
                if (result.Blocked) Error(message, path);
                else Warn(message, path);
            }
        }

        /// <summary>
        /// 씬 하나를 미리보기로 열어 안의 오브젝트를 모두 검사하고 닫는다. 지금 열어 둔 씬은 건드리지 않는다.
        /// path를 사용하며, _issues를 바꾼다.
        /// </summary>
        private void CheckScene(string path)
        {
            Scene scene = EditorSceneManager.OpenPreviewScene(path);
            try
            {
                foreach (GameObject root in scene.GetRootGameObjects()) CheckObject(root, path);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        /// <summary>
        /// root와 그 아래 오브젝트에서 사라진 스크립트를 찾고 스크립트마다 연결을 검사한다.
        /// root와 path(들어 있는 파일)를 사용하며, _issues를 바꾼다.
        /// </summary>
        private void CheckObject(GameObject root, string path)
        {
            foreach (Transform part in root.GetComponentsInChildren<Transform>(true))
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(part.gameObject) > 0)
                    Error(Path.GetFileNameWithoutExtension(path) + "의 " + NameOf(part) + "에 사라진 스크립트가 있습니다.", path);
                foreach (MonoBehaviour script in part.GetComponents<MonoBehaviour>())
                    if (script != null) CheckLinks(script, NameOf(part) + " (" + script.GetType().Name + ")", path);
            }
        }

        /// <summary>오브젝트 part의 이름 앞에 부모 이름을 붙여 반환한다.</summary>
        private static string NameOf(Transform part) => part.parent == null ? part.name : part.parent.name + "/" + part.name;

        /// <summary>
        /// target에 저장된 값을 훑어 지워진 대상, 없는 소리, 없는 글, 빌드에 없는 씬 이름을 찾는다.
        /// target, name(알림에 쓸 이름), path(들어 있는 파일)를 사용하며, _issues를 바꾼다.
        /// </summary>
        private void CheckLinks(Object target, string name, string path)
        {
            string place = Path.GetFileNameWithoutExtension(path) + "의 " + name + ", 칸 ";
            SerializedProperty value = new SerializedObject(target).GetIterator();
            bool enter = true;
            while (value.Next(enter))
            {
                enter = value.propertyType == SerializedPropertyType.Generic;
                if (value.propertyType == SerializedPropertyType.ObjectReference)
                {
                    if (value.objectReferenceValue == null && value.objectReferenceInstanceIDValue != 0) Warn(place + value.propertyPath + "가 지워진 대상을 가리킵니다.", path);
                }
                else if (value.propertyType == SerializedPropertyType.String)
                {
                    // 씬 이름을 적는 칸은 이름이 Scene으로 끝난다. 빈칸은 쓰지 않는 칸이다.
                    if (target is MonoBehaviour && value.name.EndsWith("Scene", StringComparison.Ordinal) && value.stringValue.Length > 0 && !_buildScenes.Contains(value.stringValue))
                        Error(place + value.propertyPath + "에 적힌 씬 " + value.stringValue + "이 빌드에 없습니다.", path);
                }
                else if (value.isArray)
                {
                    // 배열은 원소의 종류 이름을 그대로 내므로 아래에서 원소로 잘못 읽지 않게 먼저 거른다.
                }
                else if (value.type == "EventReference")
                {
                    enter = false;
                    string id = SoundIdOf(value);
                    if (id != null && _soundIds.Count > 0 && !_soundIds.Contains(id))
                        Error(place + value.propertyPath + "의 소리 " + value.FindPropertyRelative("Path").stringValue + "가 소리 파일에 없습니다.", path);
                }
                else if (value.type == "LocalizedString")
                {
                    enter = false;
                    long key = value.FindPropertyRelative("m_TableEntryReference.m_KeyId").longValue;
                    string tableName = value.FindPropertyRelative("m_TableReference.m_TableCollectionName").stringValue;
                    string textKey = value.FindPropertyRelative("m_TableEntryReference.m_Key").stringValue;
                    if (_texts != null && (key != 0 || !string.IsNullOrEmpty(textKey))
                        && !_texts.Matches(tableName, key == 0 ? _texts.GetId(textKey) : key))
                        Error(place + value.propertyPath + "의 글이 번역 표에 없습니다.", path);
                }
            }
        }

        /// <summary>소리 칸 value에 적힌 소리의 번호를 중괄호로 감싼 글로 반환한다. 비워 둔 칸이면 null을 반환한다.</summary>
        private static string SoundIdOf(SerializedProperty value)
        {
            var id = new FMOD.GUID
            {
                Data1 = value.FindPropertyRelative("Guid.Data1").intValue,
                Data2 = value.FindPropertyRelative("Guid.Data2").intValue,
                Data3 = value.FindPropertyRelative("Guid.Data3").intValue,
                Data4 = value.FindPropertyRelative("Guid.Data4").intValue,
            };
            return id.IsNull ? null : ((Guid)id).ToString("B");
        }
    }
}
