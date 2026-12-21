using UnityEngine;
using UnityEngine.InputSystem;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 까마귀가 눈 주인의 이름으로 잠가 둔 메시지를 판독기 화면에 글자로 띄운다. 이름을 찾은 순간의 장면이 끝나면 판독기가 부른다.
    /// 주변이 다시 어두워지며 홍채가 붉게 물들고, 메시지가 한 칸씩 지직거리며 적힌다. 누르면 다음 칸으로 넘어가고, 알림 문구가 있으면 마지막에 그것을 적는다.
    /// 다 보면 사건에 본 것으로 적고 판독기를 돌려준다. 마지막 사건이면 판독기를 돌려주지 않고 어두운 채 끝 씬으로 넘어간다.
    /// </summary>
    public class CrowMessage : MonoBehaviour
    {
        private enum Step { None, Darken, Type, Wait, Fade }

        [Header("연결")]
        [Tooltip("메시지가 나오는 판독기")]
        [SerializeField] private EyeReader _reader;
        [Tooltip("메시지가 담긴 까마귀 사건들. 사건마다 그 눈 주인의 이름을 맞혔을 때 나온다")]
        [SerializeField] private CrowCase[] _cases = new CrowCase[0];
        [Tooltip("메시지를 적는 글")]
        [SerializeField] private TMP_Text _text;
        [Tooltip("마지막 사건의 메시지 뒤 끝 씬으로 넘기는 게임 흐름")]
        [SerializeField] private GameFlow _flow;

        [Header("끝")]
        [Tooltip("마지막 사건의 메시지를 다 보면 부를 씬 이름. 빌드 설정에 들어 있어야 한다. 비우면 어두운 화면에 머문다")]
        [SerializeField] private string _endScene = "Title";

        [Header("문구")]
        [Tooltip("메시지 뒤에 마지막으로 나오는 알림. 비우면 메시지만 나온다")]
        [SerializeField, SceneText] private string _notice;

        [Header("시간 (초)")]
        [Tooltip("주변이 어두워지는 시간")]
        [SerializeField, Min(0.05f)] private float _darkenSeconds = 0.8f;
        [Tooltip("글자 하나가 적히는 간격")]
        [SerializeField, Min(0.01f)] private float _letterSeconds = 0.07f;
        [Tooltip("다 적힌 뒤 눌러서 넘길 수 있게 되기까지의 시간")]
        [SerializeField, Min(0f)] private float _restSeconds = 0.3f;
        [Tooltip("글이 사라지며 주변이 밝아지는 시간")]
        [SerializeField, Min(0.05f)] private float _fadeSeconds = 0.7f;

        [Header("화면")]
        [Tooltip("눈으로 다가가는 정도. 1이면 미로로 들어갈 때만큼 다가간다")]
        [SerializeField, Range(0f, 1f)] private float _zoom = 0.7f;
        [Tooltip("눈 둘레의 기계를 가리는 어둠의 진하기")]
        [SerializeField, Range(0f, 1f)] private float _shade = 0.95f;
        [Tooltip("적히는 자리 끝에 잠깐 비치는 깨진 글자들")]
        [SerializeField] private string _noise = "#%&@*/<>";
        [Tooltip("글이 적히는 동안 떨리는 폭")]
        [SerializeField, Min(0f)] private float _jitter = 2f;
        [Tooltip("메시지 글의 색. 홍채가 붉으므로 밝은 색으로 둔다")]
        [SerializeField] private Color _messageInk = new Color(0.96f, 0.9f, 0.88f);
        [Tooltip("메시지가 나오는 동안 홍채를 물들이는 색")]
        [SerializeField] private Color _eyeColor = new Color(0.9f, 0.12f, 0.1f);
        [Tooltip("마지막 알림 글의 색")]
        [SerializeField] private Color _noticeInk = new Color(0.72f, 0.74f, 0.75f);

        [Header("소리")]
        [Tooltip("메시지가 열릴 때")]
        [SerializeField] private SoundCue _openSound = SoundCue.DeadSwitch;
        [Tooltip("글자가 적힐 때")]
        [SerializeField] private SoundCue _typeSound = SoundCue.TextBlip;

        private Step _step = Step.None;
        // 지금 단계가 시작된 뒤의 시간
        private float _time;
        // 지금 적는 칸. 메시지 칸 수와 같으면 마지막 알림이다
        private int _line;
        private int _shownLetters;
        // 메시지를 연 클릭으로 바로 넘기지 않도록 기억하는 시작 프레임
        private int _startFrame;
        private Vector2 _home;
        // 지금 메시지를 보이는 사건
        private CrowCase _case;

        /// <summary>메시지가 나오는 중인지</summary>
        public bool IsPlaying => _step != Step.None;

        /// <summary>지금 적는 칸이 마지막 알림인지</summary>
        private bool AtNotice => _line >= _case.Message.Length;

        /// <summary>지금 적은 칸이 마지막 칸인지. 알림 문구가 없으면 메시지의 마지막 칸이다</summary>
        private bool AtLast => string.IsNullOrEmpty(_notice) ? _line >= _case.Message.Length - 1 : AtNotice;

        /// <summary>지금 적는 칸의 글. 현재 언어로 바꾼 것이다</summary>
        private string LineText => AtNotice ? Strings.Scene(_notice) : Strings.Scene(_case.Message[_line]);

        void Start()
        {
            _home = _text.rectTransform.anchoredPosition;
            _text.text = "";
            _text.alpha = 0f;
        }

        void Update()
        {
            if (_step == Step.None) return;
            _time += Time.deltaTime;
            switch (_step)
            {
                case Step.Darken: TickDarken(); break;
                case Step.Type: TickType(); break;
                case Step.Wait: TickWait(); break;
                case Step.Fade: TickFade(); break;
            }
        }

        /// <summary>
        /// 이름을 맞힌 눈에 아직 보지 않은 까마귀의 메시지가 있으면 보이기 시작한다.
        /// eye(이름을 맞힌 눈의 판독기 자리 번호)와 사건들의 눈 번호, 본 여부를 사용하며, 시작했으면 true를 반환하고 _case와 장면의 상태를 바꾼다.
        /// </summary>
        public bool Begin(int eye)
        {
            if (_step != Step.None) return false;
            _case = FindCase(eye);
            if (_case == null) return false;
            _line = 0;
            _startFrame = Time.frameCount;
            _text.text = "";
            _text.alpha = 1f;
            GameSound.Play(_openSound);
            Enter(Step.Darken);
            return true;
        }

        /// <summary>
        /// 판독기 자리의 눈에 걸린 사건 가운데 메시지를 아직 보지 않은 것을 찾는다.
        /// eye와 _cases, 사건마다의 본 여부를 사용하며, 찾은 사건이나 없으면 null을 반환한다.
        /// </summary>
        private CrowCase FindCase(int eye)
        {
            foreach (CrowCase crowCase in _cases)
                if (crowCase.Eye == eye && !CrowCaseProgress.IsMessageSeen(crowCase)) return crowCase;
            return null;
        }

        /// <summary>
        /// 주변을 어둡게 하며 눈으로 다가가고 홍채를 붉게 물들인다. 다 어두워지면 첫 칸을 적기 시작한다.
        /// _time, _darkenSeconds, _eyeColor를 사용하며, 판독기 화면 값과 눈의 불빛, 장면의 단계를 바꾼다.
        /// </summary>
        private void TickDarken()
        {
            float part = Mathf.Clamp01(_time / _darkenSeconds);
            _reader.SetRevealLook(_zoom * part, _shade * part, true);
            _reader.SetRevealTint(_eyeColor, part);
            if (part >= 1f) StartLine();
        }

        /// <summary>
        /// 지금 칸을 한 글자씩 적는다. 적히는 자리 끝에는 깨진 글자가 비치고 글이 떨린다. 누르면 칸을 다 적는다.
        /// _time, _letterSeconds, 지금 칸의 글을 사용하며, 글의 내용과 자리, _shownLetters, 장면의 단계를 바꾼다.
        /// </summary>
        private void TickType()
        {
            string line = LineText;
            int count = Mathf.Min(line.Length, Mathf.FloorToInt(_time / _letterSeconds));
            if (AdvancePressed()) count = line.Length;
            if (count > _shownLetters && count < line.Length && !char.IsWhiteSpace(line[count - 1])) GameSound.Play(_typeSound);
            _shownLetters = count;
            if (count >= line.Length)
            {
                _text.text = line;
                _text.rectTransform.anchoredPosition = _home;
                Enter(Step.Wait);
                return;
            }
            char noise = _noise.Length > 0 ? _noise[Random.Range(0, _noise.Length)] : ' ';
            _text.text = line.Substring(0, count) + noise;
            _text.rectTransform.anchoredPosition = _home + Random.insideUnitCircle * _jitter;
        }

        /// <summary>
        /// 다 적힌 칸을 보이며 누르기를 기다린다. 누르면 다음 칸을 적고, 마지막 칸이었으면 글을 거둔다.
        /// _time, _restSeconds, _line을 사용하며, _line과 장면의 단계를 바꾼다.
        /// </summary>
        private void TickWait()
        {
            if (_time < _restSeconds || !AdvancePressed()) return;
            GameSound.Play(SoundCue.Advance);
            if (AtLast)
            {
                Enter(Step.Fade);
                return;
            }
            _line++;
            StartLine();
        }

        /// <summary>
        /// 글을 흐리게 지우며 주변을 밝히고 홍채의 붉은빛을 거두고, 다 지우면 메시지를 본 것으로 적고 판독기를 돌려준다.
        /// 마지막 사건이면 주변을 어둡고 홍채를 붉은 채 두고, 판독기를 돌려주지 않은 채 끝 씬으로 넘어간다.
        /// _time, _fadeSeconds, 사건의 끝 여부, _endScene, _eyeColor를 사용하며, 글의 진하기, 판독기 화면 값, 눈의 불빛, 사건의 본 여부, 장면의 단계를 바꾼다.
        /// </summary>
        private void TickFade()
        {
            float part = Mathf.Clamp01(_time / _fadeSeconds);
            _text.alpha = 1f - part;
            if (!_case.EndsGame)
            {
                _reader.SetRevealLook(_zoom * (1f - part), _shade * (1f - part), true);
                _reader.SetRevealTint(_eyeColor, 1f - part);
            }
            if (part < 1f) return;
            _text.text = "";
            _step = Step.None;
            CrowCaseProgress.MarkMessageSeen(_case);
            if (!_case.EndsGame)
            {
                _reader.EndReveal();
                return;
            }
            if (!string.IsNullOrEmpty(_endScene)) _flow.BeginCallScene(_endScene);
        }

        /// <summary>
        /// 지금 칸을 처음부터 적기 시작한다. 메시지와 마지막 알림은 글색이 다르다.
        /// _line을 사용하며, 글의 색과 내용, _shownLetters, 장면의 단계를 바꾼다.
        /// </summary>
        private void StartLine()
        {
            _text.color = AtNotice ? _noticeInk : _messageInk;
            _text.text = "";
            _shownLetters = 0;
            Enter(Step.Type);
        }

        /// <summary>
        /// 장면의 다음 단계로 넘어가고 그 단계의 시간을 처음부터 센다.
        /// step을 사용하며, _step과 _time을 바꾼다.
        /// </summary>
        private void Enter(Step step)
        {
            _step = step;
            _time = 0f;
        }

        /// <summary>
        /// 이번 프레임에 넘기기 입력이 들어왔는지 구한다. 메시지를 연 프레임과 대화나 통화가 입력을 막는 동안은 무시한다.
        /// 키보드, 게임패드, 클릭 입력을 사용하며, 눌렸으면 true를 반환한다.
        /// </summary>
        private bool AdvancePressed()
        {
            if (Time.frameCount == _startFrame || ModalInput.Blocks(Modal.Encounter | Modal.Call)) return false;
            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            return (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
                   || (pad != null && pad.buttonSouth.wasPressedThisFrame)
                   || AdvanceClick.PressedThisFrame();
        }
    }
}
