using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 추리 질문으로 여는 문 앞에서 대화하는 동안, 그 답에 필요한 모은 단서 구슬들을 화면에 원을 그리며 돌게 한다.
    /// 구슬마다 위에 단서 이름이 붙어 따라 돈다. 틀린 답을 고르면 구슬들이 잠깐 엇박자로 흔들린다.
    /// 정답을 고르면 구슬들이 빨라지며 하나의 결론 구슬로 합쳐지고, 그 아래 결론 문장이 새겨진 뒤 구슬이 문으로 날아가 박힌다.
    /// 구슬, 이름 칸, 결론 구슬, 결론 문장은 씬에 미리 만들어 둔다. 게임 시간이 멈춰도 실제 시간으로 움직인다.
    /// </summary>
    public class GateClueOrbit : MonoBehaviour
    {
        private enum Phase { Orbit, Lower, Accelerate, Merge, Conclude, Fly }

        [Header("연결")]
        [Tooltip("문 앞 대화와 단서 정보를 맡는 디렉터")]
        [SerializeField] private EyeMazeDirector _director;
        [Tooltip("미로를 비추는 카메라. 결론 구슬이 날아갈 문의 화면 위치를 구할 때 쓴다")]
        [SerializeField] private Camera _worldCamera;
        [Tooltip("도는 구슬들. 피벗을 가운데에 두고, 단서보다 적으면 남는 단서는 보이지 않는다")]
        [SerializeField] private KeyGraphic[] _keys;
        [Tooltip("구슬마다 위에 붙는 단서 이름. _keys와 같은 순서로 둔다")]
        [SerializeField] private Text[] _labels;
        [Tooltip("단서들이 합쳐져 생기는 결론 구슬. 피벗을 가운데에 둔다")]
        [SerializeField] private KeyGraphic _conclusionKey;
        [Tooltip("결론 구슬 아래에 새겨지는 결론 문장")]
        [SerializeField] private Text _conclusionLabel;

        [Header("자리")]
        [Tooltip("이 오브젝트 가운데에서 원의 중심까지의 거리(캔버스 단위). 결론 구슬도 여기서 생긴다")]
        [SerializeField] private Vector2 _centerOffset = new Vector2(0f, 90f);
        [Tooltip("구슬들이 도는 반지름(캔버스 단위)")]
        [SerializeField] private float _radius = 170f;
        [Tooltip("원을 납작하게 눌러 보이게 하는 세로 배율 (1이면 동그란 원)")]
        [SerializeField, Range(0.2f, 1f)] private float _verticalScale = 0.55f;
        [Tooltip("안쪽(화면 아래쪽)을 지날 때와 바깥쪽을 지날 때의 크기 차이 (0이면 같음)")]
        [SerializeField, Range(0f, 0.6f)] private float _depthScale = 0.25f;
        [Tooltip("가속이 끝날 때 반지름 배율. 이만큼 좁아진 뒤 가운데로 빨려 든다")]
        [SerializeField, Range(0f, 1f)] private float _innerRadiusScale = 0.3f;
        [Tooltip("결론 구슬의 크기 배율")]
        [SerializeField] private float _conclusionScale = 1.6f;
        [Tooltip("결론 구슬이 생길 때 잠깐 더 커지는 정도 (0이면 튀지 않음)")]
        [SerializeField] private float _conclusionPop = 0.3f;
        [Tooltip("결론 구슬이 문에 박힐 때의 크기 배율")]
        [SerializeField] private float _gateScale = 0.35f;

        [Header("돌기")]
        [Tooltip("평소 도는 빠르기(초당 도)")]
        [SerializeField] private float _degreesPerSecond = 35f;
        [Tooltip("나타나고 사라지는 시간(초)")]
        [SerializeField] private float _fadeSeconds = 0.5f;

        [Header("틀린 답")]
        [Tooltip("틀린 답을 골랐을 때 흔들리는 시간(초)")]
        [SerializeField] private float _missSeconds = 0.7f;
        [Tooltip("흔들리는 폭(캔버스 단위)")]
        [SerializeField] private float _missShake = 18f;
        [Tooltip("흔들리는 동안 가장 느려질 때의 빠르기 배율")]
        [SerializeField, Range(0f, 1f)] private float _missSlow = 0.3f;
        // 틀린 답을 고른 순간 구슬이 물드는 실패 색과 그 세기 추가
        [Tooltip("틀린 답을 골랐을 때 구슬이 물드는 색")]
        [SerializeField] private Color _missColor = new Color(0.85f, 0.18f, 0.18f, 1f);
        [Tooltip("고른 순간 실패 색으로 물드는 정도 (0이면 물들지 않음). 흔들림과 함께 서서히 돌아온다")]
        [SerializeField, Range(0f, 1f)] private float _missTint = 0.55f;

        [Header("결론 연출")]
        [Tooltip("정답을 고른 뒤 대화 칸이 내려가기를 기다리는 시간(초)")]
        [SerializeField] private float _lowerSeconds = 0.45f;
        [Tooltip("구슬들이 점점 빨라지며 원이 좁아지는 시간(초)")]
        [SerializeField] private float _accelerateSeconds = 1.8f;
        [Tooltip("가장 빠를 때 도는 빠르기(초당 도)")]
        [SerializeField] private float _maxDegreesPerSecond = 900f;
        [Tooltip("가운데로 빨려 들어가 합쳐지는 시간(초)")]
        [SerializeField] private float _mergeSeconds = 0.4f;
        [Tooltip("결론 구슬이 생길 때 흰빛에서 제 색으로 돌아오는 시간(초)")]
        [SerializeField] private float _flashSeconds = 0.5f;
        [Tooltip("결론 문장의 글자 하나가 새겨지는 시간(초)")]
        [SerializeField] private float _secondsPerChar = 0.06f;
        [Tooltip("결론 문장이 다 새겨진 뒤 머무는 시간(초)")]
        [SerializeField] private float _conclusionHoldSeconds = 1.4f;
        [Tooltip("결론 구슬이 문으로 날아가는 시간(초)")]
        [SerializeField] private float _flySeconds = 0.6f;

        private readonly List<string> _shown = new List<string>();
        private RectTransform _rect;
        private Camera _canvasCamera;
        private Phase _phase;
        private float _phaseT;
        private float _angle;
        private float _alpha;
        private int _lastMisses;
        // 마지막으로 본 다시 시작 횟수 추가
        private int _lastResets;
        private float _missT = -1f;
        private Color _conclusionColor = Color.white;
        private string _conclusionText = "";

        void Start()
        {
            _rect = (RectTransform)transform;
            Canvas canvas = GetComponentInParent<Canvas>();
            _canvasCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            _lastMisses = _director.Inquiry.GateAskMisses;
            _lastResets = _director.ResetCount;
            ShowConclusion(false);
            ApplyOrbit(_radius, 0f, 0f, 0f);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            // 대화 기록 창이 열려 있는 동안에는 공전과 틀린 답 흔들림도 결론 연출처럼 멈춤
            if (ModalInput.IsOpen(Modal.DialogueLog | Modal.Settings)) return;
            if (_phase == Phase.Orbit) TickOrbit(dt);
            else TickConclusion(dt);
        }

        /// <summary>
        /// 문 앞 대화 중 단서 구슬을 돌린다. 틀린 답이면 흔들고, 정답으로 결론 연출이 시작되면 그 단계로 넘어간다.
        /// dt와 디렉터의 문 앞 단서, 틀린 횟수, 결론 연출 상태를 사용하며, _shown, _alpha, _angle, _missT, 단계를 바꾼다.
        /// </summary>
        private void TickOrbit(float dt)
        {
            if (_director.Inquiry.Conclusion.Active)
            {
                BeginConclusion();
                return;
            }
            // 다시 시작하면 틀린 답으로 붙잡아 둔 구슬을 바로 지움
            if (_director.ResetCount != _lastResets)
            {
                _lastResets = _director.ResetCount;
                _missT = -1f;
                _alpha = 0f;
                _shown.Clear();
                _lastMisses = _director.Inquiry.GateAskMisses;
            }
            IReadOnlyList<string> clues = _director.Inquiry.GateAskClues();
            bool show = clues.Count > 0;
            if (show && !SameAs(clues))
            {
                _shown.Clear();
                _shown.AddRange(clues);
            }
            // 틀린 답은 같은 순간 대화가 끝나므로 아직 보이던 구슬로 흔들림을 시작함
            if (_director.Inquiry.GateAskMisses != _lastMisses)
            {
                _lastMisses = _director.Inquiry.GateAskMisses;
                if (show || _alpha > 0f)
                {
                    _missT = 0f;
                    // 틀린 답으로 구슬들이 흔들리기 시작하면 쇠붙이 울림을 낸다.
                    GameSound.Play(SoundCue.OrbWrong);
                }
            }
            // 흔들리는 동안에는 대화가 끝나도 사라지지 않게 붙잡아 실패가 보이게 함
            bool hold = show || _missT >= 0f;
            _alpha = Mathf.MoveTowards(_alpha, hold ? 1f : 0f, _fadeSeconds > 0f ? dt / _fadeSeconds : 1f);
            if (_alpha <= 0f) _shown.Clear();

            float speed = _degreesPerSecond;
            float shake = 0f;
            float fail = 0f;
            if (_missT >= 0f)
            {
                _missT += dt;
                float k = _missT / Mathf.Max(0.01f, _missSeconds);
                if (k >= 1f) _missT = -1f;
                else
                {
                    // 흔들림은 고른 순간 가장 세고 서서히 가라앉는다.
                    float env = 1f - k;
                    speed *= Mathf.Lerp(1f, _missSlow, env);
                    shake = _missShake * env;
                    // 실패 색도 고른 순간 가장 진하고 흔들림과 함께 빠짐
                    fail = _missTint * env;
                }
            }
            _angle = Mathf.Repeat(_angle + speed * dt, 360f);
            ApplyOrbit(_radius, _alpha, shake, 0f, fail);
        }

        /// <summary>
        /// 결론 연출을 시작한다. 합쳐질 단서와 결론 문장, 결론 구슬 색을 정한다.
        /// 디렉터의 결론 단서와 결론 문장을 사용하며, _shown, _alpha, _conclusionColor, _conclusionText, 단계를 바꾼다.
        /// </summary>
        private void BeginConclusion()
        {
            _shown.Clear();
            _shown.AddRange(_director.Inquiry.Conclusion.Clues);
            _alpha = 1f;
            _missT = -1f;
            _conclusionText = _director.Inquiry.Conclusion.Text;
            Color sum = Color.clear;
            foreach (string f in _shown) sum += _director.Inventory.ClueColor(f);
            _conclusionColor = _shown.Count > 0 ? sum / _shown.Count : Color.white;
            _conclusionColor.a = 1f;
            _conclusionKey.Seed = KeyGraphic.SeedOf(_conclusionText);
            _conclusionKey.Broken = false;
            SetPhase(Phase.Lower);
        }

        /// <summary>
        /// 결론 연출을 단계별로 진행한다. 가속이 시작된 뒤에는 Space로 다음 단계로 넘어간다. 결론 문장이 다 새겨지기 전이면 먼저 다 보인다.
        /// dt, 단계와 단계 시간, Space 입력, 연출 설정값을 사용하며, 구슬과 결론 구슬, 결론 문장의 표시를 바꾸고 마지막에 디렉터의 FinishConclusion을 부른다.
        /// </summary>
        private void TickConclusion(float dt)
        {
            if (!_director.Inquiry.Conclusion.Active)
            {
                // 연출 중에 상담이 다시 시작되면 그대로 접는다.
                EndConclusion();
                return;
            }
            _phaseT += dt;
            bool skip = _phase >= Phase.Accelerate && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
            // 모여드는 동안 건너뛰면 모여드는 소리를 짧게 줄여 끊는다. 합쳐지는 소리는 결론 구슬이 생길 때 한 번만 난다.
            if (skip && _phase <= Phase.Merge) GameSound.Stop(SoundCue.OrbRiseLong);
            switch (_phase)
            {
                case Phase.Lower:
                    _angle = Mathf.Repeat(_angle + _degreesPerSecond * dt, 360f);
                    ApplyOrbit(_radius, 1f, 0f, 0f);
                    if (_phaseT >= _lowerSeconds)
                    {
                        SetPhase(Phase.Accelerate);
                        // 구슬들이 빨라지며 모여들기 시작하면 모여드는 소리를 낸다.
                        GameSound.Play(SoundCue.OrbRiseLong);
                    }
                    break;

                case Phase.Accelerate:
                {
                    float k = Mathf.Clamp01(_phaseT / Mathf.Max(0.01f, _accelerateSeconds));
                    // 처음엔 천천히, 끝으로 갈수록 급하게 빨라진다.
                    float speed = Mathf.Lerp(_degreesPerSecond, _maxDegreesPerSecond, k * k);
                    _angle = Mathf.Repeat(_angle + speed * dt, 360f);
                    float radius = Mathf.Lerp(_radius, _radius * _innerRadiusScale, Mathf.SmoothStep(0f, 1f, k));
                    ApplyOrbit(radius, 1f - k, 0f, 0.35f * k * k);
                    if (k >= 1f || skip) SetPhase(Phase.Merge);
                    break;
                }

                case Phase.Merge:
                {
                    float k = Mathf.Clamp01(_phaseT / Mathf.Max(0.01f, _mergeSeconds));
                    _angle = Mathf.Repeat(_angle + _maxDegreesPerSecond * dt, 360f);
                    ApplyOrbit(_radius * _innerRadiusScale * (1f - k * k), 0f, 0f, Mathf.Lerp(0.35f, 1f, k));
                    if (k >= 1f || skip)
                    {
                        _shown.Clear();
                        ApplyOrbit(0f, 0f, 0f, 0f);
                        ShowConclusion(true);
                        // 결론 구슬이 생기는 순간 합쳐지는 소리를 낸다. 이 단계는 결론마다 한 번만 지난다.
                        GameSound.Play(SoundCue.OrbMerge);
                        SetPhase(Phase.Conclude);
                    }
                    break;
                }

                case Phase.Conclude:
                {
                    float typeSeconds = _conclusionText.Length * _secondsPerChar;
                    if (skip && _phaseT < typeSeconds)
                    {
                        // 글이 다 새겨지기 전에 누르면 먼저 다 보인다.
                        _phaseT = typeSeconds;
                        skip = false;
                    }
                    float pop = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_phaseT / 0.3f));
                    ApplyConclusionKey(_centerOffset, _conclusionScale * (1f + _conclusionPop * pop), 1f - Mathf.Clamp01(_phaseT / Mathf.Max(0.01f, _flashSeconds)));
                    int shownChars = _secondsPerChar > 0f ? Mathf.Min(_conclusionText.Length, Mathf.FloorToInt(_phaseT / _secondsPerChar)) : _conclusionText.Length;
                    ApplyConclusionLabel(shownChars, 1f);
                    if (_phaseT >= typeSeconds + _conclusionHoldSeconds || skip)
                    {
                        // 빨간 문은 바로 뒤 장면에서 구슬을 끼우므로 날아가기 없이 끝냄
                        if (_director.Inquiry.Conclusion.ToAbyss)
                        {
                            EndConclusion();
                            _director.Inquiry.FinishConclusion();
                        }
                        else SetPhase(Phase.Fly);
                    }
                    break;
                }

                case Phase.Fly:
                {
                    float k = Mathf.Clamp01(_phaseT / Mathf.Max(0.01f, _flySeconds));
                    float e = k * k;
                    Vector2 pos = Vector2.Lerp(_centerOffset, GateLocal(), e);
                    ApplyConclusionKey(pos, Mathf.Lerp(_conclusionScale, _gateScale, e), 0.6f * k * k);
                    ApplyConclusionLabel(_conclusionText.Length, 1f - Mathf.Clamp01(k * 2f));
                    if (k >= 1f || skip)
                    {
                        EndConclusion();
                        _director.Inquiry.FinishConclusion();
                    }
                    break;
                }
            }
        }

        /// <summary>
        /// 결론 연출 단계를 바꾸고 단계 시간을 처음으로 돌린다.
        /// phase를 사용하며, _phase와 _phaseT를 바꾼다.
        /// </summary>
        private void SetPhase(Phase phase)
        {
            _phase = phase;
            _phaseT = 0f;
        }

        /// <summary>
        /// 결론 연출을 접고 평소 돌기로 돌아간다. 결론 구슬과 문장, 도는 구슬을 숨긴다.
        /// 입력값은 없으며, 단계, _shown, _alpha, 구슬과 결론 표시를 바꾼다.
        /// </summary>
        private void EndConclusion()
        {
            SetPhase(Phase.Orbit);
            _shown.Clear();
            _alpha = 0f;
            _lastMisses = _director.Inquiry.GateAskMisses;
            ShowConclusion(false);
            ApplyOrbit(_radius, 0f, 0f, 0f);
        }

        /// <summary>
        /// 지금 보이는 단서 목록이 clues와 같은지 판단한다.
        /// clues와 _shown을 사용하며, 같으면 true를 반환한다.
        /// </summary>
        private bool SameAs(IReadOnlyList<string> clues)
        {
            if (clues.Count != _shown.Count) return false;
            for (int i = 0; i < clues.Count; i++)
                if (clues[i] != _shown[i]) return false;
            return true;
        }

        /// <summary>
        /// 보이는 단서마다 구슬의 모양, 색, 자리, 크기와 이름을 맞추고 남는 구슬은 끈다.
        /// radius(도는 반지름), labelAlpha(이름 진하기), shake(흔들림 폭), flash(흰빛으로 빛나는 정도), fail(실패 색으로 물드는 정도)와 _shown, _angle, _alpha를 사용하며,
        /// 구슬과 이름 칸의 활성 상태, 모양, 색, 자리, 크기, 글을 바꾼다.
        /// </summary>
        private void ApplyOrbit(float radius, float labelAlpha, float shake, float flash, float fail = 0f)
        {
            int n = _shown.Count;
            for (int i = 0; i < _keys.Length; i++)
            {
                KeyGraphic key = _keys[i];
                bool on = i < n && _alpha > 0f;
                if (key.gameObject.activeSelf != on) key.gameObject.SetActive(on);
                if (!on) continue;

                string flag = _shown[i];
                key.Seed = KeyGraphic.SeedOf(flag);
                key.Broken = _director.Inventory.NeedsCombining(flag);
                // 조각 크기 넘기기
                key.Portion = _director.Inventory.CluePortion(flag);
                Color c = Color.Lerp(_director.Inventory.ClueColor(flag), Color.white, flash);
                // 틀린 답이면 실패 색으로 물들임
                c = Color.Lerp(c, _missColor, fail);
                c.a = _alpha;
                key.color = c;

                // 원을 세로로 눌러 비스듬히 내려다본 고리처럼 보이게 하고, 앞쪽(아래)을 지날수록 크게 그린다.
                float rad = (_angle + 360f * i / n) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad) * _verticalScale);
                // 흔들릴 때는 구슬마다 박자를 어긋나게 해서 서로 엇갈리게 한다.
                float wobble = shake * Mathf.Sin(Time.unscaledTime * 38f + i * 2.4f);
                key.rectTransform.anchoredPosition = _centerOffset + dir * (radius + wobble);
                key.rectTransform.localScale = Vector3.one * (1f - _depthScale * Mathf.Sin(rad) * 0.5f);

                Text label = _labels[i];
                string title = _director.Inventory.ClueTitle(flag);
                if (label.text != title) label.text = title;
                Color lc = label.color;
                lc.a = _alpha * labelAlpha;
                label.color = lc;
            }
        }

        /// <summary>
        /// 결론 구슬과 결론 문장을 보이거나 숨긴다.
        /// on을 사용하며, 결론 구슬과 결론 문장의 활성 상태를 바꾼다.
        /// </summary>
        private void ShowConclusion(bool on)
        {
            if (_conclusionKey.gameObject.activeSelf != on) _conclusionKey.gameObject.SetActive(on);
            if (_conclusionLabel.gameObject.activeSelf != on) _conclusionLabel.gameObject.SetActive(on);
        }

        /// <summary>
        /// 결론 구슬의 자리, 크기, 빛을 맞춘다.
        /// pos(캔버스 자리), scale, flash(흰빛으로 빛나는 정도)와 _conclusionColor를 사용하며, 결론 구슬의 자리, 크기, 색을 바꾼다.
        /// </summary>
        private void ApplyConclusionKey(Vector2 pos, float scale, float flash)
        {
            _conclusionKey.rectTransform.anchoredPosition = pos;
            _conclusionKey.rectTransform.localScale = Vector3.one * scale;
            _conclusionKey.color = Color.Lerp(_conclusionColor, Color.white, Mathf.Clamp01(flash));
        }

        /// <summary>
        /// 결론 문장을 앞에서부터 shownChars 글자만 보이게 한다. 나머지 글자는 투명하게 남겨 줄 배치가 흔들리지 않게 한다.
        /// shownChars, alpha와 _conclusionText를 사용하며, 결론 문장의 글과 색을 바꾼다.
        /// </summary>
        private void ApplyConclusionLabel(int shownChars, float alpha)
        {
            string s = shownChars >= _conclusionText.Length
                ? _conclusionText
                : _conclusionText.Substring(0, shownChars) + "<color=#00000000>" + _conclusionText.Substring(shownChars) + "</color>";
            if (_conclusionLabel.text != s) _conclusionLabel.text = s;
            Color c = _conclusionLabel.color;
            c.a = alpha;
            _conclusionLabel.color = c;
        }

        /// <summary>
        /// 결론 구슬이 박힐 문의 자리를 이 오브젝트 기준 캔버스 자리로 바꾼다.
        /// 디렉터의 문 월드 위치, _worldCamera, _canvasCamera를 사용하며, 캔버스 자리를 반환한다.
        /// </summary>
        private Vector2 GateLocal()
        {
            Vector3 screen = _worldCamera.WorldToScreenPoint(_director.Inquiry.Conclusion.GateWorld);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_rect, screen, _canvasCamera, out Vector2 local);
            return local;
        }
    }
}
