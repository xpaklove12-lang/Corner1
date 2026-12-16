using System;

using UnityEngine;
using UnityEngine.Serialization;

namespace EyeMaze
{
    /// <summary>연출 편집기의 효과 추가 칸에서 효과를 묶는 갈래</summary>
    public enum FxCategory { Camera, Fade, Blur, Color, Lens, Distort, Comic, Control, Sound, Game }

    /// <summary>효과 상자의 약·중·강 버튼</summary>
    public enum FxLevel { Low, Mid, High }

    /// <summary>화면 효과를 어디까지 거는지</summary>
    public enum FxLayer
    {
        [InspectorName("게임 화면만")] GameScreen,
        [InspectorName("UI까지")] WithUI,
    }

    /// <summary>효과를 화면 전체에 거는지, 씬의 한 요소에 거는지</summary>
    public enum FxTarget
    {
        [InspectorName("화면 전체")] Screen,
        [InspectorName("요소")] Element,
    }

    /// <summary>요소 대상 화면 효과가 걸리는 곳</summary>
    public enum FxArea
    {
        [InspectorName("이 요소만")] Inside,
        [InspectorName("이 요소 빼고")] Outside,
    }

    /// <summary>들어가고 나갈 때 값이 바뀌는 빠르기 곡선. 영상 편집기의 보간과 같은 이름을 쓴다</summary>
    public enum FxEase
    {
        [InspectorName("Linear (일정하게)")] Linear,
        [InspectorName("Ease In (천천히 시작)")] EaseIn,
        [InspectorName("Ease Out (천천히 멈춤)")] EaseOut,
        [InspectorName("Ease In Out (천천히 시작해 천천히 멈춤)")] EaseInOut,
        [InspectorName("Cut (뚝 끊김)")] Cut,
        [InspectorName("Overshoot (살짝 넘쳤다 자리잡음)")] Overshoot,
        [InspectorName("Custom (직접 그린 곡선)")] Custom,
    }

    /// <summary>화면 효과가 쓰는 셰이더</summary>
    public enum FxShaderKind { ColorOverlay, Blur, ZoomBlur, RadialBlur, Lens }

    /// <summary>
    /// 대사 줄에 붙이는 연출 효과 하나. 언제 시작해 얼마나 머물고 얼마나 센지, 그 시각의 세기 곡선을 맡는다.
    /// 효과만의 값과 약·중·강 값은 상속한 클래스가 갖는다. 연출 표와 묶음에 [SerializeReference]로 저장된다.
    /// </summary>
    [Serializable]
    public abstract class FxEffect : ISerializationCallbackReceiver
    {
        [Header("공통")]
        // 같은 줄의 다른 상자가 이 효과를 가리킬 때 쓰는 이름표. 처음 가리킬 때 만든다.
        [SerializeField, HideInInspector] private string _key = "";
        [SerializeField, HideInInspector] private bool _enabled = true;
        [SerializeField, HideInInspector] private bool _return;
        [FxLabel("대상")]
        [SerializeField] private FxTarget _target = FxTarget.Screen;
        [SerializeField, HideInInspector] private string _elementPath = "";
        [SerializeField, HideInInspector] private Vector2 _elementPoint = new Vector2(0.5f, 0.5f);
        [FxLabel("시작(초)", 0f, 10f)]
        [SerializeField] private float _start;
        [FxLabel("길이(초)", 0.01f, 20f)]
        [SerializeField] private float _duration = 0.5f;
        [FxLabel("다음 줄까지")]
        [SerializeField] private bool _untilNextLine;
        [FxLabel("세기", 0f, 1f)]
        [SerializeField] private float _intensity = 1f;
        [FxLabel("들어가는 시간(초)", 0f, 10f)]
        [SerializeField] private float _easeIn = 0.05f;
        [FxLabel("나가는 시간(초)", 0f, 5f)]
        [SerializeField] private float _easeOut = 0.2f;
        [FxLabel("들어갈 때 보간")]
        [SerializeField, FormerlySerializedAs("_ease")] private FxEase _inEase = FxEase.EaseInOut;
        [FxLabel("들어갈 때 곡선")]
        [SerializeField] private AnimationCurve _inCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
        [FxLabel("나갈 때 보간")]
        [SerializeField] private FxEase _outEase = FxEase.EaseInOut;
        [FxLabel("나갈 때 곡선")]
        [SerializeField] private AnimationCurve _outCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        /// <summary>편집기와 묶음에 보이는 효과 이름</summary>
        public abstract string DisplayName { get; }
        /// <summary>효과 추가 칸에서 이 효과가 들어가는 갈래</summary>
        public abstract FxCategory Category { get; }
        /// <summary>다 끝난 뒤에도 다음 줄이 뜰 때까지 마지막 모습을 남기는지</summary>
        public virtual bool KeepsEndUntilNextLine => false;

