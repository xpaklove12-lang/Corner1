using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 고장 난 상담 기록 모니터의 전원 상태를 맡는다. 수리 전에는 검은 화면이고, 수리 대사를 따라 신호 없음을 거쳐 구획이 차례로 켜진다.
    /// 고장 상태로 시작하지 않는 모니터는 처음부터 켜져 있다.
    /// </summary>
    public class MonitorPower : MonoBehaviour
    {
        /// <summary>모니터 전원 단계.</summary>
        private enum Phase
        {
            Off,
            Signal,
            Booting,
            On,
        }

        [Header("고장과 수리")]
        [Tooltip("켜면 검은 화면으로 시작해 수리 대사에서 켜진다")]
        [SerializeField] private bool _startsBroken;
        [Tooltip("수리 대사가 들어 있는 엔딩 id")]
        [SerializeField] private string _repairEnding = "truth";
        [Tooltip("신호 없음이 뜨는 엔딩 줄 (첫 줄이 1)")]
        [SerializeField, Min(1)] private int _signalLine = 4;
        [Tooltip("화면이 켜지기 시작하는 엔딩 줄 (첫 줄이 1)")]
        [SerializeField, Min(1)] private int _onLine = 5;

        [Header("전원 층")]
        [SerializeField] private GameObject _layer;
        [SerializeField] private Image _screenFill;
        [SerializeField] private GameObject _reflection;
        [SerializeField] private GameObject _noSignal;
        [SerializeField] private GameObject _powerDot;
        [Tooltip("켜질 때 위에서부터 차례로 걷히는 구획 가림")]
        [SerializeField] private Image[] _sectionCovers = new Image[0];

        [Header("색")]
        [SerializeField] private Color _offColor = new Color(0.039f, 0.039f, 0.039f, 1f);
        [SerializeField] private Color _signalColor = new Color(0.11f, 0.11f, 0.11f, 1f);

        [Header("시간")]
        [SerializeField, Min(0.01f)] private float _backlightSeconds = 0.25f;
        [SerializeField, Min(0f)] private float _signalTextDelaySeconds = 0.5f;
        [Tooltip("대사를 빨리 넘겨도 신호 없음 글이 보이는 가장 짧은 시간 (초)")]
        [SerializeField, Min(0f)] private float _minNoSignalSeconds = 0.5f;
        [SerializeField, Min(0f)] private float _blankSeconds = 0.1f;
        [SerializeField, Min(0f)] private float _sectionStepSeconds = 0.15f;
        [SerializeField, Min(0.01f)] private float _sectionFadeSeconds = 0.2f;

        private Phase _phase = Phase.On;
        private float _time;

        /// <summary>화면이 다 켜져 모니터를 쓸 수 있는지</summary>
        public bool IsOn => _phase == Phase.On;

        /// <summary>꺼진 모니터의 전원을 직접 켜면 신호 오류 없이 설정된 구획 순서대로 바탕 화면을 드러낸다.</summary>
        internal void PowerOn()
        {
            if (_phase == Phase.Off) BeginBoot();
        }

        void Awake()
        {
            _powerDot.SetActive(false);
            if (!_startsBroken)
            {
                _layer.SetActive(false);
                return;
            }
            _phase = Phase.Off;
            _layer.SetActive(true);
            _reflection.SetActive(true);
            _noSignal.SetActive(false);
            _screenFill.color = _offColor;
            foreach (Image cover in _sectionCovers) cover.enabled = false;
        }

        void Update()
        {
            if (_phase == Phase.Off || _phase == Phase.On) return;
            _time += Time.unscaledDeltaTime;
            if (_phase == Phase.Signal) ApplySignal();
            else ApplyBoot();
        }

        /// <summary>
        /// 수리 대사가 어디까지 왔는지 보고 전원 단계를 올린다. 기록을 기다리는 중이면 바로 켠다.
        /// 모니터가 화면에 보이는 동안의 수리 대사만 따르고, 대사를 빨리 넘겨도 신호 없음을 정한 시간만큼 보인 뒤 켠다.
        /// director의 지금 상태와 엔딩 줄, waitingForRecord, deskShown(모니터가 보이는지)을 사용하며, 전원 단계와 전원 층을 바꾼다.
        /// </summary>
        public void Follow(EyeMazeDirector director, bool waitingForRecord, bool deskShown)
        {
            if (_phase == Phase.On) return;
            if (waitingForRecord)
            {
                TurnOn();
                return;
            }
            // 미로처럼 모니터가 보이지 않는 곳의 같은 엔딩 줄은 수리로 치지 않는다.
            if (!deskShown || director == null) return;
            if (Flags.IsOn("fac_terminal_signal"))
            {
                if (_phase == Phase.Off) BeginSignal();
                if (_phase == Phase.Signal && director.Dialogue.CurrentNode?.Id != "terminal" &&
                    director.Dialogue.CurrentNode?.Id != "repair" &&
                    _time >= _signalTextDelaySeconds + _minNoSignalSeconds) BeginBoot();
                return;
            }
            if (director.CurrentMode != EyeMazeDirector.Mode.Ending) return;
            EndingDef ending = director.Ending.CurrentEnding;
            if (ending == null || ending.Id != _repairEnding) return;
            int line = director.Ending.LineIndex + 1;
            // 켜짐 줄로 바로 넘어와도 신호 없음 단계를 거치고, 그 글이 정한 시간만큼 보인 뒤 켜기 시작한다.
            if (line >= _signalLine && _phase == Phase.Off) BeginSignal();
            if (line >= _onLine && _phase == Phase.Signal && _time >= _signalTextDelaySeconds + _minNoSignalSeconds) BeginBoot();
        }

        /// <summary>
        /// 전원 점을 켜고 백라이트가 들어오기 시작한다.
        /// 입력값은 없으며, 전원 단계, 단계 시간, 전원 점, 반사를 바꾼다.
        /// </summary>
        private void BeginSignal()
        {
            _phase = Phase.Signal;
            _time = 0f;
            _powerDot.SetActive(true);
            _reflection.SetActive(false);
        }

        /// <summary>
        /// 신호 없음 글을 지우고 구획 가림을 덮어 차례로 걷기 시작한다.
        /// _signalColor와 _sectionCovers를 사용하며, 전원 단계, 단계 시간, 전원 층의 요소를 바꾼다.
        /// </summary>
        private void BeginBoot()
        {
            _phase = Phase.Booting;
            _time = 0f;
            _powerDot.SetActive(true);
            _reflection.SetActive(false);
            _noSignal.SetActive(false);
            _screenFill.color = _signalColor;
        }

        /// <summary>
        /// 백라이트 밝기를 올리고, 정한 시간이 지나면 신호 없음 글을 보인다.
        /// _time과 색, 시간 설정을 사용하며, _screenFill의 색과 _noSignal을 바꾼다.
        /// </summary>
        private void ApplySignal()
        {
            _screenFill.color = Color.Lerp(_offColor, _signalColor, _time / _backlightSeconds);
            if (!_noSignal.activeSelf && _time >= _signalTextDelaySeconds) _noSignal.SetActive(true);
        }

        /// <summary>
        /// 잠깐 빈 화면을 둔 뒤 바탕을 걷고 구획 가림을 하나씩 걷는다. 마지막 가림이 걷히면 다 켠다.
        /// _time과 시간 설정을 사용하며, _screenFill, _sectionCovers, 전원 단계를 바꾼다.
        /// </summary>
        private void ApplyBoot()
        {
            if (_time < _blankSeconds) return;
            float since = _time - _blankSeconds;
            _screenFill.enabled = false;
            for (int i = 0; i < _sectionCovers.Length; i++)
            {
                Color color = _signalColor;
                color.a = 1f - Mathf.Clamp01((since - i * _sectionStepSeconds) / _sectionFadeSeconds);
                _sectionCovers[i].enabled = true;
                _sectionCovers[i].color = color;
            }
            if (since >= Mathf.Max(0, _sectionCovers.Length - 1) * _sectionStepSeconds + _sectionFadeSeconds) TurnOn();
        }

        /// <summary>
        /// 전원 층을 치우고 켜진 단계로 둔다.
        /// 입력값은 없으며, 전원 단계, 전원 층, 전원 점을 바꾼다.
        /// </summary>
        private void TurnOn()
        {
            _phase = Phase.On;
            _layer.SetActive(false);
            _powerDot.SetActive(true);
        }
    }
}
