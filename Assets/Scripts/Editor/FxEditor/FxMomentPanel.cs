using System.Collections.Generic;
using System.IO;

using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 연출 편집기에서 게임 순간과 대화창 밖 글을 다루는 칸. 장면 가기 대신 그 순간에서 게임 시간을 멈추는 줄과,
    /// 그 순간에 코드가 그리는 게임 장면의 값 칸을 그린다. 게임 장면 값은 열린 씬의 컴포넌트에 바로 저장된다.
    /// </summary>
    public static class FxMomentPanel
    {
        private const string PAUSE_AT = "EyeMaze.Fx.PauseAt";

        // 컴포넌트마다 값 칸을 그리는 SerializedObject. 그릴 때마다 새로 만들지 않도록 기억한다.
        private static readonly Dictionary<int, SerializedObject> OBJECTS = new Dictionary<int, SerializedObject>();

        /// <summary>게임에 나오면 시간을 멈출 줄이나 순간 열쇠. Play를 새로 켜도 남도록 SessionState에 둔다</summary>
        public static string PauseAt
        {
            get => SessionState.GetString(PAUSE_AT, "");
            set => SessionState.SetString(PAUSE_AT, value ?? "");
        }

        /// <summary>
        /// 게임 순간이나 대화창 밖 글이 일어나는 씬 이름을 구한다. 순간은 순간 목록의 씬을, 글은 그 글이 뜨는 순간의 씬을 쓴다.
        /// line(순간 열쇠나 글)과 groupId(줄 목록 묶음 이름)를 사용하며, 씬 이름을 반환한다. 모르면 빈 글이다.
        /// </summary>
        public static string SceneOf(string line, string groupId)
        {
            FxMoments.Moment moment = FxMoments.IsMomentKey(line) ? FxMoments.Find(line) : null;
            if (moment != null) return moment.Scene;
            string group = groupId ?? "";
            string id = group.StartsWith(FxLineSource.TEXT_MONOLOGUE) ? FxMoments.CALL_MONOLOGUE_START
                : group.StartsWith(FxLineSource.TEXT_FRAGMENT) ? FxMoments.RING_FRAGMENT_GET
                : group.StartsWith(FxLineSource.TEXT_QUESTION) || group.StartsWith(FxLineSource.TEXT_CONCLUSION) ? FxMoments.RING_FUSION_START : "";
            FxMoments.Moment owner = FxMoments.Find(id);
            return owner != null ? owner.Scene : "";
        }

        /// <summary>
        /// 장면 가기 줄 대신 쓰는 줄을 그린다. 이 순간에서 멈추기, 씬을 열고 Play 켜기, 멈춤과 계속 버튼과 그 순간이 일어나는 씬을 보인다.
        /// line(고른 순간 열쇠나 글)과 sceneName을 사용하며, 누른 버튼에 따라 멈출 열쇠, 열린 씬, Play 상태, 게임 시간을 바꾼다.
        /// </summary>
        public static void DrawGoRow(string line, string sceneName)
        {
            string scenePath = ScenePath(sceneName);
            EditorGUILayout.BeginHorizontal();
            bool armed = PauseAt == line;
            bool nowArmed = GUILayout.Toggle(armed, new GUIContent("이 순간에서 멈추기", "켜 두면 Play 중에 이 순간이나 글이 게임에 나올 때 게임 시간을 멈춘다. 한 번 멈추면 꺼진다"), "Button", GUILayout.Width(120f));
            if (nowArmed != armed) PauseAt = nowArmed ? line : "";
            using (new EditorGUI.DisabledScope(Application.isPlaying || scenePath.Length == 0))
            {
                if (GUILayout.Button(new GUIContent("Play 켜기", sceneName + " 씬을 열고 Play를 켠다. 이 순간에서 멈추기도 함께 켠다"), GUILayout.Width(80f)))
                {
                    PauseAt = line;
                    StartPlay(scenePath);
                    GUIUtility.ExitGUI();
                }
            }
            using (new EditorGUI.DisabledScope(!Application.isPlaying))
            {
                if (GUILayout.Button(FxSceneJump.Paused ? "계속" : "멈춤", GUILayout.Width(60f)))
                {
                    if (FxSceneJump.Paused) FxSceneJump.Resume();
                    else FxSceneJump.Pause();
                }
            }
            EditorGUILayout.EndHorizontal();
            string where = sceneName.Length > 0 ? sceneName + " 씬에서 일어난다. " : "";
            EditorGUILayout.LabelField(where + "이 순간까지는 직접 플레이해서 간다.", EditorStyles.wordWrappedMiniLabel);
        }

        /// <summary>
        /// 게임에 줄이나 순간이 나왔음을 받아, 멈추기로 정한 것이면 게임 시간을 멈추고 멈추기를 끈다.
        /// key(나온 줄 글이나 순간 열쇠)와 PauseAt을 사용하며, 멈췄으면 true를 반환한다.
        /// </summary>
        public static bool NotifyShown(string key)
        {
            if (!Application.isPlaying || string.IsNullOrEmpty(key) || PauseAt != key) return false;
            PauseAt = "";
            FxSceneJump.Pause();
            return true;
        }

        /// <summary>
        /// 고른 순간에 코드가 그리는 게임 장면들을 그린다. 지울 수도 옮길 수도 없고, 값 칸만 고칠 수 있다.
        /// line(순간 열쇠)과 순간 목록, 열린 씬을 사용하며, 고친 값을 그 컴포넌트에 저장한다.
        /// </summary>
        public static void DrawParts(string line)
        {
            FxMoments.Moment moment = FxMoments.IsMomentKey(line) ? FxMoments.Find(line) : null;
            if (moment == null || moment.Parts.Count == 0) return;
            EditorGUILayout.LabelField(new GUIContent("게임 장면", "이 순간에 게임 코드가 그리는 연출. 지우거나 옮길 수 없고 값만 고친다. 값은 씬의 컴포넌트에 저장된다"), EditorStyles.boldLabel);
            if (Application.isPlaying) EditorGUILayout.HelpBox("Play 중에 바꾼 게임 장면 값은 Play를 끄면 되돌아간다. 마음에 드는 값은 Play를 끈 뒤 다시 넣는다.", MessageType.Info);
            foreach (FxMoments.Part part in moment.Parts) DrawPart(moment, part);
            EditorGUILayout.Space(6f);
        }

        /// <summary>
        /// 게임 장면 하나를 상자로 그린다. 열린 씬에서 그 컴포넌트를 찾고, 없으면 그 장면이 있는 씬 이름을 보인다.
        /// moment와 part를 사용하며, 찾은 컴포넌트마다 값 칸을 그린다.
        /// </summary>
        private static void DrawPart(FxMoments.Moment moment, FxMoments.Part part)
        {
            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField(part.Name, EditorStyles.boldLabel);
            Object[] found = Object.FindObjectsByType(part.Component, FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);
            if (found.Length == 0) EditorGUILayout.LabelField("이 씬에 없음. " + moment.Scene + " 씬을 열면 고칠 수 있다.", EditorStyles.wordWrappedMiniLabel);
            foreach (Object target in found) DrawFields((Component)target, part);
            EditorGUILayout.EndVertical();
        }

        /// <summary>
        /// 컴포넌트 하나의 정한 값 칸을 그리고 고친 값을 저장한다. 고르기 버튼은 그 오브젝트를 Hierarchy에서 보인다.
        /// component와 part의 필드 이름과 보일 이름을 사용하며, 고친 값을 컴포넌트에 넣고 되돌리기 기록을 남긴다.
        /// </summary>
        private static void DrawFields(Component component, FxMoments.Part part)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(component.gameObject.name + " (" + part.Component.Name + ")", EditorStyles.miniLabel);
            if (GUILayout.Button("선택", GUILayout.Width(50f)))
            {
                Selection.activeObject = component;
                EditorGUIUtility.PingObject(component);
            }
            EditorGUILayout.EndHorizontal();
            SerializedObject serialized = ObjectOf(component);
            serialized.Update();
            for (int i = 0; i < part.Fields.Length; i++)
            {
                SerializedProperty property = serialized.FindProperty(part.Fields[i]);
                if (property == null)
                {
                    EditorGUILayout.LabelField(part.Labels[i] + ": 값 칸을 찾지 못했다", EditorStyles.miniLabel);
                    continue;
                }
                EditorGUILayout.PropertyField(property, new GUIContent(part.Labels[i], property.tooltip), true);
            }
            serialized.ApplyModifiedProperties();
            // 프리팹 인스턴스는 고친 값이 그 씬의 덮어쓰기로 남으므로, 여러 씬이 같이 쓰는 값이면 프리팹에 올리라고 알린다.
            if (PrefabUtility.IsPartOfPrefabInstance(component)) EditorGUILayout.LabelField("프리팹 인스턴스라 이 씬의 덮어쓰기로 저장된다. 여러 씬이 같이 쓰면 Inspector의 Overrides에서 바꾼 항목만 프리팹에 Apply한다.", EditorStyles.wordWrappedMiniLabel);
        }

        /// <summary>
        /// 컴포넌트의 SerializedObject를 찾고, 없거나 대상이 사라졌으면 새로 만든다.
        /// component를 사용하며, 값 칸을 그릴 SerializedObject를 반환한다.
        /// </summary>
        private static SerializedObject ObjectOf(Component component)
        {
            int id = component.GetInstanceID();
            if (OBJECTS.TryGetValue(id, out SerializedObject serialized) && serialized.targetObject != null) return serialized;
            serialized = new SerializedObject(component);
            OBJECTS[id] = serialized;
            return serialized;
        }

        /// <summary>
        /// 씬 이름으로 빌드에 켜진 씬 경로를 찾는다.
        /// sceneName과 빌드 설정을 사용하며, 씬 경로를 반환한다. 없으면 빈 글이다.
        /// </summary>
        private static string ScenePath(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName)) return "";
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                if (scene.enabled && Path.GetFileNameWithoutExtension(scene.path) == sceneName) return scene.path;
            }
            return "";
        }

        /// <summary>
        /// 씬을 열고 Play를 켠다. 다른 씬을 열어야 하고 열린 씬에 저장하지 않은 변경이 있을 때만 저장을 묻는다.
        /// scenePath를 사용하며, 열린 씬과 Play 상태를 바꾼다. 저장을 취소하면 아무것도 하지 않는다.
        /// </summary>
        private static void StartPlay(string scenePath)
        {
            bool otherScene = EditorSceneManager.GetActiveScene().path != scenePath;
            if (otherScene && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (otherScene) EditorSceneManager.OpenScene(scenePath);
            EditorApplication.EnterPlaymode();
        }
    }
}