        public bool Enabled { get => _enabled; set => _enabled = value; }
        /// <summary>정한 시간 뒤나 다음 줄에서 원래대로 돌아오는지. 끄면 효과가 걸린 모습 그대로 남는다</summary>
        public bool Return { get => _return; set => _return = value; }
        /// <summary>Return을 고를 수 있는 효과인지. 번쩍임과 페이드처럼 이름부터 다녀오는 효과는 늘 돌아온다</summary>
        public virtual bool HasReturnOption => true;
        /// <summary>씬 요소 하나를 대상으로 고를 수 있는지. 화면 테두리에 붙는 효과는 화면 전체에만 건다</summary>
        public virtual bool SupportsElement => true;
        /// <summary>Return이 꺼져 있어 Reset이 풀 때까지 걸린 모습 그대로 남는지</summary>
        public bool Persists => HasReturnOption && !_return;
        public FxTarget Target { get => _target; set => _target = value; }
        /// <summary>고른 요소의 씬 안 경로. 이름의 (Clone)은 뺀다</summary>
        public string ElementPath { get => _elementPath; set => _elementPath = value ?? ""; }
        /// <summary>고른 요소 안에서 효과를 놓을 자리(요소의 왼쪽 아래 0, 오른쪽 위 1)</summary>
        public Vector2 ElementPoint
        {
            get => _elementPoint;
            set => _elementPoint = new Vector2(Mathf.Clamp01(value.x), Mathf.Clamp01(value.y));
        }
        /// <summary>재생할 때 고른 요소를 찾아 써야 하는지</summary>
        public virtual bool UsesElement => _target == FxTarget.Element;
        public float Start { get => _start; set => _start = Mathf.Max(0f, value); }
        public float Duration => _duration;
        public bool UntilNextLine => _untilNextLine && HasReturnOption;
        public float Intensity => _intensity;
        public float EaseIn => _easeIn;
        public float EaseOut => _easeOut;
        public FxEase InEase => _inEase;
        public FxEase OutEase => _outEase;
        public AnimationCurve OutCurve => _outCurve;

        /// <summary>당길 곳, 초점, 중심처럼 화면 위치 하나를 쓰는 효과인지. 편집기의 화면 고르기 판이 쓴다</summary>
        public virtual bool HasScreenPoint => false;
        /// <summary>한 번 재생에서 같은 움직임을 되풀이하는 횟수. 소리 상자의 "효과에 맞추기"가 되풀이마다 소리를 낸다</summary>
        public virtual int RepeatCount => 1;
        /// <summary>되풀이 사이 간격(초)</summary>
        public virtual float RepeatInterval => 0f;
        /// <summary>이 효과에 붙은 이름표. 아직 없으면 빈 값이다</summary>
        public string Key => _key;

        /// <summary>
        /// 이름표가 없으면 새로 만든다. 같은 줄의 소리 상자가 이 효과를 맞출 대상으로 고를 때 쓴다.
        /// 입력값은 없으며, _key를 바꾸고 이름표를 반환한다.
        /// </summary>
        public string EnsureKey()
        {
            if (string.IsNullOrEmpty(_key)) _key = Guid.NewGuid().ToString("N").Substring(0, 12);
            return _key;
        }

        /// <summary>
        /// 이름표를 비운다. 상자를 복제할 때 복제본이 원래 상자와 같은 이름표를 갖지 않게 한다.
        /// 입력값은 없으며, _key를 바꾼다.
        /// </summary>
        public void ClearKey()
        {
            _key = "";
        }

        /// <summary>
        /// 저장하기 전에 할 일은 없다.
        /// 입력값은 없으며, 바꾸는 값이 없다.
        /// </summary>
        public void OnBeforeSerialize()
        {
        }

        /// <summary>
        /// 불러온 공통 값이 숫자가 아니거나 편집기가 허용하지 않는 값이면 바로잡는다. 손으로 고친 애셋에서 재생이 끝나지 않거나 효과가 그려지지 않는 것을 막는다.
        /// 저장된 시작, 길이, 세기, 들어가는·나가는 시간을 사용하며, 그 값들을 바꾼다.
        /// </summary>
        public void OnAfterDeserialize()
        {
            _start = Mathf.Max(0f, Finite(_start, 0f));
            _duration = Mathf.Max(0.01f, Finite(_duration, 0.5f));
            _intensity = Finite(_intensity, 1f);
            _easeIn = Mathf.Max(0f, Finite(_easeIn, 0.05f));
            _easeOut = Mathf.Max(0f, Finite(_easeOut, 0.2f));
        }

