using System;
using System.Collections.Generic;

namespace EyeMaze
{
    /// <summary>
    /// 연출 편집기의 효과 추가 칸에 보일 갈래와 효과 목록. 갈래마다 이 순서로 보인다.
    /// </summary>
    public static class FxCatalog
    {
        private static readonly FxCategory[] CATEGORIES = { FxCategory.Camera, FxCategory.Fade, FxCategory.Blur, FxCategory.Color, FxCategory.Lens, FxCategory.Distort, FxCategory.Comic, FxCategory.Sound, FxCategory.Control, FxCategory.Game };

        private static readonly Type[] TYPES =
        {
            typeof(FxWiggle), typeof(FxHandheld), typeof(FxZoomIn), typeof(FxZoomOut), typeof(FxPunchIn), typeof(FxKenBurns), typeof(FxDutchAngle), typeof(FxWhipPan), typeof(FxHop),
            typeof(FxScreenFlash), typeof(FxFadeOutIn), typeof(FxFadeInOut), typeof(FxBlink), typeof(FxIris),
            typeof(FxGaussianBlur), typeof(FxDepthOfField), typeof(FxZoomBlur), typeof(FxRadialBlur),
            typeof(FxGrayscale), typeof(FxSepia), typeof(FxTint), typeof(FxBrightnessContrast), typeof(FxColorTemperature), typeof(FxDuotone), typeof(FxPosterize), typeof(FxInvert),
            typeof(FxVignette), typeof(FxChromaticAberration), typeof(FxLetterbox), typeof(FxSpotlight), typeof(FxLightLeak),
            typeof(FxShockwave), typeof(FxGlitch), typeof(FxWave), typeof(FxHeatHaze), typeof(FxTwirl),
            typeof(FxSpeedLines), typeof(FxImpactFrame),
            typeof(FxSfx), typeof(FxMusic), typeof(FxAmbience),
            typeof(FxReset),
            typeof(FxHold),
        };

        private static readonly Dictionary<Type, string> DESCRIPTIONS = new Dictionary<Type, string>
        {
            { typeof(FxWiggle), "화면이 불규칙하게 떨린다. 충격, 폭발, 놀람" },
            { typeof(FxHandheld), "손에 든 카메라처럼 천천히 흔들린다. 긴장, 불안을 깔아 둘 때" },
            { typeof(FxZoomIn), "정한 곳으로 당겨져 머문다. 시선 모으기, 클로즈업" },
            { typeof(FxZoomOut), "정한 곳을 중심으로 물러나 머문다. 상황 드러내기" },
            { typeof(FxPunchIn), "툭 당겨졌다 바로 돌아온다. 놀람, 한 박자 강조" },
            { typeof(FxScreenFlash), "한 색으로 번쩍 덮였다 걷힌다. 타격, 깨달음" },
            { typeof(FxFadeOutIn), "어두워졌다 다시 밝아진다. 시간 건너뛰기, 장면 전환" },
            { typeof(FxFadeInOut), "덮인 화면이 밝아졌다 다시 어두워진다. 짧은 회상, 꿈" },
            { typeof(FxGaussianBlur), "화면 전체가 고르게 흐려진다. 정신이 흐려짐, 배경 밀어내기" },
            { typeof(FxDepthOfField), "정한 자리만 선명하고 나머지가 흐려진다. 초점 옮기기" },
            { typeof(FxZoomBlur), "한 점에서 바깥으로 뻗는 흐림. 돌진, 충격" },
            { typeof(FxRadialBlur), "한 점을 중심으로 도는 흐림. 어지러움" },
            { typeof(FxGrayscale), "색이 빠져 흑백이 된다. 회상, 충격으로 멍해짐" },
            { typeof(FxTint), "화면이 한 색 기운으로 물든다. 위험(붉은색), 회상(푸른색)" },
            { typeof(FxVignette), "가장자리가 어두워져 시선이 모인다. 긴장, 집중" },
            { typeof(FxChromaticAberration), "가장자리의 빨강과 파랑이 어긋난다. 충격, 어지러움, 기억 왜곡" },
            { typeof(FxLetterbox), "위아래에 띠가 들어와 영화 화면처럼 좁아진다. 중요한 장면" },
            { typeof(FxBlink), "눈꺼풀이 둥글게 감겼다 뜬다. 정신을 잃음, 시간 흐름" },
            { typeof(FxShockwave), "한 점에서 고리가 퍼지며 화면이 일렁인다. 폭발, 큰 충격, 깨달음" },
            { typeof(FxGlitch), "가로 띠가 튀고 색이 어긋난다. 디지털 오류, 기억이 끊김" },
            { typeof(FxKenBurns), "아주 천천히 당겨지며 옆으로 흐른다. 사진·풍경을 오래 보여 줄 때" },
            { typeof(FxInvert), "색이 한 순간 뒤집힌다. 충격의 한 컷" },
            { typeof(FxWave), "화면이 물속처럼 좌우로 일렁인다. 꿈, 어지러움, 기억 속으로" },
            { typeof(FxSpeedLines), "만화 집중선이 가장자리에서 번뜩인다. 놀람, 돌진, 결정적인 한마디" },
            { typeof(FxDutchAngle), "화면이 비스듬히 기운다. 불안, 어긋남, 무언가 잘못됐다는 느낌" },
            { typeof(FxIris), "한 점을 향해 원으로 닫혔다 열린다. 장면 끊기, 한 곳 콕 집기" },
            { typeof(FxSepia), "옛 사진처럼 누렇게 바랜다. 회상, 지난 일, 오래된 기록" },
            { typeof(FxWhipPan), "카메라를 휙 돌린 듯 옆으로 밀리며 끌렸다 돌아온다. 급한 시선 이동, 장면 잇기" },
            { typeof(FxSpotlight), "한 곳만 둥글게 비추고 나머지를 어둡게. 한 인물·물건에 시선 붙들기" },
            { typeof(FxImpactFrame), "한 순간 검정·흰색 두 색으로 갈라진다. 타격, 깨달음의 한 컷" },
            { typeof(FxHop), "깡총 뛰듯 튀었다 내려앉는다. 인물에 걸어 놀람, 기쁨, 움찔함" },
            { typeof(FxBrightnessContrast), "밝기와 대비를 바꾼다. 장면을 가라앉히거나 날카롭게" },
            { typeof(FxPosterize), "색 단계를 줄여 포스터처럼. 낯선 세계, 거칠어지는 기억" },
            { typeof(FxHeatHaze), "뜨거운 공기처럼 잘게 일렁인다. 더위, 열기, 흐려지는 정신" },
            { typeof(FxColorTemperature), "따뜻한 주황빛이나 차가운 푸른빛으로. 따뜻한 기억, 차가운 현실" },
            { typeof(FxLightLeak), "필름에 빛이 새듯 한쪽에서 따뜻한 빛이 번진다. 따뜻한 회상, 아련한 순간" },
            { typeof(FxTwirl), "한 점을 중심으로 소용돌이친다. 어지러움, 아득해짐, 기억 속으로" },
            { typeof(FxDuotone), "그림자 색과 밝은 색 두 가지로만 칠한다. 만화 표지, 포스터 같은 강한 분위기" },
            { typeof(FxSfx), "줄이 뜨고 정한 때에 효과음을 한 번 낸다. 같은 줄의 연출에 맞춰 낼 수도 있다" },
            { typeof(FxMusic), "이 줄부터 음악을 바꾸거나 끈다. 대사 동안 음악을 줄일 수도 있다. 바꾼 음악은 다음 줄에도 이어진다" },
            { typeof(FxAmbience), "빗소리 같은 깔리는 소리를 이 줄부터 깔거나 끈다" },
            { typeof(FxReset), "지속 중인 효과를 원래대로 되돌린다" },
            { typeof(FxHold), "게임 순간에서 다음 단계를 시작 시각까지 기다리게 한다. 연출을 다 보여 준 뒤 다음으로 넘어가게 할 때" },
        };

