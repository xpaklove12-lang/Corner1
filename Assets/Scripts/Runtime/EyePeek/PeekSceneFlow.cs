using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 게임 흐름이 없는 눈 들여다보기 씬의 시작과 끝 화면 전환을 맡는다.
    /// 앞 씬에서 어두운 화면으로 넘어왔으면 어둠에서 밝아지며 시작하고, Finish를 부르면 화면이 어두워지며 다음 씬을 불러온다.
    /// 렌즈 초점이 있는 씬에서는 밝아지며 초점을 맞추고, 떠날 때 렌즈 안이 다 흐려진 뒤 어두워진다. 다음 씬이 같은 모습에서 시작하면 어두워지지 않고 바로 잇는다.
    /// </summary>
    public class PeekSceneFlow : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("화면을 어둡게 하며 다음 씬을 불러오는 씬 전환. 다음 씬 이름도 여기서 정한다")]
        [SerializeField] private SceneTransition _transition;
        [Tooltip("어두운 정도를 칠할 공통 UI의 화면 전환 그림")]
        [SerializeField] private Image _fadeOverlay;
        [Tooltip("시작할 때 맞추고 떠날 때 흐리는 렌즈 초점. 없는 씬은 비워 둔다")]
        [SerializeField] private LensFocus _focus;

        [Header("렌즈 초점")]
        [Tooltip("화면에 남은 어둠이 이만큼 줄면 초점을 맞추기 시작한다")]
        [SerializeField, Range(0f, 1f)] private float _focusAtFade = 0.3f;
        [Tooltip("켜면 떠날 때 렌즈 안이 다 흐려진 뒤 화면을 어둡게 하지 않고 다음 씬으로 바로 바꾼다. 다음 씬이 같은 모습에서 시작할 때 쓴다. 판독기를 거치지 않고 이 씬을 바로 시작했으면 켜도 어두워지며 넘어간다")]
        [SerializeField] private bool _cutWhenBlurred;

        // 씬을 시작할 때 남은 어둠 (0~1). 앞 씬에서 넘어왔으면 1에서 시작해 0으로 밝아진다.
        private float _arrivalFade;
        private bool _leaving;
        // 떠나려고 렌즈 안이 다 흐려지기를 기다리는 중인지
        private bool _blurring;

        /// <summary>떠날 때 어두워지지 않고 바로 이을지. 판독기를 거치지 않았으면 돌아갈 화면이 눈의 창이 아니므로 잇지 않는다</summary>
        private bool CutsToNext => _cutWhenBlurred && EyeReaderProgress.CameFromReader;

        /// <summary>다음 씬으로 넘어가는 중인지</summary>
        public bool IsLeaving => _leaving;
        /// <summary>앞 씬에서 넘어와 아직 밝아지는 중이거나 렌즈 초점이 맞는 중인지. 다 밝아지고 초점까지 맞으면 거짓이다.</summary>
        public bool IsArriving => !_leaving && (_arrivalFade > 0f || (_focus != null && !_focus.IsFocused));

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
            if (_focus != null && !_leaving && _arrivalFade <= _focusAtFade) _focus.SetFocused(true);
            if (_blurring && _focus.IsBlurred && (!CutsToNext || _transition.PreloadReady))
            {
                _blurring = false;
                if (CutsToNext) _transition.CutToPreload();
                else _transition.Begin(_arrivalFade, false);
            }
            PaintFade();
        }

        /// <summary>
        /// 다음 씬이 정해져 있으면 지금 어두운 정도에서 화면을 더 어둡게 하며 다음 씬을 불러오기 시작한다. 렌즈 초점이 있으면 먼저 흐리고, 다 흐려진 뒤 어두워지거나 바로 바꾼다. 이미 넘어가는 중이거나 다음 씬이 없으면 아무것도 하지 않는다.
        /// _transition의 다음 씬과 _arrivalFade, _focus를 사용하며, _leaving과 _blurring, 씬 전환 상태를 바꾼다.
        /// </summary>
        public void Finish()
        {
            if (_leaving || !_transition.HasNextScene) return;
            _leaving = true;
            if (_focus != null)
            {
                _blurring = true;
                _focus.SetFocused(false);
                if (CutsToNext) _transition.PreloadNext();
                return;
            }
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
