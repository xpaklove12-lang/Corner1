using System;

using UnityEngine;
using UnityEngine.Serialization;

namespace EyeMaze
{
    /// <summary>
    /// 동공. 인물의 dilation(0~1)에 따라 커지고 작아진다.
    /// 맞출 미로를 연결하면 dilation을 쓰지 않고 늘 미로 안쪽 원 크기로 그린다. 움찔 수축과 떨림은 그대로 보인다.
    /// </summary>
    [ExecuteAlways]
    public class Pupil : MonoBehaviour
    {
        [Header("연결")]
        [SerializeField, FormerlySerializedAs("person")] private Person _person;

        [Header("크기")]
        [SerializeField, FormerlySerializedAs("minRadius")] private float _minRadius = 0.3f;
        [SerializeField, FormerlySerializedAs("maxRadius")] private float _maxRadius = 0.82f;
        [Tooltip("연결하면 동공 크기를 이 미로의 안쪽 원에 맞춘다. 손님의 동공 크기 값으로 커지고 작아지지 않는다. 비우면 위의 최소·최대 크기를 쓴다")]
        [SerializeField] private IrisMaze _fitMaze;
        [Tooltip("미로에 맞출 때 안쪽 원보다 이만큼 작게 그린다 (미로 기준 거리)")]
        [SerializeField, Min(0f)] private float _fitInset;
        [Tooltip("1을 넣으면 한 번 움찔 수축했다가 돌아온다")]
        [SerializeField, FormerlySerializedAs("pulse"), Range(0f, 1f)] private float _pulse;

        // 동공 떨림 설정 추가
        [Header("떨림")]
        [Tooltip("동공이 떨리는 거리")]
        [SerializeField] private float _trembleDistance = 0.05f;
        [Tooltip("동공이 떨리는 빠르기")]
        [SerializeField] private float _trembleSpeed = 28f;

        [Header("경련")]
        [Tooltip("Twitch를 부르면 동공이 경련하듯 떨리는 거리. 떨림 거리와 같은 단위이고, 끝으로 갈수록 줄어 원래 자리로 돌아온다")]
        [SerializeField, Min(0f)] private float _twitchDistance = 0.035f;
        [Tooltip("경련이 이어지는 시간(초)")]
        [SerializeField, Min(0.01f)] private float _twitchSeconds = 0.3f;
        [Tooltip("경련의 빠르기. 클수록 잘게 떤다")]
        [SerializeField] private float _twitchSpeed = 36f;

        [Header("그림")]
        [SerializeField, FormerlySerializedAs("color")] private Color _color = new Color(0.03f, 0.03f, 0.04f, 1f);
        [SerializeField, FormerlySerializedAs("line")] private LineRenderer _line;
        [SerializeField, FormerlySerializedAs("catchlight")] private LineRenderer _catchlight;
        [SerializeField, FormerlySerializedAs("shown"), HideInInspector] private float _shown = -1f;

        [NonSerialized] private int _drawnKey = int.MinValue;
        // 떨림 세기와 떨리기 전 위치 추가
        [NonSerialized] private float _tremble;
        [NonSerialized] private bool _trembling;
        [NonSerialized] private Vector3 _restPosition;
        // 감정 표현의 떨림 거리, 빠르기, 시선 피함 추가
        [NonSerialized] private float _emotionTrembleDistance;
        [NonSerialized] private float _emotionTrembleSpeed = 28f;
        [NonSerialized] private Vector2 _emotionShift;
        // 경련이 끝나기까지 남은 시간. 0이면 경련하지 않는다.
        [NonSerialized] private float _twitchLeft;

        /// <summary>동공 떨림 세기 (0~1). 0이면 원래 자리로 돌아온다.</summary>
        public float Tremble { get => _tremble; set => _tremble = Mathf.Clamp01(value); }
        /// <summary>감정 표현의 동공 떨림 거리. 휴식 신호 떨림과 함께 있으면 큰 쪽을 쓴다.</summary>
        public float EmotionTrembleDistance { get => _emotionTrembleDistance; set => _emotionTrembleDistance = Mathf.Max(0f, value); }
        /// <summary>감정 표현의 동공 떨림 빠르기</summary>
        public float EmotionTrembleSpeed { get => _emotionTrembleSpeed; set => _emotionTrembleSpeed = value; }
        /// <summary>감정 표현의 시선 피함. 동공 위치에만 더하고 크기는 바꾸지 않는다.</summary>
        public Vector2 EmotionShift { get => _emotionShift; set => _emotionShift = value; }
        public float TargetRadius => _fitMaze != null ? FitRadius() : Mathf.Lerp(_minRadius, _maxRadius, _person != null ? _person.Dilation : 0.5f);
        public float SealRimWidth { get; set; }

        void OnEnable() { _drawnKey = int.MinValue; }
        void OnValidate() { _drawnKey = int.MinValue; EyeHooks.Repaint(); }