        /// <summary>
        /// 숫자가 아니거나 무한이면 대신 쓸 값을 돌려준다.
        /// value와 fallback을 사용하며, 쓸 값을 반환한다.
        /// </summary>
        private static float Finite(float value, float fallback)
        {
            return float.IsNaN(value) || float.IsInfinity(value) ? fallback : value;
        }

        /// <summary>
        /// 화면 위치(왼쪽 아래 0, 오른쪽 위 1). 화면 위치를 쓰지 않는 효과는 가운데를 돌려주고 넣은 값은 버린다.
        /// </summary>
        public virtual Vector2 ScreenPoint
        {
            get => new Vector2(0.5f, 0.5f);
            set { }
        }

        /// <summary>
        /// 약·중·강 단계에 맞는 값을 넣는다.
        /// level을 사용하며, 상속한 클래스가 효과만의 값과 필요하면 시간 값을 바꾼다.
        /// </summary>
        public abstract void ApplyLevel(FxLevel level);

        /// <summary>
        /// 재생을 시작한 뒤 지난 시간의 세기 곡선 값을 구한다. 세기는 곱하지 않는다.
        /// time(재생 시작부터 지난 초), releasedAt(다음 줄이 뜬 시각, 아직이면 음수)을 사용하며, 0~1 값을 반환한다.
        /// </summary>
        public float Envelope(float time, float releasedAt)
        {
            return Envelope(time, releasedAt, _easeOut, _outEase, _outCurve);
        }

        /// <summary>
        /// 나가는 시간과 보간을 바꿔 세기 곡선 값을 구한다. Reset이 자기 시간으로 지속 효과를 풀 때 쓴다.
        /// time, releasedAt, outSeconds(나가는 시간), outEase, outCurve(직접 그린 곡선)를 사용하며, 0~1을 벗어날 수 있는 값을 반환한다.
        /// </summary>
        public float Envelope(float time, float releasedAt, float outSeconds, FxEase outEase, AnimationCurve outCurve)
        {
            float local = time - _start;
            if (local < 0f) return 0f;
            float downStart = DownStart(releasedAt);
            if (local < downStart) return UpAt(local);
            float down = outSeconds > 0f ? Curve(outEase, outCurve, Mathf.Clamp01((local - downStart) / outSeconds)) : 1f;
            // 나가기 시작한 순간의 세기에서 내려가, 들어가는 중에 풀려도 더 세지지 않는다.
            return UpAt(downStart) * (1f - down);
        }

        /// <summary>
        /// 재생이 다 끝났는지 본다.
        /// time과 releasedAt을 사용하며, 나가는 시간까지 다 지났으면 true를 반환한다.
        /// </summary>
        public bool IsFinished(float time, float releasedAt)
        {
            return IsFinished(time, releasedAt, _easeOut);
        }

        /// <summary>
        /// 나가는 시간을 바꿔 재생이 다 끝났는지 본다.
        /// time, releasedAt, outSeconds를 사용하며, 다 지났으면 true를 반환한다.
        /// </summary>
        public bool IsFinished(float time, float releasedAt, float outSeconds)
        {
            float downStart = DownStart(releasedAt);
            return !float.IsPositiveInfinity(downStart) && time - _start >= downStart + outSeconds;
        }

        /// <summary>
        /// 들어가서 끝 모습에 닿는 때를 효과 시작 기준으로 구한다. 미리보기가 끝 모습을 잠깐 보여 줄 때 쓴다.
        /// 시작과 들어가는 시간을 사용하며, 재생 시작부터의 초를 반환한다.
        /// </summary>
        public float ReachedAt => _start + _easeIn;

        /// <summary>
        /// 같은 값을 가진 새 효과를 만든다. 타입을 아는 JSON 왕복으로 복사한다.
        /// 이 효과의 저장 값을 사용하며, 복사본을 반환한다.
        /// </summary>
        public FxEffect Clone()
        {
            return (FxEffect)JsonUtility.FromJson(JsonUtility.ToJson(this), GetType());
        }

        /// <summary>
        /// 상속한 클래스가 약·중·강에 맞춰 공통 시간 값과 세기를 바꾼다.
        /// duration, easeIn, easeOut, intensity를 사용하며, 해당 필드를 바꾼다.
        /// </summary>
        protected void SetTiming(float duration, float easeIn, float easeOut, float intensity)
        {
            _duration = duration;
            _easeIn = easeIn;
            _easeOut = easeOut;
            _intensity = intensity;
        }

