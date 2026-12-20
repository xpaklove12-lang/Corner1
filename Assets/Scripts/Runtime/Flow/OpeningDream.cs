using UnityEngine;
using UnityEngine.UI;

using TMPro;

using Answer = EyeMaze.DreamAnswers.Answer;

namespace EyeMaze
{
    /// <summary>첫 독백에 앞서 아내와 눈을 맞추고 답에 따라 표정과 부탁을 이어 간다.</summary>
    public sealed class OpeningDream : MonoBehaviour
    {
        private static readonly int MOTION = Shader.PropertyToID("_Motion");
        private static readonly int BLINK = Shader.PropertyToID("_Blink");
        private static readonly int OVERLAY = Shader.PropertyToID("_Overlay");

        [Header("꿈 화면")]
        [SerializeField] private RawImage _picture;
        [SerializeField] private TMP_Text _caption;
        [SerializeField] private DreamSound _sound;
        [SerializeField] private DreamAnswers _answers;

        [Header("꿈 시작부터의 시간 (초)")]
        [SerializeField, Min(0f)] private float _darkSeconds = 1.05f;
        [SerializeField, Min(0.1f)] private float _openSeconds = 1.55f;
        [SerializeField] private Vector2 _salutation = new Vector2(2.65f, 4f);
        [SerializeField] private Vector2 _wakeLine = new Vector2(4.55f, 6.55f);
        [SerializeField] private Vector2 _playerBlink = new Vector2(6.65f, 7.36f);
        [SerializeField] private Vector2 _silence = new Vector2(7.65f, 8.87f);
        [SerializeField, Min(0f)] private float _questionAt = 9.07f;
        [SerializeField, Min(0.1f)] private float _showAnswersAfter = 0.85f;
        [SerializeField, Min(0.01f)] private float _captionFade = 0.24f;

        [Header("답변 이후의 시간 (초)")]
        [SerializeField] private Vector2 _reaction = new Vector2(0.33f, 2.15f);
        [SerializeField] private Vector2 _request = new Vector2(2.88f, 5.17f);
        [SerializeField, Min(0.1f)] private float _leanSeconds = 1.42f;
        [SerializeField, Range(0f, 0.24f)] private float _pushIn = 0.13f;
        [SerializeField, Min(0.1f)] private float _promiseSeconds = 3.12f;
        [SerializeField, Min(0.1f)] private float _closeSeconds = 0.92f;

        private Material _ink;
        private Answer _answer;
        private float _elapsed;
        private float _replyTime;
        private float _choiceFade;
        private string _key;

        public bool WaitingForAnswer { get; private set; }
        public bool Waking { get; private set; }

        void OnDestroy()
        {
            if (_ink != null) Destroy(_ink);
        }

        /// <summary>
        /// 원화 재질을 인스턴스에 준비하고 이전 대답과 자막을 지운 뒤 암전에서 자연음을 시작한다.
        /// </summary>
        public void Begin()
        {
            if (_ink == null)
            {
                _ink = new Material(_picture.material);
                _picture.material = _ink;
            }
            _elapsed = _replyTime = _choiceFade = 0f;
            _answer = Answer.Waiting;
            Flags.Set("fac_dream_yes", false);
            Flags.Set("fac_dream_who", false);
            Flags.Set("fac_dream_silent", false);
            Waking = WaitingForAnswer = false;
            _key = null;
            _answers.Hide();
            gameObject.SetActive(true);
            Tick(0f);
        }

        /// <summary>
        /// dt만큼 바람과 화면 시간을 진행하며 대답을 기다리는 동안에는 다음 대사를 보류한다.
        /// </summary>
        public void Tick(float dt)
        {
            _elapsed += dt;
            _caption.alpha = 0f;
            _choiceFade = Mathf.MoveTowards(_choiceFade, WaitingForAnswer ? 1f : 0f, dt / _captionFade);
            if (_answer == Answer.Waiting) Intro();
            else Reply(dt);
        }