        void Update()
        {
            // 신호 중에는 동공을 제자리 주변에서 떨리게 한다.
            if (Application.isPlaying) ApplyTremble();
            float target = TargetRadius;
            if (_shown < 0f || !Application.isPlaying) _shown = target;
            else _shown = Mathf.MoveTowards(_shown, target, Time.deltaTime * 0.6f);
            if (Application.isPlaying && _pulse > 0f) _pulse = Mathf.MoveTowards(_pulse, 0f, Time.deltaTime * 1.6f);

            int key = HashCode.Combine(_shown, _color, _pulse, SealRimWidth);
            if (key == _drawnKey) return;
            _drawnKey = key;
            float r = _shown * (1f - 0.35f * Mathf.Sin(_pulse * Mathf.PI));

            if (_line != null)
            {
                if (SealRimWidth > 0f && SealRimWidth < r)
                {
                    Shapes.SetCircle(_line, r - SealRimWidth * 0.5f, 96);
                    _line.widthMultiplier = SealRimWidth;
                }
                else
                {
                    Shapes.SetBlob(_line, r * 2f);
                }
                Shapes.SetColor(_line, _color);
                _line.sortingOrder = 8;
            }
            if (_catchlight != null)
            {
                _catchlight.transform.localPosition = new Vector3(r * 0.35f, r * 0.4f, 0f);
                Shapes.SetBlob(_catchlight, Mathf.Max(0.06f, r * 0.32f));
                Shapes.SetColor(_catchlight, new Color(1f, 1f, 1f, 0.85f));
                _catchlight.sortingOrder = 9;
            }
        }

        /// <summary>
        /// 미로 안쪽 원에 맞는 동공 반지름을 계산한다. 미로와 동공의 크기 배율이 달라도 화면에서 같은 크기가 되게 한다.
        /// _fitMaze의 안쪽 반지름과 크기 배율, _fitInset, 이 오브젝트의 크기 배율을 사용하며, 동공 기준 반지름을 반환한다.
        /// </summary>
        private float FitRadius()
        {
            float world = (_fitMaze.InnerRadius - _fitInset) * Mathf.Abs(_fitMaze.transform.lossyScale.x);
            return Mathf.Max(0f, world / Mathf.Max(1e-4f, Mathf.Abs(transform.lossyScale.x)));
        }

        /// <summary>
        /// 떨림 세기에 맞춰 동공을 원래 자리 주변으로 흔든다. 떨림이 끝나면 원래 자리로 되돌린다.
        /// 휴식 신호 떨림과 감정 떨림 중 거리가 큰 쪽으로 흔들고, 감정의 시선 피함만큼 비켜 둔다. 경련이 남아 있으면 끝으로 갈수록 줄어드는 잔떨림을 더한다.
        /// _tremble, _trembleDistance, _trembleSpeed, 감정 표현 값, 경련 설정을 사용하며, Transform 위치, _restPosition, _twitchLeft를 바꾼다.
        /// </summary>
        private void ApplyTremble()
        {
            // 휴식 신호 떨림과 감정 떨림 중 큰 쪽을 쓰고 시선 피함을 더한다
            float tearDistance = _trembleDistance * _tremble;
            bool emotionWins = _emotionTrembleDistance > tearDistance;
            float distance = emotionWins ? _emotionTrembleDistance : tearDistance;
            float speed = emotionWins ? _emotionTrembleSpeed : _trembleSpeed;
            // 경련이 남아 있으면 남은 시간에 따라 줄어드는 잔떨림을 따로 더한다.
            Vector3 twitch = Vector3.zero;
            if (_twitchLeft > 0f)
            {
                _twitchLeft = Mathf.Max(0f, _twitchLeft - Time.deltaTime);
                float fade = _twitchLeft / _twitchSeconds;
                float u = Time.time * _twitchSpeed;
                twitch = new Vector3(Mathf.PerlinNoise(u, 7.3f) - 0.5f, Mathf.PerlinNoise(7.3f, u) - 0.5f, 0f) * (2f * _twitchDistance * fade * fade);
            }
            if (distance <= 0f && _emotionShift == Vector2.zero && twitch == Vector3.zero)
            {
                if (_trembling) transform.localPosition = _restPosition;
                _trembling = false;
                return;
            }
            if (!_trembling)
            {
                _restPosition = transform.localPosition;
                _trembling = true;
            }
            // 떨림 거리와 빠르기를 큰 쪽 값으로 바꾸고 시선 피함을 더함
            float t = Time.time * speed;
            var offset = new Vector3(Mathf.PerlinNoise(t, 0f) - 0.5f, Mathf.PerlinNoise(0f, t) - 0.5f, 0f) * (2f * distance);
            transform.localPosition = _restPosition + offset + (Vector3)_emotionShift + twitch;
        }

        /// <summary>
        /// 동공을 한 번 경련하듯 짧게 떨게 한다. 떨림은 _twitchSeconds 동안 점점 줄어 원래 자리로 돌아온다.
        /// 입력값은 없으며, _twitchLeft를 경련 시간으로 채운다.
        /// </summary>
        public void Twitch()
        {
            _twitchLeft = _twitchSeconds;
        }
    }
}
