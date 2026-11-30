using System;
using System.Collections;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 단서 칸의 열쇠를 의문 문장 창의 자물쇠에 끼우는 연출. 열쇠가 날아가 열쇠 구멍에 들어간 뒤, 맞으면 자물쇠 고리가 열리고 틀리면 튕겨 나오며 자물쇠가 떨린다.
    /// 게임이 멈춰도 실제 시간으로 움직이고, 의문 문장 창이 사라지면 자물쇠를 닫힌 모습으로 되돌린다.
    /// </summary>
    public class LockKeyAnimator : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("의문 문장 창의 투명도. 다 사라지면 자물쇠와 열쇠를 처음 모습으로 되돌린다")]
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private LockGraphic _lock;
        [Tooltip("자물쇠를 떨게 하고 열쇠 구멍 자리를 재는 RectTransform")]
        [SerializeField] private RectTransform _lockRect;
        [Tooltip("날아가 끼워지는 열쇠. 피벗을 열쇠 끝(오른쪽)에 둔다. 기본으로 꺼 둔다")]
        [SerializeField] private KeyGraphic _key;
        [Tooltip("틀린 열쇠일 때 크게 떨 테두리")]
        [SerializeField] private TremblingFrame _frame;

        [Header("시간")]
        [SerializeField] private float _flySeconds = 0.35f;
        [SerializeField] private float _insertSeconds = 0.15f;
        [SerializeField] private float _openSeconds = 0.25f;
        [Tooltip("자물쇠가 열린 뒤 대화로 넘어가기 전까지 머무는 시간(초)")]
        [SerializeField] private float _holdSeconds = 0.35f;
        [Tooltip("틀린 열쇠가 튕겨 나오고 자물쇠가 떠는 시간(초)")]
        [SerializeField] private float _rejectSeconds = 0.4f;

        [Header("자리와 떨림")]
        [Tooltip("자물쇠 가운데에서 열쇠 끝이 들어가는 열쇠 구멍까지의 거리(자물쇠 로컬 단위)")]
        [SerializeField] private Vector2 _keyholeOffset = new Vector2(0f, -8f);
        [Tooltip("열쇠 구멍에 들어가기 직전, 열쇠 끝이 머무는 왼쪽 거리(자물쇠 로컬 단위)")]
        [SerializeField] private float _approachDistance = 36f;
        [Tooltip("틀린 열쇠일 때 자물쇠가 흔들리는 최대 거리(캔버스 단위)")]
        [SerializeField] private float _shakeDistance = 6f;
        [Tooltip("틀린 열쇠일 때 테두리가 흔들리는 최대 거리(캔버스 단위)")]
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
            // 창이 다 사라지면 다음 문을 위해 닫힌 자물쇠로 되돌린다.
            _lock.Open = 0f;
            if (_key.gameObject.activeSelf) _key.gameObject.SetActive(false);
        }

        /// <summary>
        /// 열쇠를 from 자리에서 자물쇠로 날려 끼운다. 맞으면 고리가 열린 뒤 done을 부르고, 틀리면 튕겨 나오며 자물쇠와 테두리가 떤다.
        /// flag(열쇠 모양), color, from(출발 자리), right, done을 사용하며, 열쇠와 자물쇠의 모습을 바꾼다.
        /// </summary>
        public void Play(string flag, Color color, RectTransform from, bool right, Action done)
        {
            if (_running != null) StopCoroutine(_running);
            _running = StartCoroutine(Run(flag, color, from.position, right, done));
        }

        /// <summary>
        /// 날아가기, 끼우기, 열리기 또는 튕기기를 차례로 진행한다.
        /// flag, color, start(출발 월드 자리), right, done을 사용하며, 열쇠의 자리와 표시, 자물쇠의 열림과 자리를 바꾼다.
        /// </summary>
        private IEnumerator Run(string flag, Color color, Vector3 start, bool right, Action done)
        {
            _lock.Open = 0f;
            _lockRect.anchoredPosition = _lockBasePos;
            _key.Seed = KeyGraphic.SeedOf(flag);
            _key.color = color;
            _key.gameObject.SetActive(true);
            RectTransform key = _key.rectTransform;
            Vector3 hole = _lockRect.TransformPoint(_keyholeOffset);
            Vector3 near = _lockRect.TransformPoint(_keyholeOffset + Vector2.left * _approachDistance);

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

            // 틀린 열쇠는 튕겨 나오고 자물쇠와 테두리가 떤다.
            _frame.Burst(_rejectSeconds, _frameShakeDistance);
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