        /// <summary>
        /// 시작 경과 시간과 자막 구간을 사용해 인사, 플레이어의 눈 깜빡임과 질문을 보여 준다.
        /// 선택이 확정되면 대답을 보관하고 버튼을 닫는다.
        /// </summary>
        private void Intro()
        {
            float light = Ease((_elapsed - _darkSeconds) / _openSeconds);
            float blink = Blink(Mathf.InverseLerp(_playerBlink.x, _playerBlink.y, _elapsed));
            float promptTime = _elapsed - _questionAt;
            Caption("dream.greeting", _elapsed, _salutation);
            Caption("dream.wake", _elapsed, _wakeLine);
            Caption("dream.pause", _elapsed, _silence);
            if (promptTime >= 0f)
                Caption("dream.recognize", promptTime, new Vector2(0f, float.PositiveInfinity));

            if (promptTime >= _showAnswersAfter)
            {
                if (!WaitingForAnswer)
                {
                    WaitingForAnswer = true;
                    _answers.Show();
                }
                _answers.Poll();
                if (_answers.Result != Answer.Waiting)
                {
                    _answer = _answers.Result;
                    Flags.Set("fac_dream_yes", _answer == Answer.Yes);
                    Flags.Set("fac_dream_who", _answer == Answer.Who);
                    Flags.Set("fac_dream_silent", _answer == Answer.Silent);
                    WaitingForAnswer = false;
                    _answers.Hide();
                }
            }

            _sound.Mix(Ease(_elapsed / 0.68f), 1f);
            float restingBlink = Blink(Mathf.Repeat(Mathf.Max(0f, promptTime - 4f), 8.4f) / 0.52f);
            Render(light, 0f, restingBlink, blink);
        }

        /// <summary>
        /// 확정된 답과 dt로 반응과 시선 변화를 진행한다. 다가오는 동안 새소리를 줄이고 마지막 부탁 뒤 암전에서 기상을 알린다.
        /// </summary>
        private void Reply(float dt)
        {
            _replyTime += dt;
            bool relieved = _answer == Answer.Yes;
            bool stranger = _answer == Answer.Who;
            string reaction = relieved ? "dream.relief" : stranger ? "dream.likeThat" : "dream.noAnswer";
            Caption(reaction, _replyTime, _reaction);
            if (!stranger) Caption("dream.request", _replyTime, _request);

            float leanStart = stranger ? _reaction.y : _request.y;
            float lean = Ease((_replyTime - leanStart) / _leanSeconds);
            float finalTime = _replyTime - leanStart - _leanSeconds;
            Caption("dream.promise", finalTime, new Vector2(0f, _promiseSeconds));
            float black = Ease((finalTime - _promiseSeconds) / _closeSeconds);
            _sound.Mix(1f - black, 1f - lean);
            Render(1f - black, lean * _pushIn, relieved ? Blink(_replyTime / 0.94f) : 0f);
            if (black < 1f) return;
            Waking = true;
            gameObject.SetActive(false);
        }

        /// <summary>
        /// time이 span 안이면 key의 현지화 문장을 표시하고 구간 양 끝에서 자막을 흐리게 한다.
        /// </summary>
        private void Caption(string key, float time, Vector2 span)
        {
            if (time < span.x || time >= span.y) return;
            if (_key != key)
            {
                _caption.text = Strings.Get(key);
                _key = key;
            }
            float local = time - span.x;
            float edge = Mathf.Min(local, span.y - time);
            _caption.alpha = Ease(edge / _captionFade);
        }

        /// <summary>
        /// 시야 밝기, 접근 정도, 아내와 플레이어의 눈 감김 정도를 원화 전용 재질에 전달한다.
        /// </summary>
        private void Render(float light, float push, float blink, float playerBlink = 0f)
        {
            _ink.SetVector(MOTION, new Vector4(_elapsed, light, push, playerBlink));
            _ink.SetFloat(BLINK, blink);
            _ink.SetVector(OVERLAY, new Vector4(_choiceFade, _caption.alpha, 0f, 0f));
        }

        /// <summary>진행 비율 t를 받아 감기와 뜨기의 속도가 다른 눈꺼풀 닫힘 비율을 반환한다.</summary>
        private static float Blink(float t) => Ease(Mathf.Min(t / 0.38f, (1f - t) / 0.49f));

        /// <summary>진행 비율 t를 양 끝에서 부드럽게 멎는 0~1 값으로 바꿔 반환한다.</summary>
        private static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
    }
}
