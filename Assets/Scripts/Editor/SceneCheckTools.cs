using System.Collections.Generic;
using System.IO;
using System.Text;

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EyeMaze.EditorTools
{
    /// <summary>
    /// 씬과 프리팹 정리 전후에 쓰는 검사 메뉴.
    /// 빌드 설정에 든 씬의 깨진 참조를 찾고, 열린 씬의 프리팹 인스턴스가 덮어쓴 값을 목록으로 적는다.
    /// </summary>
    public static class SceneCheckTools
    {
        private const string REPORT_FOLDER = "Temp/SceneCheck";

        /// <summary>
        /// 빌드 설정에 든 씬을 차례로 열어 컴포넌트 참조를 Temp/SceneCheck/refs-씬이름.txt에 적고, 깨진 참조와 빠진 스크립트 수를 콘솔에 알린다.
        /// 정리 전후에 이 파일을 비교하면 끊긴 연결을 찾을 수 있다. 저장하지 않은 씬이 있으면 아무것도 하지 않는다.
        /// </summary>
        [MenuItem("EyeMaze/검사/씬 참조 검사")]
        public static void CheckReferences()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                if (!SceneManager.GetSceneAt(i).isDirty) continue;
                Debug.LogError("[씬 참조 검사] 저장하지 않은 씬이 있어 멈춘다. 저장한 뒤 다시 실행한다.");
                return;
            }
            Directory.CreateDirectory(REPORT_FOLDER);
            SceneSetup[] setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (EditorBuildSettingsScene entry in EditorBuildSettings.scenes)
                {
                    if (!entry.enabled || !File.Exists(entry.path)) continue;
                    Scene scene = EditorSceneManager.OpenScene(entry.path, OpenSceneMode.Single);
                    var lines = new List<string>();
                    foreach (GameObject root in scene.GetRootGameObjects())
                        foreach (Component c in root.GetComponentsInChildren<Component>(true))
                            Collect(c, lines);
                    lines.Sort(System.StringComparer.Ordinal);
                    File.WriteAllLines($"{REPORT_FOLDER}/refs-{scene.name}.txt", lines, new UTF8Encoding(false));
                    int broken = lines.FindAll(l => l.EndsWith("= MISSING") || l == "MISSING-SCRIPT").Count;
                    if (broken > 0) Debug.LogError($"[씬 참조 검사] {entry.path}: 깨진 참조 {broken}개. {REPORT_FOLDER}/refs-{scene.name}.txt에서 MISSING을 찾는다.");
                    else Debug.Log($"[씬 참조 검사] {entry.path}: 깨진 참조 없음");
                }
            }
            finally
            {
                if (setup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }

        /// <summary>
        /// 열린 씬의 프리팹 인스턴스마다 프리팹 값에서 덮어쓴 항목과 덧붙이거나 뺀 오브젝트, 컴포넌트를 Temp/SceneCheck/overrides-씬이름.txt에 적는다.
        /// 위치, 회전, 크기 값은 빼고 적는다. 공통 프리팹을 씬에서 몰래 바꾼 곳을 찾을 때 쓴다.
        /// </summary>
        [MenuItem("EyeMaze/검사/프리팹 덮어쓰기 목록")]
        public static void ListOverrides()
        {
            Directory.CreateDirectory(REPORT_FOLDER);
            Scene scene = SceneManager.GetActiveScene();
            var lines = new List<string>();
            foreach (GameObject root in scene.GetRootGameObjects())
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    GameObject go = t.gameObject;
                    if (!PrefabUtility.IsOutermostPrefabInstanceRoot(go)) continue;
                    string prefab = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(go)));
                    foreach (PropertyModification m in PrefabUtility.GetPropertyModifications(go))
                    {
                        if (m.propertyPath.StartsWith("m_Local") || m.propertyPath == "m_RootOrder") continue;
                        string value = m.objectReference != null ? m.objectReference.name : m.value;
                        lines.Add($"{prefab} :: {Describe(m.target)} {m.propertyPath} = {value}");
                    }
                    foreach (AddedGameObject a in PrefabUtility.GetAddedGameObjects(go)) lines.Add($"{prefab} :: 덧붙인 오브젝트 {PathOf(a.instanceGameObject.transform)}");
                    foreach (AddedComponent a in PrefabUtility.GetAddedComponents(go)) lines.Add($"{prefab} :: 덧붙인 컴포넌트 {Describe(a.instanceComponent)}");
                    foreach (RemovedComponent r in PrefabUtility.GetRemovedComponents(go)) lines.Add($"{prefab} :: 뺀 컴포넌트 {r.assetComponent.GetType().Name}");
                    foreach (RemovedGameObject r in PrefabUtility.GetRemovedGameObjects(go)) lines.Add($"{prefab} :: 뺀 오브젝트 {r.assetGameObject.name}");
                }
            lines.Sort(System.StringComparer.Ordinal);
            string file = $"{REPORT_FOLDER}/overrides-{scene.name}.txt";
            File.WriteAllLines(file, lines, new UTF8Encoding(false));
            Debug.Log($"[프리팹 덮어쓰기] {scene.name}: {lines.Count}줄을 {file}에 적었다.");
        }

        /// <summary>
        /// 컴포넌트 하나의 참조 필드를 돌며 대상, 빈 값(null), 깨진 참조(MISSING)를 lines에 넣는다. 스크립트가 빠진 컴포넌트도 적는다.
        /// c와 lines를 사용하며, lines를 바꾼다.
        /// </summary>
        private static void Collect(Component c, List<string> lines)
        {
            if (c == null)
            {
                lines.Add("MISSING-SCRIPT");
                return;
            }
            string owner = Describe(c);
            SerializedProperty p = new SerializedObject(c).GetIterator();
            while (p.Next(true))
            {
                if (p.propertyType != SerializedPropertyType.ObjectReference) continue;
                if (p.name == "m_Script" || p.propertyPath.StartsWith("m_")) continue;
                if (p.objectReferenceValue != null) lines.Add($"{owner} {p.propertyPath} = {DescribeTarget(p.objectReferenceValue)}");
                else lines.Add($"{owner} {p.propertyPath} = {(p.objectReferenceInstanceIDValue != 0 ? "MISSING" : "null")}");
            }
        }

        /// <summary>
        /// 참조 대상을 비교하기 쉬운 글로 바꾼다. 씬 안의 컴포넌트와 오브젝트는 경로로, 에셋은 에셋 경로로 적는다.
        /// o를 사용하며, 설명 글을 반환한다.
        /// </summary>
        private static string DescribeTarget(Object o)
        {
            if (o is Component || (o is GameObject g && g.scene.IsValid())) return Describe(o);
            string asset = AssetDatabase.GetAssetPath(o);
            return string.IsNullOrEmpty(asset) ? $"{o.name} [{o.GetType().Name}]" : $"{asset} [{o.GetType().Name}]";
        }

        /// <summary>
        /// 컴포넌트나 오브젝트를 "경로 [형식]" 글로 바꾼다. o를 사용하며, 설명 글을 반환한다.
        /// </summary>
        private static string Describe(Object o)
        {
            if (o is Component c) return $"{PathOf(c.transform)} [{c.GetType().Name}]";
            if (o is GameObject g) return $"{PathOf(g.transform)} [GameObject]";
            return o != null ? $"{o.name} [{o.GetType().Name}]" : "null";
        }

        /// <summary>
        /// Transform의 경로를 만든다. t를 사용하며, 루트부터 이은 이름을 반환한다.
        /// </summary>
        private static string PathOf(Transform t)
        {
            var sb = new StringBuilder(t.name);
            for (Transform p = t.parent; p != null; p = p.parent) sb.Insert(0, p.name + "/");
            return sb.ToString();
        }
    }
}