        private static List<FxEffect> _samples;

        public static IReadOnlyList<FxCategory> Categories => CATEGORIES;

        /// <summary>
        /// 효과 추가 버튼에 띄울 짧은 설명을 구한다. 무엇이 보이는지와 어디에 쓰는지다.
        /// type을 사용하며, 설명 글을 반환한다. 없으면 빈 글이다.
        /// </summary>
        public static string DescriptionOf(Type type)
        {
            return DESCRIPTIONS.TryGetValue(type, out string text) ? text : "";
        }

        /// <summary>
        /// 갈래의 보이는 이름을 구한다.
        /// category를 사용하며, 한국어 이름을 반환한다.
        /// </summary>
        public static string CategoryName(FxCategory category)
        {
            switch (category)
            {
                case FxCategory.Camera: return "카메라";
                case FxCategory.Fade: return "밝기 전환";
                case FxCategory.Color: return "색 보정";
                case FxCategory.Lens: return "렌즈·필름";
                case FxCategory.Distort: return "왜곡·글리치";
                case FxCategory.Comic: return "만화";
                case FxCategory.Sound: return "소리";
                case FxCategory.Control: return "이전/현재 적용 효과 없애기";
                case FxCategory.Game: return "게임 흐름";
                default: return "블러·초점";
            }
        }

        /// <summary>
        /// 한 갈래의 효과 견본을 순서대로 돌려준다. 견본은 이름과 갈래를 읽는 데만 쓴다.
        /// category를 사용하며, 그 갈래의 견본 목록을 반환한다.
        /// </summary>
        public static List<FxEffect> Samples(FxCategory category)
        {
            if (_samples == null)
            {
                _samples = new List<FxEffect>();
                foreach (Type type in TYPES) _samples.Add((FxEffect)Activator.CreateInstance(type));
            }
            List<FxEffect> result = new List<FxEffect>();
            foreach (FxEffect sample in _samples)
            {
                if (sample.Category == category) result.Add(sample);
            }
            return result;
        }

        /// <summary>
        /// 견본과 같은 종류의 새 효과를 처음 값으로 만든다.
        /// sample을 사용하며, 새 효과를 반환한다.
        /// </summary>
        public static FxEffect Create(FxEffect sample)
        {
            return (FxEffect)Activator.CreateInstance(sample.GetType());
        }
    }
}
