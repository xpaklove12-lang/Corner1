using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace PulseMaze
{
    /// <summary>
    /// 박동 미로 시험용 개발자 키. R로 지금 씬을 처음부터 다시 열고, F8로 날아오는 벽을 끄고 켠다.
    /// 꺼져 있는 동안에는 화면 오른쪽 위의 글자를 보이고, 꺼 둔 상태는 씬을 다시 열어도 이어지며 Play를 새로 시작하면 켜진다.
    /// </summary>
    // 퍼즐 창이 같은 프레임에 닫혀도 R을 판 되돌리기로 읽도록 퍼즐보다 먼저 키를 읽는다.
    [DefaultExecutionOrder(-200)]
    public sealed class PulseDevKeys : MonoBehaviour
    {
        // 씬을 다시 열어도 꺼 둔 상태가 이어지도록 씬 밖에 둔다.
        private static bool _flightsOff;

        [Header("연결")]
        [SerializeField] private PulseMazeThreats _threats;
        [Tooltip("퍼즐 창이 열려 있으면 R은 판을 처음으로 되돌리는 키라 재시작하지 않는다")]
        [SerializeField] private PulseFloodPuzzle _puzzle;
        [Tooltip("날아오는 벽이 꺼져 있는 동안 보이는 글자")]
        [SerializeField] private Text _offLabel;

        void Start()
        {
            ApplyFlights();
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.f8Key.wasPressedThisFrame)
            {
                _flightsOff = !_flightsOff;
                ApplyFlights();
            }
            if (keyboard.rKey.wasPressedThisFrame && !_puzzle.IsOpen) Restart();
        }

        /// <summary>
        /// Play를 새로 시작할 때 꺼 둔 상태를 켜진 상태로 되돌린다. 도메인 다시 읽기를 끈 편집기에서도 이전 Play의 값이 남지 않게 한다.
        /// 입력값은 없으며, _flightsOff를 바꾼다.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            _flightsOff = false;
        }

        /// <summary>
        /// 꺼 둔 상태를 위협과 글자에 반영한다.
        /// _flightsOff를 사용하며, 날아오는 벽 막힘 상태와 글자 표시를 바꾼다.
        /// </summary>
        private void ApplyFlights()
        {
            _threats.SetFlightsBlocked(_flightsOff);
            _offLabel.enabled = _flightsOff;
        }

        /// <summary>
        /// 지금 씬을 처음부터 다시 연다. 편집기 Play에서는 빌드 설정에 없는 씬도 열 수 있게 경로로 연다.
        /// 지금 활성 씬을 사용하며, 씬을 다시 읽는다.
        /// </summary>
        private static void Restart()
        {
            Scene scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
            EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(scene.buildIndex);
#endif
        }
    }
}
