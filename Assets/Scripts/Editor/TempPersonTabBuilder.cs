using System.IO;

using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze.EditorTools
{
    [InitializeOnLoad]
    public static class TempPersonTabBuilder
    {
        private const string PREFAB = "Assets/Prefabs/ConsultMonitor.prefab";
        private const string MARKER = "Temp/build_person_tab";
        private const string DONE = "Temp/person_tab_done.txt";

        static TempPersonTabBuilder()
        {
            if (!File.Exists(MARKER)) return;
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(MARKER) || EditorApplication.isPlayingOrWillChangePlaymode) return;
                File.Delete(MARKER);
                try { File.WriteAllText(DONE, Build()); }
                catch (System.Exception e) { File.WriteAllText(DONE, "fail " + e); }
            };
        }

        private static string Build()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PREFAB);
            try
            {
                MonitorUI monitor = root.GetComponentInChildren<MonitorUI>(true);
                var so = new SerializedObject(monitor);
                SerializedProperty tabs = so.FindProperty("_tabs");
                if (tabs.arraySize != 3) return "skip: tabs " + tabs.arraySize;
                var source = (RectTransform)tabs.GetArrayElementAtIndex(2).FindPropertyRelative("_root").objectReferenceValue;
                GameObject copy = Object.Instantiate(source.gameObject, source.parent, false);
                copy.name = "사람 칸 4";
                copy.transform.SetSiblingIndex(source.GetSiblingIndex() + 1);
                var rt = (RectTransform)copy.transform;
                rt.anchoredPosition = new Vector2(1098f, -16f);

                tabs.arraySize = 4;
                SerializedProperty e = tabs.GetArrayElementAtIndex(3);
                e.FindPropertyRelative("_root").objectReferenceValue = rt;
                e.FindPropertyRelative("_face").objectReferenceValue = copy.transform.Find("얼굴").GetComponent<Image>();
                e.FindPropertyRelative("_label").objectReferenceValue = copy.transform.Find("이름").GetComponent<Text>();
                e.FindPropertyRelative("_underline").objectReferenceValue = copy.transform.Find("밑줄").GetComponent<Image>();
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PREFAB);
                return "ok";
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
