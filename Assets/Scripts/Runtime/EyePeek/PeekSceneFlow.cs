using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 게임 흐름이 없는 눈 들여다보기 씬의 시작과 끝 화면 전환을 맡는다.
    /// 앞 씬에서 어두운 화면으로 넘어왔으면 어둠에서 밝아지며 시작하고, Finish를 부르면 화면이 어두워지며 다음 씬을 불러온다.
    /// </summary>
    public class PeekSceneFlow : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("화면을 어둡게 하며 다음 씬을 불러오는 씬 전환. 다음 씬 이름도 여기서 정한다")]
        [SerializeField] private SceneTransition _transition;
        [Tooltip("어두운 정도를 칠할 공통 UI의 화면 전환 그림")]
        [SerializeField] private Image _fadeOverlay;

        // 씬을 시작할 때 남은 어둠 (0~1). 앞 씬에서 넘어왔으면 1에서 시작해 0으로 밝아진다.
        private float _arrivalFade;
        private bool _leaving;

        /// <summary>다음 씬으로 넘어가는 중인지</summary>
        public bool IsLeaving => _leaving;
        /// <summary>앞 씬에서 어두운 화면으로 넘어와 아직 밝아지는 중인지. 다 밝아지면 거짓이다.</summary>
        public bool IsArriving => _arrivalFade > 0f;

        void Awake()
        {
            // 다른 컴포넌트의 Start가 화면이 밝아지는 중인지 물을 수 있게 넘어온 방식을 Awake에서 읽는다.
            // 눈으로 파고들어 넘어왔는지는 이 씬에서 쓰지 않고, 어두운 화면으로 넘어왔는지만 쓴다.
            bool arrived = SceneTransition.ConsumeArrival(out bool _);
            _arrivalFade = arrived ? 1f : 0f;
        }

        void Start()
        {
            PaintFade();
        }

        void Update()
        {
            _arrivalFade = Mathf.MoveTowards(_arrivalFade, 0f, Time.deltaTime / _transition.FadeSeconds);
            PaintFade();
        }

        /// <summary>
        /// 다음 씬이 정해져 있으면 지금 어두운 정도에서 화면을 더 어둡게 하며 다음 씬을 불러오기 시작한다. 이미 넘어가는 중이거나 다음 씬이 없으면 아무것도 하지 않는다.
        /// _transition의 다음 씬과 _arrivalFade를 사용하며, _leaving과 씬 전환 상태를 바꾼다.
        /// </summary>
        public void Finish()
        {
            if (_leaving || !_transition.HasNextScene) return;
            _leaving = true;
            _transition.Begin(_arrivalFade, false);
            // 끝 씬으로 넘어가는 순간을 알려 연출 편집기에서 붙인 연출이 함께 나오게 한다.
            GameFx.NoteMoment(FxMoments.RING_SCENE_FINISH);
        }

        /// <summary>
        /// 화면 전환 그림을 지금 어두운 정도로 칠한다. 다음 씬으로 넘어가는 중이면 씬 전환의 어두운 정도를, 아니면 시작할 때 남은 어둠을 쓴다.
        /// _leaving, _transition의 Fade, _arrivalFade를 사용하며, _fadeOverlay의 색을 바꾼다.
        /// </summary>
        private void PaintFade()
        {
            // 씬을 부르는 프레임에는 불러오기가 이미 끝난 것으로 바뀌므로, 넘어가는 중인지로 골라야 마지막 프레임도 검게 남는다.
            float fade = _leaving ? _transition.Fade : _arrivalFade;
            Color color = new Color(0f, 0f, 0f, fade);
            if (_fadeOverlay.color != color) _fadeOverlay.color = color;
        }
    }
}
