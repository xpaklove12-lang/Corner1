using UnityEngine;
using UnityEngine.SceneManagement;

using UnityEditor;
using UnityEditor.SceneManagement;

namespace EyeMaze.EditorTools
{
    /// <summary>
    /// 에디트 모드에서도 필드 상태의 메인 카메라를 책상 화면 원근 카메라 설정으로 보여 Play와 같은 Game 뷰를 만든다.
    /// 씬 저장, Play 시작, 스크립트 다시 불러오기 직전에는 원래 설정으로 되돌려 미리보기 값이 씬에 저장되지 않게 한다.
    /// </summary>
    [InitializeOnLoad]
    public static class DeskViewPreview
    {
        private const string MENU = "EyeMaze/책상 화면 카메라 미리보기";
        private const string PREF_KEY = "EyeMaze.DeskViewPreview";

        private static FlowCamera s_flowCamera;
        private static Camera s_camera;
        // 미리보기 전 카메라 자리. Play에서는 게임 흐름이 자리를 정하므로 에디트 모드에서만 따로 되돌린다.
        private static Vector3 s_savedPosition;
        private static Quaternion s_savedRotation;

        static DeskViewPreview()
        {
            EditorApplication.update += Tick;
            EditorSceneManager.sceneSaving += OnSceneSaving;
            EditorSceneManager.sceneClosing += OnSceneClosing;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            AssemblyReloadEvents.beforeAssemblyReload += Restore;
            EditorApplication.quitting += Restore;
        }

        private static bool Enabled
        {
            get => EditorPrefs.GetBool(PREF_KEY, true);
            set => EditorPrefs.SetBool(PREF_KEY, value);
        }

        /// <summary>
        /// 미리보기를 켜거나 끈다.
        /// 입력값은 없으며, EditorPrefs의 미리보기 설정을 뒤집고 끄면 카메라를 되돌린다.
        /// </summary>
        [MenuItem(MENU)]
        private static void Toggle()
        {
            Enabled = !Enabled;
            if (!Enabled) Restore();
        }

        /// <summary>
        /// 메뉴에 미리보기가 켜져 있는지 체크 표시를 한다.
        /// 입력값은 없으며, 메뉴 체크 상태를 바꾸고 항상 true를 반환한다.
        /// </summary>
        [MenuItem(MENU, true)]
        private static bool ToggleValidate()
        {
            Menu.SetChecked(MENU, Enabled);
            return true;
        }

        /// <summary>
        /// 에디트 모드에서 필드 상태의 게임 흐름이 있으면 그 카메라에 책상 화면 카메라 설정을 입힌다.
        /// 열린 씬의 GameFlow와 DeskView를 사용하며, 조건이 맞지 않으면 카메라를 되돌린다.
        /// </summary>
        private static void Tick()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            GameFlow flow = Enabled ? Object.FindFirstObjectByType<GameFlow>() : null;
            DeskView desk = flow != null ? Object.FindFirstObjectByType<DeskView>() : null;
            Camera camera = flow != null ? flow.Cam : null;
            if (flow == null || desk == null || desk.ViewCamera == null || camera == null || flow.CurrentState != GameFlow.State.Field)
            {
                Restore();
                return;
            }
            if (s_camera != camera)
            {
                Restore();
                s_camera = camera;
                s_flowCamera = new FlowCamera(camera);
                s_savedPosition = camera.transform.position;
                s_savedRotation = camera.transform.rotation;
            }
            s_flowCamera.SetDeskView(desk.ViewCamera, desk.ViewRendererIndex, Vector3.zero);
        }

        /// <summary>
        /// 미리보기 중인 카메라를 원래 설정으로 되돌린다.
        /// s_flowCamera, s_savedPosition, s_savedRotation을 사용하며, 카메라 설정과 자리를 되돌리고 미리보기 상태를 지운다.
        /// </summary>
        private static void Restore()
        {
            if (s_flowCamera != null && s_camera != null)
            {
                s_flowCamera.SetDeskView(null, -1, Vector3.zero);
                s_camera.transform.SetPositionAndRotation(s_savedPosition, s_savedRotation);
            }
            s_flowCamera = null;
            s_camera = null;
        }

        /// <summary>
        /// 저장할 씬에 미리보기 카메라가 있으면 저장 전에 되돌린다. 저장 뒤 다음 Tick에서 다시 입힌다.
        /// scene을 사용하며, 카메라 설정을 되돌린다.
        /// </summary>
        private static void OnSceneSaving(Scene scene, string path)
        {
            if (s_camera != null && s_camera.gameObject.scene == scene) Restore();
        }

        /// <summary>
        /// 닫을 씬에 미리보기 카메라가 있으면 닫기 전에 되돌린다.
        /// scene을 사용하며, 카메라 설정을 되돌린다.
        /// </summary>
        private static void OnSceneClosing(Scene scene, bool removingScene)
        {
            if (s_camera != null && s_camera.gameObject.scene == scene) Restore();
        }

        /// <summary>
        /// Play를 시작하기 직전에 카메라를 되돌려 게임이 원래 카메라 설정으로 시작하게 한다.
        /// change를 사용하며, 에디트 모드를 떠날 때 카메라 설정을 되돌린다.
        /// </summary>
        private static void OnPlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode) Restore();
        }
    }
}
