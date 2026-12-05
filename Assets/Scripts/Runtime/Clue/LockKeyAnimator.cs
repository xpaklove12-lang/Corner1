using System;
using System.Collections;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 단서 칸의 구슬을 의문 문장 창의 구슬 홈에 끼우는 연출. 구슬이 날아가 홈에 들어간 뒤, 맞으면 홈 받침이 벌어지며 열리고 틀리면 튕겨 나오며 홈이 떨린다.
    /// 게임이 멈춰도 실제 시간으로 움직이고, 의문 문장 창이 사라지면 홈을 닫힌 모습으로 되돌린다.
    /// </summary>
    public class LockKeyAnimator : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("의문 문장 창의 투명도. 다 사라지면 구슬 홈과 구슬을 처음 모습으로 되돌린다")]
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private LockGraphic _lock;
        [Tooltip("구슬 홈을 떨게 하고 홈 자리를 재는 RectTransform")]
        [SerializeField] private RectTransform _lockRect;
        [Tooltip("날아가 끼워지는 구슬. 피벗과 관계없이 구슬 가운데가 홈에 맞춰진다. 기본으로 꺼 둔다")]
        [SerializeField] private KeyGraphic _key;
        [Tooltip("틀린 구슬일 때 크게 떨 테두리")]
        [SerializeField] private TremblingFrame _frame;

        [Header("시간")]
        [SerializeField] private float _flySeconds = 0.35f;
        [SerializeField] private float _insertSeconds = 0.15f;
        [SerializeField] private float _openSeconds = 0.25f;
        [Tooltip("구슬 홈이 열린 뒤 대화로 넘어가기 전까지 머무는 시간(초)")]
        [SerializeField] private float _holdSeconds = 0.35f;
        [Tooltip("틀린 구슬이 튕겨 나오고 구슬 홈이 떠는 시간(초)")]
        [SerializeField] private float _rejectSeconds = 0.4f;

        [Header("자리와 떨림")]
        [Tooltip("구슬 홈 가운데에서 구슬 가운데가 들어가는 자리까지의 거리(홈 로컬 단위)")]
        [SerializeField] private Vector2 _keyholeOffset = Vector2.zero;
        [Tooltip("홈에 들어가기 직전, 구슬 가운데가 머무는 왼쪽 거리(홈 로컬 단위)")]
        [SerializeField] private float _approachDistance = 36f;
        [Tooltip("틀린 구슬일 때 구슬 홈이 흔들리는 최대 거리(캔버스 단위)")]
        [SerializeField] private float _shakeDistance = 6f;
        [Tooltip("틀린 구슬일 때 테두리가 흔들리는 최대 거리(캔버스 단위)")]
        [SerializeField] private float _frameShakeDistance = 7f;

        private Vector2 _lockBasePos;
        private Coroutine _running;

        void Awake()
        {
            _lockBasePos = _lockRect.anchoredPosition;
        }

        void Update()
        {
            if (!Application.isPlaying || _running != null || _group.alpha > 0f) return;
            // 창이 다 사라지면 다음 문을 위해 닫힌 구슬 홈으로 되돌린다.
            _lock.Open = 0f;
            if (_key.gameObject.activeSelf) _key.gameObject.SetActive(false);
        }

        /// <summary>
        /// 구슬을 from 자리에서 구슬 홈으로 날려 끼운다. 맞으면 받침이 벌어진 뒤 done을 부르고, 틀리면 튕겨 나오며 홈과 테두리가 떤다.
        /// flag(구슬 속 무늬), color, from(출발 자리), right, done을 사용하며, 구슬과 구슬 홈의 모습을 바꾼다.
        /// </summary>
        public void Play(string flag, Color color, RectTransform from, bool right, Action done)
        {
            if (_running != null) StopCoroutine(_running);
            // 단서 칸 줄의 구슬과 같은 모양이 되도록 출발 구슬의 깨짐을 따른다.
            _key.Broken = from.TryGetComponent(out KeyGraphic fromKey) && fromKey.Broken;
            // 출발 구슬의 조각 크기도 따름
            if (_key.Broken) _key.Portion = fromKey.Portion;
            _running = StartCoroutine(Run(flag, color, from.position, right, done));
        }

        /// <summary>
        /// 날아가기, 끼우기, 열리기 또는 튕기기를 차례로 진행한다.
        /// flag, color, start(출발 월드 자리), right, done을 사용하며, 구슬의 자리와 표시, 구슬 홈의 열림과 자리를 바꾼다.
        /// </summary>
        private IEnumerator Run(string flag, Color color, Vector3 start, bool right, Action done)
        {
            _lock.Open = 0f;
            _lockRect.anchoredPosition = _lockBasePos;
            _key.Seed = KeyGraphic.SeedOf(flag);
            _key.color = color;
            _key.gameObject.SetActive(true);
            RectTransform key = _key.rectTransform;
            // 피벗이 구슬 가운데가 아니어도 구슬 가운데가 홈에 들어가도록 피벗과 가운데의 차이만큼 옮긴다.
            Vector3 pivotFromCenter = key.position - key.TransformPoint(key.rect.center);
            Vector3 hole = _lockRect.TransformPoint(_keyholeOffset) + pivotFromCenter;
            Vector3 near = _lockRect.TransformPoint(_keyholeOffset + Vector2.left * _approachDistance) + pivotFromCenter;

            yield return Move(key, start, near, _flySeconds);
            yield return Move(key, near, hole, _insertSeconds);

            if (right)
            {
                for (float t = 0f; t < _openSeconds; t += Time.unscaledDeltaTime)
                {
                    _lock.Open = Mathf.SmoothStep(0f, 1f, t / _openSeconds);
                    yield return null;
                }
                _lock.Open = 1f;
                yield return new WaitForSecondsRealtime(_holdSeconds);
                _running = null;
                done?.Invoke();
                yield break;
            }

            // 틀린 구슬은 튕겨 나오고 구슬 홈과 테두리가 떤다.
            _frame.Burst(_rejectSeconds, _frameShakeDistance);
            // 틀린 구슬이 튕겨 나오기 시작하면 쇠붙이 울림과 튀는 소리를 낸다.
            GameSound.Play(SoundCue.OrbWrong);
            GameSound.Play(SoundCue.OrbBounce);
            for (float t = 0f; t < _rejectSeconds; t += Time.unscaledDeltaTime)
            {
                float k = t / _rejectSeconds;
                key.position = Vector3.Lerp(hole, near, Mathf.Sin(Mathf.Min(1f, k * 2f) * Mathf.PI * 0.5f));
                _lockRect.anchoredPosition = _lockBasePos + UnityEngine.Random.insideUnitCircle * _shakeDistance * (1f - k);
                yield return null;
            }
            _lockRect.anchoredPosition = _lockBasePos;
            _key.gameObject.SetActive(false);
            _running = null;
            done?.Invoke();
        }

        /// <summary>
        /// target을 from에서 to로 seconds초 동안 부드럽게 옮긴다.
        /// target, from, to, seconds를 사용하며, target의 월드 자리를 바꾼다.
        /// </summary>
        private static IEnumerator Move(RectTransform target, Vector3 from, Vector3 to, float seconds)
        {
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                target.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            target.position = to;
        }
    }
}