        /// <summary>
        /// 다음 줄까지를 끄고 정한 길이 동안만 재생하게 한다. 바탕 클래스가 다음 줄까지로 둔 효과를 짧게 다녀오는 효과로 바꿀 때 쓴다.
        /// duration, easeIn, easeOut을 사용하며, 공통 시간 값과 _untilNextLine을 바꾼다.
        /// </summary>
        protected void SetFixedLength(float duration, float easeIn, float easeOut)
        {
            _untilNextLine = false;
            _duration = duration;
            _easeIn = easeIn;
            _easeOut = easeOut;
        }

        /// <summary>
        /// 길이만 바꾼다. 소리 상자가 시간 줄 막대를 소리 길이에 맞출 때 쓴다.
        /// duration을 사용하며, _duration을 바꾼다.
        /// </summary>
        protected void SetDuration(float duration)
        {
            _duration = Mathf.Max(0.01f, Finite(duration, 0.5f));
        }

        /// <summary>
        /// 세기만 바꾼다. 약·중·강이 시간은 두고 진하기만 바꿀 때 쓴다.
        /// intensity(0~1)를 사용하며, _intensity를 바꾼다.
        /// </summary>
        protected void SetIntensity(float intensity)
        {
            _intensity = Mathf.Clamp01(intensity);
        }

        /// <summary>
        /// 효과에 어울리는 들어갈 때와 나갈 때 보간을 정한다. 번쩍임은 뚝 켜지고, 줌은 빠르게 들어가 부드럽게 멈추는 식이다.
        /// inEase와 outEase를 사용하며, 두 보간 값을 바꾼다.
        /// </summary>
        protected void SetEases(FxEase inEase, FxEase outEase)
        {
            _inEase = inEase;
            _outEase = outEase;
        }

        /// <summary>
        /// 들어가서 끝 모습에 닿은 뒤 다음 줄이 뜰 때까지 머무는 효과로 정한다. 줌처럼 다녀오면 반대 방향으로 느껴지는 효과의 처음 값에 쓴다.
        /// easeIn(끝 모습까지 가는 시간), easeOut(다음 줄이 뜬 뒤 돌아가는 시간, 0이면 바로)을 사용하며, 다음 줄까지와 두 시간 값을 바꾼다.
        /// </summary>
        protected void SetHoldUntilNextLine(float easeIn, float easeOut)
        {
            _untilNextLine = true;
            _easeIn = easeIn;
            _easeOut = easeOut;
            // 다음 줄까지를 끄면 끝 모습을 1초 보여 준 뒤 나가도록 길이도 맞춘다.
            _duration = easeIn + 1f + easeOut;
        }

        /// <summary>
        /// 0~1 진행도를 보간에 맞춰 바꾼다. 3차식 곡선, 뚝 끊김, 살짝 넘침, 직접 그린 곡선을 쓴다.
        /// ease, curve(직접 그린 곡선), t를 사용하며, 바뀐 값을 반환한다. 살짝 넘침은 1을 조금 넘었다 돌아온다.
        /// </summary>
        public static float Curve(FxEase ease, AnimationCurve curve, float t)
        {
            t = Mathf.Clamp01(t);
            switch (ease)
            {
                case FxEase.EaseIn: return t * t * t;
                case FxEase.EaseOut: return 1f - (1f - t) * (1f - t) * (1f - t);
                case FxEase.EaseInOut: return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
                case FxEase.Cut: return t > 0f ? 1f : 0f;
                case FxEase.Overshoot:
                    float u = t - 1f;
                    // 넘치는 폭은 바뀌는 양의 5% 안팎이다.
                    return 1f + 2.2f * u * u * u + 1.2f * u * u;
                case FxEase.Custom: return curve != null && curve.length > 0 ? curve.Evaluate(t) : t;
                default: return t;
            }
        }

        /// <summary>
        /// 들어가는 곡선의 값을 구한다. 들어가는 시간이 지나면 1이다.
        /// local(효과 시작 기준 시각)과 들어갈 때 보간을 사용하며, 세기 비율을 반환한다.
        /// </summary>
        private float UpAt(float local)
        {
            return _easeIn > 0f && local < _easeIn ? Curve(_inEase, _inCurve, local / _easeIn) : 1f;
        }

