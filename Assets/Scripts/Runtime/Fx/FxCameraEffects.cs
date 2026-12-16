using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// Wiggle: 화면이 불규칙하게 떨린다. 옮김과 기울임을 펄린 잡음으로 흔들고, 켜 두면 길이 동안 점점 잦아든다.
    /// </summary>
    [Serializable]
    public class FxWiggle : FxCameraEffect
    {
        [Header("효과")]
        [FxLabel("흔들림 폭(화면 비율)", 0f, 0.1f)]
        [SerializeField] private float _shift = 0.008f;
        [FxLabel("기울임(도)", 0f, 10f)]
        [SerializeField] private float _roll = 0.8f;
        [FxLabel("빠르기", 0.5f, 40f)]
        [SerializeField] private float _speed = 14f;
        [FxLabel("점점 잦아듦")]
        [SerializeField] private bool _decay = true;

        public override string DisplayName => "Wiggle";
        public override FxCategory Category => FxCategory.Camera;

        /// <summary>
        /// 흔들림의 처음 보간을 넣는다. 충격처럼 바로 흔들리기 시작하고, 돌아올 때는 빠르게 줄다가 잦아든다.
        /// 입력값은 없으며, 보간 값을 바꾼다.
        /// </summary>
        public FxWiggle()
        {
            SetEases(FxEase.Cut, FxEase.EaseOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 흔들림 폭, 기울임, 빠르기를 넣는다.
        /// level을 사용하며, 효과 값을 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: _shift = 0.003f; _roll = 0.3f; _speed = 8f; break;
                case FxLevel.Mid: _shift = 0.008f; _roll = 0.8f; _speed = 14f; break;
                default: _shift = 0.02f; _roll = 2f; _speed = 22f; break;
            }
        }

        /// <summary>
        /// 잡음으로 흔든 옮김과 기울임을 카메라 자세에 더한다.
        /// pose, weight, time과 흔들림 설정을 사용하며, pose의 옮김과 기울임을 바꾼다. point는 쓰지 않는다.
        /// </summary>
        public override void Apply(ref FxCameraPose pose, float weight, float time, Vector2 point)
        {
            float fall = 1f;
            // 잦아듦은 길이 동안 줄인다. 다음 줄까지 머무는 효과와 지속 효과는 줄이지 않는다.
            if (_decay && !UntilNextLine && !Persists) fall = Mathf.Clamp01(1f - (time - Start) / Mathf.Max(Duration, 0.01f));
            // 잡음은 효과가 시작한 때부터 세어, 시작 시각을 옮겨도 흔들림의 첫 모양이 같다.
            float s = (time - Start) * _speed;
            float x = (Mathf.PerlinNoise(s, 0.13f) - 0.5f) * 2f;
            float y = (Mathf.PerlinNoise(0.71f, s) - 0.5f) * 2f;
            float r = (Mathf.PerlinNoise(s * 0.8f, 3.3f) - 0.5f) * 2f;
            float amount = weight * fall;
            pose.Shift += new Vector2(x, y) * (_shift * amount);
            pose.Roll += r * _roll * amount;
        }
    }

    /// <summary>
    /// 화면을 정한 곳을 중심으로 당기거나 멀어지게 하는 효과의 바탕. 그 곳이 화면에서 제자리에 머물게 카메라를 함께 옮긴다.
    /// </summary>
    [Serializable]
    public abstract class FxZoom : FxCameraEffect
    {
        [Header("효과")]
        [FxLabel("중심(화면 위치)", 0f, 1f)]
        [SerializeField] private Vector2 _focus = new Vector2(0.5f, 0.5f);
        [FxLabel("당길 곳을 고른 요소에 붙이기")]
        [SerializeField] private bool _followElement;

        public override FxCategory Category => FxCategory.Camera;
        public override bool HasScreenPoint => true;
        public override bool UsesElement => base.UsesElement || _followElement;
        /// <summary>화면 전체 줌의 당길 곳이 고른 요소를 따라가는지</summary>
        public bool FollowElement => _followElement;
        public override Vector2 ScreenPoint
        {
            get => _focus;
            set => _focus = new Vector2(Mathf.Clamp01(value.x), Mathf.Clamp01(value.y));
        }
        /// <summary>다 걸렸을 때의 배율. 1보다 크면 당기고 작으면 멀어진다</summary>
        protected abstract float Scale { get; }

        /// <summary>세기를 다 올렸을 때의 배율. 편집기가 당겨질 범위를 그릴 때 쓴다</summary>
        public float TargetScale => Scale;

        /// <summary>
        /// 줌을 끝 배율까지 움직인 뒤 다음 줄까지 머무는 효과로 만든다. 다녀오면 반대 방향으로 느껴지므로 돌아가는 시간은 0이다.
        /// 입력값은 없으며, 공통 시간 값을 정한다.
        /// </summary>
        protected FxZoom()
        {
            // 빠르게 다가가 부드럽게 멈추고, 돌아올 때는 천천히 출발해 천천히 닿는다.
            SetHoldUntilNextLine(0.4f, 0.45f);
            SetEases(FxEase.EaseOut, FxEase.EaseInOut);
        }

        /// <summary>
        /// 다 들어갔을 때 화면에 보일 범위를 구한다. 실제 카메라 자세 계산과 상자의 세기를 그대로 써서 흐름과 여백 제한까지 맞는다.
        /// point(당길 곳 화면 위치)와 세기를 사용하며, 0~1 화면 좌표의 사각형을 돌려준다.
        /// </summary>
        public Rect EndView(Vector2 point)
        {
            FxCameraPose pose = FxCameraPose.Identity;
            Apply(ref pose, Intensity, Start, point);
            Vector2 size = Vector2.one / Mathf.Max(pose.Zoom, 0.01f);
            return new Rect(new Vector2(0.5f, 0.5f) + pose.Shift - size * 0.5f, size);
        }

        /// <summary>
        /// 세기만큼 배율을 곱하고, 당길 곳이 제자리에 머물도록 옮김을 더한다.
        /// pose, weight, point(당길 곳 화면 위치)와 배율을 사용하며, pose의 배율과 옮김을 바꾼다.
        /// </summary>
        public override void Apply(ref FxCameraPose pose, float weight, float time, Vector2 point)
        {
            float zoom = Mathf.Lerp(1f, Scale, weight);
            pose.Zoom *= zoom;
            pose.Shift += (point - new Vector2(0.5f, 0.5f)) * (1f - 1f / zoom);
        }

        /// <summary>
        /// 요소 대상일 때 세기만큼 배율만 곱한다. 중심은 재생기가 요소 안의 자리로 잡는다.
        /// pose, weight와 배율을 사용하며, pose의 배율을 바꾼다.
        /// </summary>
        public override void ApplyElement(ref FxCameraPose pose, float weight, float time)
        {
            pose.Zoom *= Mathf.Lerp(1f, Scale, weight);
        }
    }

    /// <summary>
    /// ZoomIn: 화면이 정한 곳으로 당겨진다.
    /// </summary>
    [Serializable]
    public class FxZoomIn : FxZoom
    {
        [FxLabel("배율", 1f, 3f)]
        [SerializeField] private float _scale = 1.15f;

        public override string DisplayName => "ZoomIn";
        protected override float Scale => _scale;

        /// <summary>
        /// 약·중·강에 맞춰 배율을 넣는다.
        /// level을 사용하며, _scale을 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            _scale = level == FxLevel.Low ? 1.05f : level == FxLevel.Mid ? 1.15f : 1.35f;
        }
    }

    /// <summary>
    /// ZoomOut: 화면이 정한 곳을 중심으로 멀어진다.
    /// </summary>
    [Serializable]
    public class FxZoomOut : FxZoom
    {
        [FxLabel("배율", 0.3f, 1f)]
        [SerializeField] private float _scale = 0.87f;

        public override string DisplayName => "ZoomOut";
        protected override float Scale => _scale;

        /// <summary>
        /// 물러나는 줌의 처음 시간과 보간을 넣는다. 물러남은 시작과 정착이 모두 부드러워야 해서 들어갈 때도 Ease In Out이다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxZoomOut()
        {
            SetHoldUntilNextLine(0.5f, 0.4f);
            SetEases(FxEase.EaseInOut, FxEase.EaseInOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 배율을 넣는다.
        /// level을 사용하며, _scale을 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            _scale = level == FxLevel.Low ? 0.95f : level == FxLevel.Mid ? 0.87f : 0.75f;
        }
    }

    /// <summary>
    /// Handheld: 손에 든 카메라처럼 화면이 천천히 흔들린다. Wiggle보다 느리고 작아, 긴장이나 불안을 깔아 둘 때 쓴다.
    /// </summary>
    [Serializable]
    public class FxHandheld : FxCameraEffect
    {
        [Header("효과")]
        [FxLabel("흔들림 폭(화면 비율)", 0f, 0.05f)]
        [SerializeField] private float _shift = 0.004f;
        [FxLabel("기울임(도)", 0f, 5f)]
        [SerializeField] private float _roll = 0.35f;
        [FxLabel("빠르기", 0.05f, 3f)]
        [SerializeField] private float _speed = 0.5f;

        public override string DisplayName => "Handheld";
        public override FxCategory Category => FxCategory.Camera;

        /// <summary>
        /// 손떨림의 처음 시간과 보간을 넣는다. 흔들림이 서서히 생기고 서서히 가라앉는다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxHandheld()
        {
            SetHoldUntilNextLine(0.8f, 0.8f);
            SetEases(FxEase.EaseInOut, FxEase.EaseInOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 흔들림 폭, 기울임, 빠르기를 넣는다.
        /// level을 사용하며, 효과 값을 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: _shift = 0.002f; _roll = 0.15f; _speed = 0.35f; break;
                case FxLevel.Mid: _shift = 0.004f; _roll = 0.35f; _speed = 0.5f; break;
                default: _shift = 0.009f; _roll = 0.8f; _speed = 0.8f; break;
            }
        }

        /// <summary>
        /// 느린 잡음으로 흔든 옮김과 기울임을 카메라 자세에 더한다. 두 겹의 잡음을 섞어 같은 모양이 되풀이되지 않게 한다.
        /// pose, weight, time과 흔들림 설정을 사용하며, pose의 옮김과 기울임을 바꾼다. point는 쓰지 않는다.
        /// </summary>
        public override void Apply(ref FxCameraPose pose, float weight, float time, Vector2 point)
        {
            float s = (time - Start) * _speed;
            float x = (Mathf.PerlinNoise(s, 5.1f) - 0.5f) * 1.6f + (Mathf.PerlinNoise(s * 2.3f, 8.7f) - 0.5f) * 0.4f;
            float y = (Mathf.PerlinNoise(9.7f, s * 0.9f) - 0.5f) * 1.6f + (Mathf.PerlinNoise(2.9f, s * 2.1f) - 0.5f) * 0.4f;
            float r = (Mathf.PerlinNoise(s * 0.7f, 13.3f) - 0.5f) * 2f;
            pose.Shift += new Vector2(x, y) * (_shift * weight);
            pose.Roll += r * _roll * weight;
        }
    }

    /// <summary>
    /// PunchIn: 화면이 한 곳으로 툭 당겨졌다 바로 돌아온다. 놀람이나 강조를 한 박자 찍을 때 쓴다.
    /// </summary>
    [Serializable]
    public class FxPunchIn : FxZoom
    {
        [FxLabel("배율", 1f, 2f)]
        [SerializeField] private float _scale = 1.08f;

        public override string DisplayName => "PunchIn";
        public override bool HasReturnOption => false;
        protected override float Scale => _scale;

        /// <summary>
        /// 툭 당기는 줌의 처음 시간과 보간을 넣는다. 빠르게 당겨진 뒤 부드럽게 제자리로 돌아오며, 다음 줄을 기다리지 않는다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxPunchIn()
        {
            SetFixedLength(0.45f, 0.07f, 0.32f);
            SetEases(FxEase.EaseOut, FxEase.EaseInOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 배율을 넣는다.
        /// level을 사용하며, _scale을 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            _scale = level == FxLevel.Low ? 1.04f : level == FxLevel.Mid ? 1.08f : 1.16f;
        }
    }

    /// <summary>
    /// KenBurns: 사진을 오래 보여 주듯 아주 천천히 당겨지며 한쪽으로 흐른다.
    /// </summary>
    [Serializable]
    public class FxKenBurns : FxZoom
    {
        [FxLabel("배율", 1f, 1.5f)]
        [SerializeField] private float _scale = 1.08f;
        [FxLabel("흐르는 거리(화면 비율, 당긴 여백 안까지)", -0.1f, 0.1f)]
        [SerializeField] private Vector2 _drift = new Vector2(0.02f, 0f);

        public override string DisplayName => "KenBurns";
        protected override float Scale => _scale;

        /// <summary>
        /// 켄 번즈의 처음 시간과 보간을 넣는다. 6초에 걸쳐 눈치채지 못할 만큼 천천히 출발해 천천히 멈춘다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxKenBurns()
        {
            SetHoldUntilNextLine(6f, 0.8f);
            SetEases(FxEase.EaseInOut, FxEase.EaseInOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 배율과 흐르는 거리를 넣는다.
        /// level을 사용하며, _scale과 _drift를 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: _scale = 1.04f; _drift = new Vector2(0.01f, 0f); break;
                case FxLevel.Mid: _scale = 1.08f; _drift = new Vector2(0.02f, 0f); break;
                default: _scale = 1.15f; _drift = new Vector2(0.04f, 0f); break;
            }
        }

        /// <summary>
        /// 세기만큼 당기고 정한 거리를 흐르게 옮긴다. 당긴 만큼 생긴 여백을 넘지 않게 옮김을 막아 화면 밖이 드러나지 않는다.
        /// pose, weight, point(당길 곳 화면 위치), _scale, _drift를 사용하며, pose의 배율과 옮김을 바꾼다.
        /// </summary>
        public override void Apply(ref FxCameraPose pose, float weight, float time, Vector2 point)
        {
            float zoom = Mathf.Lerp(1f, _scale, weight);
            float margin = (1f - 1f / zoom) * 0.5f;
            Vector2 shift = (point - new Vector2(0.5f, 0.5f)) * (1f - 1f / zoom) + _drift * weight;
            pose.Zoom *= zoom;
            pose.Shift += new Vector2(Mathf.Clamp(shift.x, -margin, margin), Mathf.Clamp(shift.y, -margin, margin));
        }

        /// <summary>
        /// 요소 대상일 때 세기만큼 요소를 키우고, 카메라가 흐를 때와 같은 쪽으로 그림이 흐르도록 요소를 반대로 옮긴다.
        /// pose, weight, _scale, _drift를 사용하며, pose의 배율과 옮김을 바꾼다.
        /// </summary>
        public override void ApplyElement(ref FxCameraPose pose, float weight, float time)
        {
            pose.Zoom *= Mathf.Lerp(1f, _scale, weight);
            pose.Shift -= _drift * weight;
        }
    }

    /// <summary>
    /// DutchAngle: 화면이 비스듬히 기운다. 불안, 어긋남, 무언가 잘못됐다는 느낌을 깔 때 쓴다.
    /// </summary>
    [Serializable]
    public class FxDutchAngle : FxCameraEffect
    {
        private const float FRAME_ASPECT = 16f / 9f;

        [Header("효과")]
        [FxLabel("기울기(도)", -20f, 20f)]
        [SerializeField] private float _angle = 4f;
        [FxLabel("모서리가 비지 않게 당기기")]
        [SerializeField] private bool _fill = true;

        public override string DisplayName => "DutchAngle";
        public override FxCategory Category => FxCategory.Camera;
        /// <summary>모서리를 채우려고 세기만큼 다 기울었을 때 당기는 배율. 채우기를 끄거나 요소에 걸면 1이다</summary>
        public float FillZoom => _fill && Target == FxTarget.Screen
            ? Mathf.Cos(Mathf.Abs(_angle * Intensity) * Mathf.Deg2Rad) + FRAME_ASPECT * Mathf.Sin(Mathf.Abs(_angle * Intensity) * Mathf.Deg2Rad)
            : 1f;

        /// <summary>
        /// 기울임의 처음 시간과 보간을 넣는다. 처음엔 빠르게 기울다 부드럽게 멈추고, 돌아올 때는 천천히 바로 선다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxDutchAngle()
        {
            SetHoldUntilNextLine(0.5f, 0.5f);
            SetEases(FxEase.EaseOut, FxEase.EaseInOut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 기울기를 넣는다. 기존 기울기의 방향은 지킨다.
        /// level을 사용하며, _angle을 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            float size = level == FxLevel.Low ? 2f : level == FxLevel.Mid ? 4f : 8f;
            _angle = _angle < 0f ? -size : size;
        }

        /// <summary>
        /// 세기만큼 기울이고, 켜 두면 기운 화면의 모서리가 16:9 칸 밖을 드러내지 않을 만큼 당긴다.
        /// pose, weight, _angle, _fill을 사용하며, pose의 기울임과 배율을 바꾼다.
        /// </summary>
        public override void Apply(ref FxCameraPose pose, float weight, float time, Vector2 point)
        {
            float angle = _angle * weight;
            pose.Roll += angle;
            if (!_fill) return;
            float radians = Mathf.Abs(angle) * Mathf.Deg2Rad;
            pose.Zoom *= Mathf.Cos(radians) + FRAME_ASPECT * Mathf.Sin(radians);
        }

        /// <summary>
        /// 요소 대상일 때 세기만큼 요소만 기울인다. 요소 둘레는 비지 않으므로 당기지 않는다.
        /// pose, weight, _angle을 사용하며, pose의 기울임을 바꾼다.
        /// </summary>
        public override void ApplyElement(ref FxCameraPose pose, float weight, float time)
        {
            pose.Roll += _angle * weight;
        }
    }

    /// <summary>
    /// Hop: 깡총 뛰듯 위로 튀었다 내려앉는다. 인물 요소에 걸어 놀람, 기쁨, 움찔함을 보일 때 쓴다.
    /// </summary>
    [Serializable]
    public class FxHop : FxCameraEffect
    {
        [Header("효과")]
        [FxLabel("뛰는 높이(화면 높이 비율)", 0f, 0.2f)]
        [SerializeField] private float _height = 0.03f;
        [FxLabel("뛰는 횟수", 1f, 4f)]
        [SerializeField] private float _hops = 1f;

        public override string DisplayName => "Hop";
        public override FxCategory Category => FxCategory.Camera;
        public override bool HasReturnOption => false;
        // 소리 상자가 뛸 때마다 소리를 내도록 뛰는 횟수와 간격을 알린다.
        public override int RepeatCount => (int)Mathf.Max(Mathf.Round(_hops), 1f);
        public override float RepeatInterval => Mathf.Max(Duration, 0.01f) / RepeatCount;

        /// <summary>
        /// 뛰기의 처음 시간을 넣는다. 움직임은 길이 안에서 포물선으로 직접 그리므로 들어가고 나가는 시간은 0이다.
        /// 입력값은 없으며, 공통 시간 값과 보간을 바꾼다.
        /// </summary>
        public FxHop()
        {
            SetTiming(0.35f, 0f, 0f, 1f);
            SetEases(FxEase.Cut, FxEase.Cut);
        }

        /// <summary>
        /// 약·중·강에 맞춰 높이, 횟수, 길이를 넣는다.
        /// level을 사용하며, _height, _hops, 공통 시간 값을 바꾼다.
        /// </summary>
        public override void ApplyLevel(FxLevel level)
        {
            switch (level)
            {
                case FxLevel.Low: _height = 0.015f; _hops = 1f; SetTiming(0.25f, 0f, 0f, 1f); break;
                case FxLevel.Mid: _height = 0.03f; _hops = 1f; SetTiming(0.35f, 0f, 0f, 1f); break;
                default: _height = 0.05f; _hops = 2f; SetTiming(0.7f, 0f, 0f, 1f); break;
            }
        }

        /// <summary>
        /// 길이 안의 진행으로 뛸 때마다 포물선을 그리고, 뒤로 갈수록 낮아지게 한다. 카메라에 걸면 화면이 반대로 움직여 그림이 뛰어 보인다.
        /// time(효과 시작 기준 실제 시간), weight, 높이와 횟수를 사용하며, 반환값으로 올라간 양을 준다.
        /// </summary>
        private float Lift(float time, float weight)
        {
            float progress = Mathf.Clamp01((time - Start) / Mathf.Max(Duration, 0.01f));
            float hops = Mathf.Max(Mathf.Round(_hops), 1f);
            float local = progress * hops;
            float index = Mathf.Min(Mathf.Floor(local), hops - 1f);
            float u = local - index;
            float fall = 1f / (1f + index);
            return 4f * u * (1f - u) * _height * fall * weight;
        }

        /// <summary>
        /// 화면 전체에 걸면 카메라를 내려 그림이 위로 뛰어 보이게 한다.
        /// pose, weight, time을 사용하며, pose의 옮김을 바꾼다. point는 쓰지 않는다.
        /// </summary>
        public override void Apply(ref FxCameraPose pose, float weight, float time, Vector2 point)
        {
            pose.Shift.y -= Lift(time, weight);
        }

        /// <summary>
        /// 요소에 걸면 요소를 위로 올린다.
        /// pose, weight, time을 사용하며, pose의 옮김을 바꾼다.
        /// </summary>
        public override void ApplyElement(ref FxCameraPose pose, float weight, float time)
        {
            pose.Shift.y += Lift(time, weight);
        }
    }
}
