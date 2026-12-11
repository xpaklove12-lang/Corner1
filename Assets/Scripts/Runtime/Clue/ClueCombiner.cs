using System.Collections;

using UnityEngine;
using UnityEngine.InputSystem;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 구슬 조합 화면. 처음 고른 구슬을 화면 가운데에 크게 띄우고, 문 화면에서 다른 구슬을 고르면 두 구슬이 서로 마주 보며 가운데를 돈다.
    /// 추리 대화는 디렉터가 대화 칸으로 진행하고, 맞으면 두 구슬이 합쳐지고 틀리거나 이어지지 않으면 갈라진다.
    /// 열린 동안 게임 시간을 멈추고, 움직임은 실제 시간으로 진행한다.
    /// 합쳐진 구슬이 빨간 문을 여는 구슬이면 그 아래 결론 문장을 큰 글씨로 한 글자씩 새긴 뒤 닫는다.
    /// </summary>
    public class ClueCombiner : MonoBehaviour
    {
        private enum Phase { Idle, Select, Fly, Orbit, Merge, Split }

        [Header("연결")]
        [Tooltip("단서 정보와 조합 대화를 맡는 디렉터")]
        [SerializeField] private EyeMazeDirector _director;
        [Tooltip("두 번째 단서를 고르라는 안내. 고르는 동안만 보인다")]
        [SerializeField] private GameObject _prompt;
        [Tooltip("처음 고른 구슬. 피벗을 가운데에 둔다")]
        [SerializeField] private KeyGraphic _keyA;
        [Tooltip("두 번째로 고른 구슬. 피벗을 가운데에 둔다")]
        [SerializeField] private KeyGraphic _keyB;

        [Header("자리")]
        [Tooltip("화면 가운데에서 구슬들이 도는 중심까지의 거리(캔버스 단위)")]
        [SerializeField] private Vector2 _centerOffset = new Vector2(0f, 60f);
        [Tooltip("두 번째 단서를 고르는 동안 든 구슬을 도는 중심보다 올리는 높이(캔버스 단위)")]
        [SerializeField] private float _selectLift;
        [Tooltip("두 구슬이 도는 반지름(캔버스 단위)")]
        [SerializeField] private float _orbitRadius = 130f;
        [Tooltip("문 화면 구슬 줄에서 날아올 때의 처음 크기 배율")]
        [SerializeField] private float _startScale = 0.35f;
        [Tooltip("추리 대화 동안 두 구슬이 서서히 다가가 머무는 반지름(캔버스 단위)")]
        [SerializeField] private float _hesitateRadius = 75f;
        [Tooltip("추리 대화 동안 두 구슬이 서로 끌리듯 안쪽으로 맥동하는 폭(캔버스 단위)")]
        [SerializeField] private float _hesitatePulse = 12f;
        [Tooltip("틀렸을 때 튕겨 나가는 끝 반지름 (도는 반지름 배율)")]
        [SerializeField] private float _bounceScale = 3f;

        [Header("부딪힘")]
        [Tooltip("두 구슬이 맞닿을 때 반지름 방향으로 눌리는 정도 (0~1)")]
        [SerializeField, Range(0f, 0.6f)] private float _squash = 0.3f;
        [Tooltip("틀렸을 때 맞닿는 순간 구슬이 떨리는 최대 거리(캔버스 단위)")]
        [SerializeField] private float _impactShake = 10f;
        [Tooltip("맞닿거나 합쳐질 때 구슬이 흰색 쪽으로 빛나는 정도 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _flash = 0.7f;

        [Header("시간")]
        [SerializeField] private float _flySeconds = 0.35f;
        [Tooltip("도는 빠르기(초당 도)")]
        [SerializeField] private float _orbitDegreesPerSecond = 70f;
        [Tooltip("추리 대화가 시작된 뒤 머무는 반지름까지 다가가는 시간(초)")]
        [SerializeField] private float _hesitateSeconds = 2.5f;
        [Tooltip("답이 정해지면 두 구슬이 가운데로 달려들어 맞닿기까지의 시간(초)")]
        [SerializeField] private float _rushSeconds = 0.35f;
        [Tooltip("맞는 답일 때 맞닿은 두 구슬이 빨리 돌며 하나로 녹아드는 시간(초)")]
        [SerializeField] private float _mergeSeconds = 0.5f;
        [Tooltip("틀렸을 때 맞닿은 채 멈칫하는 시간(초)")]
        [SerializeField] private float _impactSeconds = 0.12f;
        [Tooltip("합쳐진 구슬을 보여 주는 시간(초)")]
        [SerializeField] private float _resultSeconds = 0.9f;
        [Tooltip("틀리거나 이어지지 않을 때 튕겨 나가 사라지는 시간(초)")]
        [SerializeField] private float _splitSeconds = 0.55f;
        [Tooltip("이어지지 않는 두 단서를 골랐을 때 갈라지기 전까지 도는 시간(초)")]
        [SerializeField] private float _noMatchSeconds = 1f;

        [Header("결론 문장")]
        [Tooltip("빨간 문을 여는 구슬이 합쳐졌을 때 그 아래 새길 결론 문장. 비우면 새기지 않고 바로 닫는다")]
        [SerializeField] private TMP_Text _conclusionLabel;
        [Tooltip("결론 문장을 한 글자 새기는 시간(초)")]
        [SerializeField] private float _secondsPerChar = 0.06f;
        [Tooltip("다 새긴 결론 문장이 머무는 시간(초)")]
        [SerializeField] private float _conclusionHoldSeconds = 1.6f;
        [Tooltip("결론 문장이 흐려지며 사라지는 시간(초)")]
        [SerializeField] private float _conclusionFadeSeconds = 0.4f;

        private Phase _phase;
        private string _first;
        private float _angle;
        private float _radius;
        private float _speedScale = 1f;
        private float _savedTimeScale = 1f;
        // 조합 화면을 연 때의 디렉터 다시 시작 횟수. 바뀌면 상담을 처음부터 다시 한 것이다.
        private int _resetCount;
        private float _orbitTime;
        private float _shake;
        private float _squashNow;
        // 합칠 때 갈라진 면이 맞물리도록 두 조각을 서로 반대로 돌리는 각도(도)
        private float _fitTurn;
        private Color _colorA;
        private Color _colorB;

        /// <summary>조합 화면이 열려 있는지</summary>
        public bool IsOpen => _phase != Phase.Idle;
        /// <summary>두 번째 단서를 고르는 중인지</summary>
        public bool IsSelecting => _phase == Phase.Select;

        void Update()
        {
            if (!Application.isPlaying || _phase == Phase.Idle) return;
            // 상담을 처음부터 다시 하면 조합 화면을 닫고 게임 시간을 되돌림
            if (_director.ResetCount != _resetCount)
            {
                End();
                return;
            }
            Keyboard kb = Keyboard.current;
            if (_phase == Phase.Select && kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                EscapeKey.MarkUsed();
                End();
                return;
            }
            if (_phase != Phase.Orbit && _phase != Phase.Merge && _phase != Phase.Split) return;
            // 대화 기록 창이 열려 있으면 조합 연출 시간을 멈춤
            if (_phase == Phase.Orbit) TickHesitate(FrameTime());
            _angle += _orbitDegreesPerSecond * _speedScale * FrameTime();
            // 맞물리게 돌리는 각도를 두 조각에 반대로 줌
            PlaceOnOrbit(_keyA, _angle + 180f, _radius, -_fitTurn);
            PlaceOnOrbit(_keyB, _angle, _radius, _fitTurn);
        }

        /// <summary>
        /// 추리 대화 동안 두 구슬이 서서히 다가가며 조금씩 빨리 돌고, 서로 끌리듯 안쪽으로 맥동하게 한다.
        /// dt와 _orbitTime, 머무는 반지름 설정을 사용하며, _orbitTime, _radius, _speedScale을 바꾼다.
        /// </summary>
        private void TickHesitate(float dt)
        {
            _orbitTime += dt;
            float k = Mathf.SmoothStep(0f, 1f, _orbitTime / _hesitateSeconds);
            float pulse = (0.5f - 0.5f * Mathf.Cos(_orbitTime * Mathf.PI * 3f)) * _hesitatePulse * k;
            _radius = Mathf.Lerp(_orbitRadius, _hesitateRadius, k) - pulse;
            _speedScale = Mathf.Lerp(1f, 1.8f, k);
        }

        /// <summary>
        /// 조합 화면을 열고 처음 고른 구슬을 문 화면 구슬 자리에서 화면 가운데로 크게 띄운다. 게임 시간을 멈춘다.
        /// flag(처음 고른 단서)와 from(단서 줄의 구슬 자리)을 사용하며, 화면 표시, 단계, 게임 시간, 디렉터의 조합 상태를 바꾼다.
        /// </summary>
        public void Begin(string flag, RectTransform from)
        {
            if (IsOpen) return;
            _first = flag;
            _savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            // 다시 시작을 알아채도록 지금 횟수를 기억함
            _resetCount = _director.ResetCount;
            // 조합 화면이 열리는 순간 창 소리를 낸다.
            GameSound.Play(SoundCue.PanelOpen);
            gameObject.SetActive(true);
            _director.Combine.BeginCombine(flag);
            _director.Combine.CombineFinished += OnCombineFinished;
            _prompt.SetActive(true);
            _keyB.gameObject.SetActive(false);
            if (_conclusionLabel != null) _conclusionLabel.gameObject.SetActive(false);
            SetupKey(_keyA, flag, from);
            _phase = Phase.Select;
            StartCoroutine(Fly(_keyA, CenterWorld(Vector2.up * _selectLift), 0f));
        }

        /// <summary>
        /// 두 번째 단서를 골라 두 구슬을 가운데로 모아 돌린다. 조합 장면이 있으면 추리 대화가 시작되고, 없으면 이어지지 않는다고 알린 뒤 갈라진다.
        /// flag(두 번째 단서)와 from(단서 줄의 구슬 자리)을 사용하며, 화면 표시, 단계, 디렉터의 조합 대화 상태를 바꾼다.
        /// </summary>
        public void PickSecond(string flag, RectTransform from)
        {
            if (_phase != Phase.Select || flag == _first) return;
            _prompt.SetActive(false);
            SetupKey(_keyB, flag, from);
            bool talk = _director.Combine.StartCombineTalk(_first, flag);
            if (!talk) _director.Messages.Show(Strings.Get("msg.combine_no_match"));
            StartCoroutine(GatherAndOrbit(talk));
        }

        /// <summary>
        /// 구슬을 단서의 모양과 색으로 맞추고 출발 자리에 작게 놓는다.
        /// key, flag, from을 사용하며, 구슬의 모양, 깨짐, 색, 자리, 크기, 회전, 표시를 바꾼다.
        /// </summary>
        private void SetupKey(KeyGraphic key, string flag, RectTransform from)
        {
            key.Seed = KeyGraphic.SeedOf(flag);
            key.Broken = _director.Inventory.NeedsCombining(flag);
            // 조각 크기 넘기기
            key.Portion = _director.Inventory.CluePortion(flag);
            key.color = _director.Inventory.ClueColor(flag);
            key.rectTransform.position = from.position;
            key.rectTransform.localRotation = Quaternion.identity;
            key.rectTransform.localScale = Vector3.one * _startScale;
            key.gameObject.SetActive(true);
        }

        /// <summary>
        /// 구슬을 target 자리로 날리며 원래 크기로 키우고 rotation 각도로 돌린다.
        /// key, target(월드 자리), rotation을 사용하며, 구슬의 자리, 크기, 회전을 바꾼다.
        /// </summary>
        private IEnumerator Fly(KeyGraphic key, Vector3 target, float rotation)
        {
            RectTransform rt = key.rectTransform;
            Vector3 from = rt.position;
            float fromScale = rt.localScale.x;
            Quaternion fromRot = rt.localRotation;
            Quaternion toRot = Quaternion.Euler(0f, 0f, rotation);
            for (float t = 0f; t < _flySeconds; t += FrameTime())
            {
                float k = Mathf.SmoothStep(0f, 1f, t / _flySeconds);
                rt.position = Vector3.Lerp(from, target, k);
                rt.localScale = Vector3.one * Mathf.Lerp(fromScale, 1f, k);
                rt.localRotation = Quaternion.Slerp(fromRot, toRot, k);
                yield return null;
            }
            rt.position = target;
            rt.localScale = Vector3.one;
            rt.localRotation = toRot;
        }

        /// <summary>
        /// 처음 구슬은 왼쪽, 두 번째 구슬은 오른쪽으로 서로 마주 보게 모은 뒤 돌기 시작한다. 이어지지 않는 짝이면 잠시 돌다 갈라진다.
        /// talk(추리 대화가 시작됐는지)를 사용하며, 단계, 회전 각도, 반지름을 바꾼다.
        /// </summary>
        private IEnumerator GatherAndOrbit(bool talk)
        {
            _phase = Phase.Fly;
            _angle = 0f;
            _radius = _orbitRadius;
            _speedScale = 1f;
            _orbitTime = 0f;
            _shake = 0f;
            _squashNow = 0f;
            // 맞물림 각도 초기화
            _fitTurn = 0f;
            _colorA = _keyA.color;
            _colorB = _keyB.color;
            StartCoroutine(Fly(_keyA, CenterWorld(Vector2.left * _orbitRadius), 0f));
            yield return Fly(_keyB, CenterWorld(Vector2.right * _orbitRadius), 180f);
            _phase = Phase.Orbit;
            if (talk) yield break;
            // 대화 기록 창이 열려 있으면 기다리는 시간도 멈춤
            for (float t = 0f; t < _noMatchSeconds; t += FrameTime()) yield return null;
            yield return Split();
        }

        /// <summary>
        /// 조합 대화가 끝나면 맞은 경우 합치고, 틀렸거나 그만둔 경우 갈라진다.
        /// made(만든 구슬 플래그, 없으면 null)를 사용하며, 연출 단계를 바꾼다.
        /// </summary>
        private void OnCombineFinished(string made)
        {
            if (_phase == Phase.Idle) return;
            StopAllCoroutines();
            StartCoroutine(made != null ? Merge(made) : Split());
        }

        /// <summary>
        /// 두 구슬이 가운데로 달려들어 맞닿을 때까지 반지름을 줄이고 점점 빨리 돌린다. 맞닿기 직전에 빛나며 눌린다.
        /// _rushSeconds와 구슬 크기를 사용하며, _radius, _speedScale, _squashNow, 구슬 색과 크기를 바꾼다.
        /// </summary>
        private IEnumerator Rush()
        {
            float from = _radius;
            float contact = ContactRadius();
            float fromSpeed = _speedScale;
            for (float t = 0f; t < _rushSeconds; t += FrameTime())
            {
                float k = t / _rushSeconds;
                // 점점 빨라지며 달려든다.
                _radius = Mathf.Lerp(from, contact, k * k);
                _speedScale = Mathf.Lerp(fromSpeed, 5f, k);
                _squashNow = Mathf.Lerp(0f, _squash * 0.5f, k * k);
                SetGlow(_flash * 0.5f * k * k);
                ApplyScale(1f);
                yield return null;
            }
            _radius = contact;
        }

        /// <summary>
        /// 두 구슬이 달려들어 맞닿은 뒤 빨리 돌며 하나로 녹아들고, 합쳐진 구슬이 빛나며 부풀었다가 제 크기로 돌아온 뒤 화면을 닫는다.
        /// made를 사용하며, 구슬의 자리, 모양, 색, 크기와 단계를 바꾼다.
        /// </summary>
        private IEnumerator Merge(string made)
        {
            _phase = Phase.Merge;
            // 두 구슬이 모여들기 시작하면 모여드는 소리를 낸다.
            GameSound.Play(SoundCue.OrbRiseShort);
            yield return Rush();
            float contact = _radius;
            // 두 조각 크기의 합이 온전한 구슬보다 작으면 빈자리 절반씩 서로 반대로 돌려 한쪽 면이 맞물리게 함
            float portionSum = (_keyA.Broken ? _keyA.Portion : 1f) + (_keyB.Broken ? _keyB.Portion : 1f);
            float fitHalf = Mathf.Max(0f, 90f * (1f - portionSum));
            for (float t = 0f; t < _mergeSeconds; t += FrameTime())
            {
                float k = t / _mergeSeconds;
                _speedScale = Mathf.Lerp(5f, 12f, k);
                _radius = Mathf.Lerp(contact, 0f, Mathf.SmoothStep(0f, 1f, k));
                _fitTurn = fitHalf * Mathf.SmoothStep(0f, 1f, k);
                // 맞닿은 두 구슬이 서로에게 스며들 듯 작아지고 더 밝아진다.
                _squashNow = Mathf.Lerp(_squash * 0.5f, 0f, k);
                SetGlow(Mathf.Lerp(_flash * 0.5f, _flash, k));
                ApplyScale(Mathf.Lerp(1f, 0.7f, k));
                yield return null;
            }
            // 가운데에서 맞물린 마지막 자세를 한 프레임 보인 뒤 결과 구슬로 바꿈
            _radius = 0f;
            _fitTurn = fitHalf;
            _squashNow = 0f;
            SetGlow(_flash);
            ApplyScale(0.7f);
            yield return null;
            _phase = Phase.Fly;
            // 합쳐진 구슬이 나타나는 순간 합쳐지는 소리를 낸다.
            GameSound.Play(SoundCue.OrbMerge);
            _keyB.gameObject.SetActive(false);
            _keyA.Seed = KeyGraphic.SeedOf(made);
            _keyA.Broken = _director.Inventory.NeedsCombining(made);
            // 합쳐진 구슬의 조각 크기 넘기기
            _keyA.Portion = _director.Inventory.CluePortion(made);
            Color madeColor = _director.Inventory.ClueColor(made);
            RectTransform rt = _keyA.rectTransform;
            rt.position = CenterWorld(Vector2.zero);
            rt.localRotation = Quaternion.identity;
            for (float t = 0f; t < _resultSeconds; t += FrameTime())
            {
                float k = Mathf.Clamp01(t / (_resultSeconds * 0.5f));
                // 합쳐진 구슬이 흰 빛에서 제 색으로 돌아오며 한 번 크게 부풀었다가 제 크기로 돌아온다.
                _keyA.color = Color.Lerp(Color.Lerp(madeColor, Color.white, _flash), madeColor, k);
                rt.localScale = Vector3.one * (Mathf.Lerp(0.7f, 1f, k) + 0.5f * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }
            _keyA.color = madeColor;
            rt.localScale = Vector3.one;
            // 빨간 문을 여는 구슬이면 닫기 전에 결론 문장을 새김
            if (_conclusionLabel != null && _director.Gates.OpensAbyssGate(made))
                yield return StampConclusion(_director.Inventory.MadeText(made) ?? "");
            End();
        }

        /// <summary>
        /// 합쳐진 구슬 아래 결론 문장을 한 글자씩 새기고, 잠깐 머문 뒤 흐려지게 한다. 새기는 중 Space를 누르면 다 새기고, 머무는 중 누르면 바로 흐려진다.
        /// text(결론 문장)와 글자 시간, 머무는 시간, 흐려지는 시간을 사용하며, 결론 문장 칸의 글, 색, 표시를 바꾼다.
        /// </summary>
        private IEnumerator StampConclusion(string text)
        {
            Color baseColor = _conclusionLabel.color;
            baseColor.a = 1f;
            _conclusionLabel.color = baseColor;
            _conclusionLabel.gameObject.SetActive(true);
            float typeSeconds = text.Length * _secondsPerChar;
            float t = 0f;
            // 한 글자씩 새기고, Space를 누르면 남은 글자를 한 번에 새김
            while (t < typeSeconds)
            {
                yield return null;
                t += FrameTime();
                if (SpacePressed()) t = typeSeconds;
                int shown = _secondsPerChar > 0f ? Mathf.Min(text.Length, Mathf.FloorToInt(t / _secondsPerChar)) : text.Length;
                SetConclusionText(text, shown);
            }
            SetConclusionText(text, text.Length);
            for (t = 0f; t < _conclusionHoldSeconds; t += FrameTime())
            {
                yield return null;
                if (SpacePressed()) break;
            }
            for (t = 0f; t < _conclusionFadeSeconds; t += FrameTime())
            {
                Color c = baseColor;
                c.a = 1f - t / _conclusionFadeSeconds;
                _conclusionLabel.color = c;
                yield return null;
            }
            _conclusionLabel.gameObject.SetActive(false);
        }

        /// <summary>
        /// 결론 문장을 앞에서부터 shown 글자만 보이게 한다. 나머지 글자는 투명하게 남겨 줄 배치가 흔들리지 않게 한다.
        /// text와 shown을 사용하며, 결론 문장 칸의 글을 바꾼다.
        /// </summary>
        private void SetConclusionText(string text, int shown)
        {
            string s = shown >= text.Length ? text : text.Substring(0, shown) + "<color=#00000000>" + text.Substring(shown) + "</color>";
            if (_conclusionLabel.text != s) _conclusionLabel.text = s;
        }

        /// <summary>
        /// 이번 프레임에 Space를 눌렀는지 본다. 대화 기록 창이 열려 있으면 누르지 않은 것으로 본다.
        /// Keyboard.current와 대화 기록 창 상태를 사용하며, 눌렀으면 true를 반환한다.
        /// </summary>
        private static bool SpacePressed()
        {
            return !ModalInput.IsOpen(Modal.DialogueLog | Modal.Settings) && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        }

        /// <summary>
        /// 두 구슬이 달려들어 맞닿았다가 멈칫하며 떨고, 반대 방향으로 돌며 바깥으로 튕겨 나가 작아진 뒤 화면을 닫는다.
        /// 입력값은 없으며, 반지름, 회전 빠르기, 떨림, 구슬 색과 크기, 단계를 바꾼다.
        /// </summary>
        private IEnumerator Split()
        {
            _phase = Phase.Split;
            yield return Rush();
            // 두 구슬이 맞닿은 순간 쇠붙이 울림을 낸다.
            GameSound.Play(SoundCue.OrbWrong);
            // 맞닿은 순간 멈추고 크게 눌리며 떤다.
            _speedScale = 0f;
            for (float t = 0f; t < _impactSeconds; t += FrameTime())
            {
                float k = t / _impactSeconds;
                _squashNow = Mathf.Lerp(_squash, _squash * 0.5f, k);
                _shake = _impactShake;
                SetGlow(_flash * (1f - k * 0.5f));
                ApplyScale(1f);
                yield return null;
            }
            // 멈칫한 뒤 튕겨 나가기 시작하면 튀는 소리를 낸다.
            GameSound.Play(SoundCue.OrbBounce);
            float contact = _radius;
            float to = _orbitRadius * _bounceScale;
            for (float t = 0f; t < _splitSeconds; t += FrameTime())
            {
                float k = t / _splitSeconds;
                float ease = 1f - Mathf.Pow(1f - k, 3f);
                // 세게 밀려났다가 점점 느려지고, 뒤로 갈수록 작아지며 사라진다.
                _radius = Mathf.Lerp(contact, to, ease);
                _speedScale = Mathf.Lerp(-4f, 0f, k);
                _shake = _impactShake * (1f - k) * (1f - k);
                _squashNow = Mathf.Lerp(-_squash * 0.5f, 0f, Mathf.Min(1f, k * 3f));
                SetGlow(_flash * 0.5f * (1f - k));
                ApplyScale(Mathf.Lerp(1f, 0f, Mathf.SmoothStep(0.3f, 1f, k)));
                yield return null;
            }
            End();
        }

        /// <summary>
        /// 두 구슬이 맞닿을 때의 도는 반지름을 구한다. 구슬 그림은 짧은 변을 지름으로 그리므로 그 절반이다.
        /// _keyA의 크기를 사용하며, 반지름(캔버스 단위)을 반환한다.
        /// </summary>
        private float ContactRadius()
        {
            Rect r = _keyA.rectTransform.rect;
            return Mathf.Min(r.width, r.height) * 0.5f;
        }

        /// <summary>
        /// 두 구슬의 색을 처음 색에서 흰색 쪽으로 amount만큼 밝힌다.
        /// amount와 _colorA, _colorB를 사용하며, 두 구슬의 색을 바꾼다.
        /// </summary>
        private void SetGlow(float amount)
        {
            _keyA.color = Color.Lerp(_colorA, Color.white, amount);
            _keyB.color = Color.Lerp(_colorB, Color.white, amount);
        }

        /// <summary>
        /// 두 구슬의 크기를 size로 하고, 반지름 방향으로 _squashNow만큼 눌린 모양으로 만든다. 음수면 반지름 방향으로 늘어난다.
        /// size와 _squashNow를 사용하며, 두 구슬의 크기를 바꾼다.
        /// </summary>
        private void ApplyScale(float size)
        {
            // 구슬은 로컬 x축이 도는 중심을 향하므로 x를 줄이면 반지름 방향으로 눌린다.
            Vector3 scale = new Vector3(size * (1f - _squashNow), size * (1f + _squashNow), 1f);
            _keyA.rectTransform.localScale = scale;
            _keyB.rectTransform.localScale = scale;
        }

        /// <summary>
        /// 조합 연출에 쓰는 이번 프레임 시간을 돌려준다. 대화 기록 창이 열려 있으면 0을 돌려줘 연출을 멈춘다.
        /// Time.unscaledDeltaTime과 ModalInput.IsOpen(Modal.DialogueLog)을 사용하며, 이번 프레임 시간(초)을 반환한다.
        /// </summary>
        private static float FrameTime()
        {
            return ModalInput.IsOpen(Modal.DialogueLog | Modal.Settings) ? 0f : Time.unscaledDeltaTime;
        }

        /// <summary>
        /// 화면을 닫고 게임 시간을 되돌린다.
        /// _savedTimeScale을 사용하며, 단계, 화면 표시, 게임 시간, 디렉터의 조합 상태를 바꾼다.
        /// </summary>
        private void End()
        {
            if (_phase == Phase.Idle) return;
            _phase = Phase.Idle;
            // 조합 화면이 닫히는 순간 창 소리를 낸다.
            GameSound.Play(SoundCue.PanelClose);
            StopAllCoroutines();
            _director.Combine.CombineFinished -= OnCombineFinished;
            _director.Combine.EndCombine();
            Time.timeScale = _savedTimeScale;
            gameObject.SetActive(false);
        }

        /// <summary>
        /// 구슬을 도는 원 위 angle 자리에 놓고, 원의 가운데를 보게 돌린 뒤 turn만큼 더 돌린다. _shake가 있으면 그만큼 흔든다.
        /// key, angle(도), radius, turn(더 돌릴 각도, 도), _shake를 사용하며, 구슬의 자리와 회전을 바꾼다.
        /// </summary>
        private void PlaceOnOrbit(KeyGraphic key, float angle, float radius, float turn)
        {
            float rad = angle * Mathf.Deg2Rad;
            // 부딪힌 순간에는 _shake만큼 무작위로 흔들린다.
            Vector2 jitter = _shake > 0f ? Random.insideUnitCircle * _shake : Vector2.zero;
            key.rectTransform.position = CenterWorld(new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * radius + jitter);
            // 맞물림 각도 turn을 회전에 더함
            key.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle + 180f + turn);
        }

        /// <summary>
        /// 도는 중심에서 offset만큼 떨어진 자리를 월드 자리로 바꾼다.
        /// offset과 _centerOffset, 이 화면의 RectTransform을 사용하며, 월드 자리를 반환한다.
        /// </summary>
        private Vector3 CenterWorld(Vector2 offset) => transform.TransformPoint(_centerOffset + offset);
    }
}