        /// <summary>
        /// 나가기 시작하는 때를 효과 시작 기준으로 구한다.
        /// releasedAt과 길이, 다음 줄까지 설정을 사용하며, 아직 정해지지 않았으면 무한대를 반환한다.
        /// </summary>
        private float DownStart(float releasedAt)
        {
            // 지속 효과는 Reset이 풀 때까지, 다음 줄까지 효과는 다음 줄이 뜰 때까지 머문다.
            if (Persists || UntilNextLine) return releasedAt < 0f ? float.PositiveInfinity : Mathf.Max(releasedAt - _start, 0f);
            return Mathf.Max(_duration - _easeOut, 0f);
        }
    }

    /// <summary>
    /// 메인 카메라를 움직이는 효과. 그리기 직전에 카메라 자세에 얹히고 그린 뒤 되돌려진다.
    /// </summary>
    [Serializable]
    public abstract class FxCameraEffect : FxEffect
    {
        /// <summary>
        /// 이 효과의 움직임을 카메라 자세에 더한다.
        /// pose, weight(세기를 곱한 0~1 값), time(재생 시작부터 지난 초), point(당길 곳 등 화면 위치)를 사용하며, pose를 바꾼다.
        /// </summary>
        public abstract void Apply(ref FxCameraPose pose, float weight, float time, Vector2 point);

        /// <summary>
        /// 요소 대상일 때 이 효과의 움직임을 요소 자세에 더한다. 배율은 요소 안의 자리를 중심으로 걸리므로 카메라용 옮김은 더하지 않는다.
        /// pose, weight, time을 사용하며, pose를 바꾼다. 기본은 카메라와 같은 움직임이다.
        /// </summary>
        public virtual void ApplyElement(ref FxCameraPose pose, float weight, float time)
        {
            Apply(ref pose, weight, time, new Vector2(0.5f, 0.5f));
        }
    }

    /// <summary>
    /// 화면을 셰이더로 다시 그리는 효과. 렌더러 기능이 이 효과의 재질로 화면을 한 번 이상 블릿한다.
    /// </summary>
    [Serializable]
    public abstract class FxScreenEffect : FxEffect
    {
        [Header("화면")]
        [FxLabel("적용 대상")]
        [SerializeField] private FxLayer _layer = FxLayer.GameScreen;
        [FxLabel("범위(요소 대상일 때)")]
        [SerializeField] private FxArea _area = FxArea.Inside;

        public FxLayer Layer => _layer;
        public FxArea Area => _area;
        /// <summary>요소 대상일 때 셰이더 대신 요소의 투명도로 거는지. 페이드는 요소가 투명해졌다 돌아오는 것으로 건다</summary>
        public virtual bool ElementByAlpha => false;
        /// <summary>이 효과가 쓰는 셰이더</summary>
        public abstract FxShaderKind ShaderKind { get; }
        /// <summary>한 번 그릴 때 블릿하는 횟수. 셰이더 패스 번호 순서로 그린다</summary>
        public virtual int PassCount => 1;

        /// <summary>
        /// 세기 곡선 값을 셰이더에 넘길 양으로 바꾼다.
        /// envelope(0~1)과 세기를 사용하며, 0~1 양을 반환한다.
        /// </summary>
        public virtual float Amount(float envelope)
        {
            return envelope * Intensity;
        }

        /// <summary>
        /// 이번 프레임에 그릴 값을 재질에 넣는다.
        /// material, amount(0~1), time(재생 시작부터 지난 초), texel(화면 한 픽셀의 UV 크기), point(중심 화면 위치)를 사용하며, 재질 값을 바꾼다.
        /// </summary>
        public abstract void SetMaterial(Material material, float amount, float time, Vector2 texel, Vector2 point);

        /// <summary>
        /// 요소 대상이 아닐 때의 범위 처음 값을 정한다. DepthOfField처럼 요소 밖에 거는 효과가 생성자에서 쓴다.
        /// area를 사용하며, _area를 바꾼다.
        /// </summary>
        protected void SetDefaultArea(FxArea area)
        {
            _area = area;
        }
    }

    /// <summary>
    /// 카메라 효과들이 이번 프레임에 함께 만드는 카메라 자세. 1이 원래 배율이고, 옮김은 원래 화면 크기에 대한 비율이다.
    /// </summary>
    public struct FxCameraPose
    {
        public float Zoom;
        public Vector2 Shift;
        public float Roll;

        public static FxCameraPose Identity => new FxCameraPose { Zoom = 1f };

        public bool IsIdentity => Mathf.Approximately(Zoom, 1f) && Shift == Vector2.zero && Mathf.Approximately(Roll, 0f);
    }
}
