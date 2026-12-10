using System.Collections;

using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>
    /// 겹 벗기기 화면의 짧은 연출을 맡는다. 눈동자 위로 떠오르는 점수 글, 구슬 위로 떠오르는 구슬별 점수 글, 목표 판 튀기, 눈 속 화면 흔들기다.
    /// 규칙은 모르고, 화면이 알려 줄 때 연출만 재생한다. 연출 중에도 입력을 막지 않는다.
    /// </summary>
    public class OrbPeelFx : MonoBehaviour
    {
        // 떠오르는 글이 처음 팝으로 커지는 데 쓰는 연출 시간의 몫
        private const float FLOAT_POP_SHARE = 0.25f;

        [Header("떠오르는 점수")]
        [Tooltip("제출한 점수를 보이는 글. 처음에는 꺼 둔다")]
        [SerializeField] private TMP_Text _floatLabel;
        [Tooltip("글이 떠올라 사라지는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _floatSeconds = 0.9f;
        [Tooltip("글이 위로 떠오르는 거리(캔버스 단위)")]
        [SerializeField] private float _floatRise = 90f;
        [Tooltip("글이 처음 팝으로 커지는 배율")]
        [SerializeField, Min(1f)] private float _floatPopScale = 1.5f;

        [Header("구슬별 점수")]
        [Tooltip("구슬 위에 떠오르는 점수 글들. 구슬 칸과 같은 부모 안에 두고 처음에는 꺼 둔다. 돌려 가며 쓴다")]
        [SerializeField] private TMP_Text[] _gainLabels = new TMP_Text[0];
        [Tooltip("구슬 위에 뜬 점수 글이 남은 점수 판로 날아가는 데 걸리는 시간(초). 처음 조금은 구슬 위에 머문다")]
        [SerializeField, Min(0.1f)] private float _flySeconds = 0.5f;
        [Tooltip("날아가기 전에 구슬 위에 머무는 시간의 몫(0~1)")]
        [SerializeField, Range(0f, 0.9f)] private float _flyHold = 0.35f;
        [Tooltip("점수 글이 구슬 위로 뜨는 높이(캔버스 단위)")]
        [SerializeField] private float _gainRise = 45f;
        [Tooltip("보너스와 배수 글이 남은 점수 판 위에 떠 있다 사라지는 시간(초)")]
        [SerializeField, Min(0.1f)] private float _popSeconds = 0.8f;
        [Tooltip("글이 처음 팝으로 커지는 배율")]
        [SerializeField, Min(1f)] private float _gainPopScale = 1.6f;
        [Tooltip("구슬과 보너스 글 색")]
        [SerializeField] private Color _gainColor = new Color(1f, 0.93f, 0.55f, 1f);
        [Tooltip("배수 글 색")]
        [SerializeField] private Color _multiplyColor = new Color(1f, 0.55f, 0.45f, 1f);
        [Tooltip("배수 글 크기 배율")]
        [SerializeField, Min(1f)] private float _multiplyScale = 1.4f;

        [Header("목표 판")]
        [Tooltip("목표를 처음 넘길 때 판이 커지는 배율")]
        [SerializeField, Min(1f)] private float _plateScale = 1.3f;
        [SerializeField, Min(0.05f)] private float _plateSeconds = 0.4f;

        [Header("흔들기")]
        [Tooltip("겹이 부서질 때 흔들리는 화면(눈 속 화면 묶음)")]
        [SerializeField] private RectTransform _shakeTarget;
        [SerializeField, Min(0.05f)] private float _shakeSeconds = 0.25f;
        [Tooltip("흔들리는 세기(캔버스 단위)")]
        [SerializeField, Min(0f)] private float _shakeAmount = 10f;

        private Vector2 _shakeBase;
        private Coroutine _floating;
        private Coroutine[] _gaining;
        private int _gainNext;
        private Coroutine _shaking;

        void Awake()
        {
            _shakeBase = _shakeTarget.anchoredPosition;
            _gaining = new Coroutine[_gainLabels.Length];
        }

        /// <summary>
        /// 점수 글을 눈동자 위에서 팝으로 커졌다가 위로 떠오르며 사라지게 한다. 앞의 연출이 남아 있으면 끊고 다시 시작한다.
        /// score와 떠오르기 설정을 사용하며, 떠오르는 글의 켜짐, 글, 자리, 크기, 투명도를 바꾼다.
        /// </summary>
        public void FloatScore(int score)
        {
            if (_floating != null) StopCoroutine(_floating);
            _floating = StartCoroutine(FloatRoutine(score));
        }

        /// <summary>구슬 위의 점수 글이 목적지에 닿기까지 걸리는 시간(초)</summary>
        public float FlySeconds => _flySeconds;

        /// <summary>
        /// 구슬 위에 점수 글을 띄웠다가 목적지(남은 점수 판) 쪽으로 날려 보낸다. 닿으면 사라진다. 준비한 글을 돌려 가며 쓴다.
        /// from(구슬의 월드 위치), to(목적지의 월드 위치), text(예: "+10.5")와 날아가기 설정을 사용하며, 점수 글의 켜짐, 글, 자리, 크기, 투명도를 바꾼다.
        /// </summary>
        public void FlyGain(Vector3 from, Vector3 to, string text)
        {
            if (_gainLabels.Length == 0) return;
            int index = NextLabel();
            _gaining[index] = StartCoroutine(FlyRoutine(_gainLabels[index], from, to, text));
        }

        /// <summary>
        /// 목적지 위에 보너스("+10")나 배수("×1.45") 글을 크게 띄웠다가 사라지게 한다.
        /// at(띄울 월드 위치), text, multiply(배수 글이면 true)와 날아가기 설정을 사용하며, 점수 글의 켜짐, 글, 자리, 크기, 색을 바꾼다.
        /// </summary>
        public void PopGain(Vector3 at, string text, bool multiply)
        {
            if (_gainLabels.Length == 0) return;
            int index = NextLabel();
            _gaining[index] = StartCoroutine(PopRoutine(_gainLabels[index], at, text, multiply));
        }

        /// <summary>
        /// 다음에 쓸 점수 글 번호를 고르고, 그 글이 쓰이던 중이면 멈춘다. 준비한 글이 있을 때만 부른다.
        /// 입력값은 없으며, 고른 번호를 반환하고 다음 번호를 바꾼다.
        /// </summary>
        private int NextLabel()
        {
            int index = _gainNext;
            _gainNext = (_gainNext + 1) % _gainLabels.Length;
            if (_gaining[index] != null) StopCoroutine(_gaining[index]);
            return index;
        }

        /// <summary>
        /// 판 하나를 한 번 크게 튀었다 돌아오게 한다.
        /// plate(튀게 할 판)와 목표 판 설정을 사용하며, plate의 크기를 바꾸고 끝나면 원래 크기로 돌린다.
        /// </summary>
        public void PulsePlate(RectTransform plate) => StartCoroutine(PlateRoutine(plate));

        /// <summary>
        /// 눈 속 화면을 짧게 흔든다. 앞의 흔들기가 남아 있으면 끊고 원래 자리에서 다시 시작한다.
        /// 흔들기 설정을 사용하며, 눈 속 화면 묶음의 자리를 바꾸고 끝나면 원래 자리로 돌린다.
        /// </summary>
        public void Shake()
        {
            if (_shaking != null) StopCoroutine(_shaking);
            _shaking = StartCoroutine(ShakeRoutine());
        }

        /// <summary>
        /// 점수 글을 시간에 따라 움직이는 코루틴이다.
        /// score와 떠오르기 설정을 사용하며, 끝나면 글을 끈다.
        /// </summary>
        private IEnumerator FloatRoutine(int score)
        {
            _floatLabel.text = "+" + score;
            _floatLabel.gameObject.SetActive(true);
            RectTransform rect = _floatLabel.rectTransform;
            Vector2 start = rect.anchoredPosition;
            for (float t = 0f; t < _floatSeconds; t += Time.unscaledDeltaTime)
            {
                float p = t / _floatSeconds;
                float pop = p < FLOAT_POP_SHARE ? Mathf.Lerp(_floatPopScale, 1f, p / FLOAT_POP_SHARE) : 1f;
                rect.localScale = Vector3.one * pop;
                rect.anchoredPosition = start + Vector2.up * (_floatRise * Mathf.SmoothStep(0f, 1f, p));
                Color color = _floatLabel.color;
                color.a = p < 0.5f ? 1f : 1f - (p - 0.5f) / 0.5f;
                _floatLabel.color = color;
                yield return null;
            }
            rect.anchoredPosition = start;
            rect.localScale = Vector3.one;
            _floatLabel.gameObject.SetActive(false);
        }

        /// <summary>
        /// 구슬 위에 팝으로 뜬 점수 글을 잠시 머물게 한 뒤 목적지 쪽으로 날려 보내는 코루틴이다.
        /// label, from, to, text와 날아가기 설정을 사용하며, 끝나면 글을 끈다.
        /// </summary>
        private IEnumerator FlyRoutine(TMP_Text label, Vector3 from, Vector3 to, string text)
        {
            RectTransform rect = label.rectTransform;
            label.text = text;
            label.color = _gainColor;
            label.gameObject.SetActive(true);
            rect.position = from;
            Vector2 start = rect.anchoredPosition + Vector2.up * _gainRise;
            rect.position = to;
            Vector2 end = rect.anchoredPosition;
            for (float t = 0f; t < _flySeconds; t += Time.unscaledDeltaTime)
            {
                float p = t / _flySeconds;
                if (p < _flyHold)
                {
                    float h = p / Mathf.Max(0.0001f, _flyHold);
                    rect.localScale = Vector3.one * Mathf.Lerp(_gainPopScale, 1f, h);
                    rect.anchoredPosition = start;
                }
                else
                {
                    // 머문 뒤에는 점점 빨라지며 목적지로 날아가고 조금 작아진다.
                    float f = (p - _flyHold) / (1f - _flyHold);
                    float eased = f * f;
                    rect.anchoredPosition = Vector2.Lerp(start, end, eased);
                    rect.localScale = Vector3.one * Mathf.Lerp(1f, 0.6f, eased);
                }
                yield return null;
            }
            rect.localScale = Vector3.one;
            label.gameObject.SetActive(false);
        }

        /// <summary>
        /// 보너스나 배수 글을 팝으로 크게 띄웠다가 살짝 오르며 사라지게 하는 코루틴이다.
        /// label, at, text, multiply와 날아가기 설정을 사용하며, 끝나면 글을 끈다.
        /// </summary>
        private IEnumerator PopRoutine(TMP_Text label, Vector3 at, string text, bool multiply)
        {
            RectTransform rect = label.rectTransform;
            label.text = text;
            label.gameObject.SetActive(true);
            rect.position = at;
            Vector2 start = rect.anchoredPosition + Vector2.up * (_gainRise * 1.5f);
            float size = multiply ? _multiplyScale : 1f;
            for (float t = 0f; t < _popSeconds; t += Time.unscaledDeltaTime)
            {
                float p = t / _popSeconds;
                float pop = p < FLOAT_POP_SHARE ? Mathf.Lerp(_gainPopScale, 1f, p / FLOAT_POP_SHARE) : 1f;
                rect.localScale = Vector3.one * (pop * size);
                rect.anchoredPosition = start + Vector2.up * (_gainRise * 0.4f * p);
                Color color = multiply ? _multiplyColor : _gainColor;
                color.a = p < 0.6f ? 1f : 1f - (p - 0.6f) / 0.4f;
                label.color = color;
                yield return null;
            }
            rect.localScale = Vector3.one;
            label.gameObject.SetActive(false);
        }

        /// <summary>
        /// 판을 커졌다 돌아오게 하는 코루틴이다.
        /// plate와 목표 판 설정을 사용하며, plate의 크기를 바꾸고 끝나면 1배로 돌린다.
        /// </summary>
        private IEnumerator PlateRoutine(RectTransform plate)
        {
            for (float t = 0f; t < _plateSeconds; t += Time.unscaledDeltaTime)
            {
                plate.localScale = Vector3.one * (1f + (_plateScale - 1f) * Mathf.Sin(t / _plateSeconds * Mathf.PI));
                yield return null;
            }
            plate.localScale = Vector3.one;
        }

        /// <summary>
        /// 눈 속 화면을 점점 약해지며 흔드는 코루틴이다.
        /// 흔들기 설정을 사용하며, 눈 속 화면 묶음의 자리를 바꾸고 끝나면 원래 자리로 돌린다.
        /// </summary>
        private IEnumerator ShakeRoutine()
        {
            for (float t = 0f; t < _shakeSeconds; t += Time.unscaledDeltaTime)
            {
                float fade = 1f - t / _shakeSeconds;
                _shakeTarget.anchoredPosition = _shakeBase + Random.insideUnitCircle * (_shakeAmount * fade);
                yield return null;
            }
            _shakeTarget.anchoredPosition = _shakeBase;
        }
    }
}
