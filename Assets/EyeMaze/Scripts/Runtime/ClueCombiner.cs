using System.Collections;

using UnityEngine;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>
    /// 열쇠 조합 화면. 처음 고른 열쇠를 화면 가운데에 크게 띄우고, 단서 칸에서 다른 열쇠를 고르면 두 열쇠가 서로 마주 보며 가운데를 돈다.
    /// 추리 대화는 디렉터가 대화 칸으로 진행하고, 맞으면 두 열쇠가 합쳐지고 틀리거나 이어지지 않으면 갈라진다.
    /// 열린 동안 게임 시간을 멈추고, 움직임은 실제 시간으로 진행한다.
    /// </summary>
    public class ClueCombiner : MonoBehaviour
    {
        private enum Phase { Idle, Select, Fly, Orbit, Merge, Split }

        [Header("연결")]
        [Tooltip("단서 정보와 조합 대화를 맡는 디렉터")]
        [SerializeField] private EyeMazeDirector _director;
        [Tooltip("두 번째 단서를 고르는 동안 열어 두고, 조합하는 동안 닫는 단서 칸")]
        [SerializeField] private SidePanel _cluePanel;
        [Tooltip("두 번째 단서를 고르라는 안내. 고르는 동안만 보인다")]
        [SerializeField] private GameObject _prompt;
        [Tooltip("처음 고른 열쇠. 피벗을 가운데에 둔다")]
        [SerializeField] private KeyGraphic _keyA;
        [Tooltip("두 번째로 고른 열쇠. 피벗을 가운데에 둔다")]
        [SerializeField] private KeyGraphic _keyB;

        [Header("자리")]
        [Tooltip("화면 가운데에서 열쇠들이 도는 중심까지의 거리(캔버스 단위)")]
        [SerializeField] private Vector2 _centerOffset = new Vector2(0f, 60f);
        [Tooltip("두 열쇠가 도는 반지름(캔버스 단위)")]
        [SerializeField] private float _orbitRadius = 130f;
        [Tooltip("단서 칸에서 날아올 때의 처음 크기 배율")]
        [SerializeField] private float _startScale = 0.35f;

        [Header("시간")]
        [SerializeField] private float _flySeconds = 0.35f;
        [Tooltip("도는 빠르기(초당 도)")]
        [SerializeField] private float _orbitDegreesPerSecond = 70f;
        [Tooltip("맞는 답일 때 빨리 돌며 가운데로 모이는 시간(초)")]
        [SerializeField] private float _mergeSeconds = 0.7f;
        [Tooltip("합쳐진 열쇠를 보여 주는 시간(초)")]
        [SerializeField] private float _resultSeconds = 0.9f;
        [Tooltip("틀리거나 이어지지 않을 때 갈라지는 시간(초)")]
        [SerializeField] private float _splitSeconds = 0.45f;
        [Tooltip("이어지지 않는 두 단서를 골랐을 때 갈라지기 전까지 도는 시간(초)")]
        [SerializeField] private float _noMatchSeconds = 1f;

        private Phase _phase;
        private string _first;
        private float _angle;
        private float _radius;
        private float _speedScale = 1f;
        private float _savedTimeScale = 1f;

        /// <summary>조합 화면이 열려 있는지</summary>
        public bool IsOpen => _phase != Phase.Idle;
        /// <summary>두 번째 단서를 고르는 중인지</summary>
        public bool IsSelecting => _phase == Phase.Select;

        void Update()
        {
            if (!Application.isPlaying || _phase == Phase.Idle) return;
            Keyboard kb = Keyboard.current;
            if (_phase == Phase.Select && kb != null && kb.escapeKey.wasPressedThisFrame)
            {
                End(true);
                return;
            }
            if (_phase != Phase.Orbit && _phase != Phase.Merge && _phase != Phase.Split) return;
            _angle += _orbitDegreesPerSecond * _speedScale * Time.unscaledDeltaTime;
            PlaceOnOrbit(_keyA, _angle + 180f, _radius);
            PlaceOnOrbit(_keyB, _angle, _radius);
        }

        /// <summary>
        /// 조합 화면을 열고 처음 고른 열쇠를 단서 칸 자리에서 화면 가운데로 크게 띄운다. 게임 시간을 멈춘다.
        /// flag(처음 고른 단서)와 from(단서 줄의 열쇠 자리)을 사용하며, 화면 표시, 단계, 게임 시간, 디렉터의 조합 상태를 바꾼다.
        /// </summary>
        public void Begin(string flag, RectTransform from)
        {
            if (IsOpen) return;
            _first = flag;
            _savedTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            gameObject.SetActive(true);
            _director.BeginCombine(flag);
            _director.CombineFinished += OnCombineFinished;
            _cluePanel.SetShown(true);
            _prompt.SetActive(true);
            _keyB.gameObject.SetActive(false);
            SetupKey(_keyA, flag, from);
            _phase = Phase.Select;
            StartCoroutine(Fly(_keyA, CenterWorld(Vector2.zero), 0f));
        }

        /// <summary>
        /// 두 번째 단서를 골라 두 열쇠를 가운데로 모아 돌린다. 조합 장면이 있으면 추리 대화가 시작되고, 없으면 이어지지 않는다고 알린 뒤 갈라진다.
        /// flag(두 번째 단서)와 from(단서 줄의 열쇠 자리)을 사용하며, 화면 표시, 단계, 디렉터의 조합 대화 상태를 바꾼다.
        /// </summary>
        public void PickSecond(string flag, RectTransform from)
        {
            if (_phase != Phase.Select || flag == _first) return;
            // 두 단서를 고르면 조합하는 동안 단서 칸을 닫는다.
            _cluePanel.SetShown(false);
            _prompt.SetActive(false);
            SetupKey(_keyB, flag, from);
            bool talk = _director.StartCombineTalk(_first, flag);
            if (!talk) _director.Message = Strings.Get("msg.combine_no_match");
            StartCoroutine(GatherAndOrbit(talk));
        }

        /// <summary>
        /// 열쇠를 단서의 모양과 색으로 맞추고 출발 자리에 작게 놓는다.
        /// key, flag, from을 사용하며, 열쇠의 모양, 색, 자리, 크기, 회전, 표시를 바꾼다.
        /// </summary>
        private void SetupKey(KeyGraphic key, string flag, RectTransform from)
        {
            key.Seed = KeyGraphic.SeedOf(flag);
            key.color = _director.ClueColor(flag);
            key.rectTransform.position = from.position;
            key.rectTransform.localRotation = Quaternion.identity;
            key.rectTransform.localScale = Vector3.one * _startScale;
            key.gameObject.SetActive(true);
        }

        /// <summary>
        /// 열쇠를 target 자리로 날리며 원래 크기로 키우고 rotation 각도로 돌린다.
        /// key, target(월드 자리), rotation을 사용하며, 열쇠의 자리, 크기, 회전을 바꾼다.
        /// </summary>
        private IEnumerator Fly(KeyGraphic key, Vector3 target, float rotation)
        {
            RectTransform rt = key.rectTransform;
            Vector3 from = rt.position;
            float fromScale = rt.localScale.x;
            Quaternion fromRot = rt.localRotation;
            Quaternion toRot = Quaternion.Euler(0f, 0f, rotation);
            for (float t = 0f; t < _flySeconds; t += Time.unscaledDeltaTime)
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
        /// 처음 열쇠는 왼쪽, 두 번째 열쇠는 오른쪽으로 열쇠 끝이 서로를 보게 모은 뒤 돌기 시작한다. 이어지지 않는 짝이면 잠시 돌다 갈라진다.
        /// talk(추리 대화가 시작됐는지)를 사용하며, 단계, 회전 각도, 반지름을 바꾼다.
        /// </summary>
        private IEnumerator GatherAndOrbit(bool talk)
        {
            _phase = Phase.Fly;
            _angle = 0f;
            _radius = _orbitRadius;
            _speedScale = 1f;
            StartCoroutine(Fly(_keyA, CenterWorld(Vector2.left * _orbitRadius), 0f));
            yield return Fly(_keyB, CenterWorld(Vector2.right * _orbitRadius), 180f);
            _phase = Phase.Orbit;
            if (talk) yield break;
            yield return new WaitForSecondsRealtime(_noMatchSeconds);
            yield return Split();
        }

        /// <summary>
        /// 조합 대화가 끝나면 맞은 경우 합치고, 틀렸거나 그만둔 경우 갈라진다.
        /// made(만든 열쇠 플래그, 없으면 null)를 사용하며, 연출 단계를 바꾼다.
        /// </summary>
        private void OnCombineFinished(string made)
        {
            if (_phase == Phase.Idle) return;
            StopAllCoroutines();
            StartCoroutine(made != null ? Merge(made) : Split());
        }

        /// <summary>
        /// 두 열쇠가 빨리 돌며 가운데로 모여 하나가 되고, 합쳐진 열쇠를 잠시 보인 뒤 화면을 닫는다.
        /// made를 사용하며, 열쇠의 자리, 모양, 색, 크기와 단계를 바꾼다.
        /// </summary>
        private IEnumerator Merge(string made)
        {
            _phase = Phase.Merge;
            for (float t = 0f; t < _mergeSeconds; t += Time.unscaledDeltaTime)
            {
                float k = t / _mergeSeconds;
                _speedScale = Mathf.Lerp(1f, 8f, k);
                _radius = Mathf.Lerp(_orbitRadius, 0f, k * k);
                yield return null;
            }
            _phase = Phase.Fly;
            _keyB.gameObject.SetActive(false);
            _keyA.Seed = KeyGraphic.SeedOf(made);
            _keyA.color = _director.ClueColor(made);
            RectTransform rt = _keyA.rectTransform;
            rt.position = CenterWorld(Vector2.zero);
            rt.localRotation = Quaternion.identity;
            for (float t = 0f; t < _resultSeconds; t += Time.unscaledDeltaTime)
            {
                // 합쳐진 열쇠가 한 번 크게 부풀었다가 제 크기로 돌아온다.
                rt.localScale = Vector3.one * (1f + 0.35f * Mathf.Sin(Mathf.Clamp01(t / (_resultSeconds * 0.5f)) * Mathf.PI));
                yield return null;
            }
            // 성공하면 단서 칸은 닫힌 채로 두고, 새 열쇠는 단서 칸이 잠깐 나올 때 보인다.
            End(false);
        }

        /// <summary>
        /// 두 열쇠가 바깥으로 튕겨 나가며 작아진 뒤 화면을 닫는다.
        /// 입력값은 없으며, 반지름, 열쇠 크기, 단계를 바꾼다.
        /// </summary>
        private IEnumerator Split()
        {
            _phase = Phase.Split;
            float fromRadius = _radius;
            for (float t = 0f; t < _splitSeconds; t += Time.unscaledDeltaTime)
            {
                float k = t / _splitSeconds;
                _radius = Mathf.Lerp(fromRadius, fromRadius * 3f, k);
                Vector3 scale = Vector3.one * Mathf.Lerp(1f, 0f, k);
                _keyA.rectTransform.localScale = scale;
                _keyB.rectTransform.localScale = scale;
                yield return null;
            }
            // 틀렸거나, 이어지지 않거나, 그만두면 단서 칸을 다시 연다.
            End(true);
        }

        /// <summary>
        /// 화면을 닫고 게임 시간을 되돌린다. showPanel이면 단서 칸을 연다.
        /// showPanel과 _savedTimeScale을 사용하며, 단계, 화면 표시, 단서 칸 표시, 게임 시간, 디렉터의 조합 상태를 바꾼다.
        /// </summary>
        private void End(bool showPanel)
        {
            if (_phase == Phase.Idle) return;
            _phase = Phase.Idle;
            StopAllCoroutines();
            _director.CombineFinished -= OnCombineFinished;
            _director.EndCombine();
            Time.timeScale = _savedTimeScale;
            if (showPanel) _cluePanel.SetShown(true);
            gameObject.SetActive(false);
        }

        /// <summary>
        /// 열쇠를 도는 원 위 angle 자리에 놓고, 열쇠 끝이 원의 가운데를 보게 돌린다.
        /// key, angle(도), radius를 사용하며, 열쇠의 자리와 회전을 바꾼다.
        /// </summary>
        private void PlaceOnOrbit(KeyGraphic key, float angle, float radius)
        {
            float rad = angle * Mathf.Deg2Rad;
            key.rectTransform.position = CenterWorld(new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * radius);
            key.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angle + 180f);
        }

        /// <summary>
        /// 도는 중심에서 offset만큼 떨어진 자리를 월드 자리로 바꾼다.
        /// offset과 _centerOffset, 이 화면의 RectTransform을 사용하며, 월드 자리를 반환한다.
        /// </summary>
        private Vector3 CenterWorld(Vector2 offset) => transform.TransformPoint(_centerOffset + offset);
    }
}
