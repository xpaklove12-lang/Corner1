using System;
using System.Collections.Generic;

namespace EyeMaze
{
    /// <summary>
    /// 대화창 없이 게임에서 일어나는 순간의 목록. 게임 코드가 GameFx.NoteMoment로 순간을 알리면 연출 표에서 그 순간의 열쇠로 연출을 찾는다.
    /// 순간마다 편집기에 보일 이름과 설명, 게임 이어가기를 쓸 수 있는지, 그 순간에 코드가 그리는 게임 장면을 둔다.
    /// </summary>
    public static class FxMoments
    {
        public const string KEY_PREFIX = "moment:";

        public const string CALL_MONOLOGUE_START = "call.monologue_start";
        public const string CALL_MONOLOGUE_END = "call.monologue_end";
        public const string CALL_DOOR = "call.door";
        public const string CALL_SIT = "call.sit";
        public const string CALL_LIE = "call.lie";
        public const string CALL_DIVE = "call.dive";
        public const string FLOW_LEAVE = "flow.leave";

        public const string RING_SCENE_START = "ring.scene_start";
        public const string RING_MAZE_BEAT = "ring.maze_beat";
        public const string RING_MAZE_LAYER = "ring.maze_layer";
        public const string RING_SOUL_APPEAR = "ring.soul_appear";
        public const string RING_ARRIVE = "ring.arrive";
        public const string RING_PUPIL_BREAK = "ring.pupil_break";
        public const string RING_MAZE_RIPPLE = "ring.maze_ripple";
        public const string RING_VOICE_START = "ring.voice_start";
        public const string RING_FRAGMENT_GET = "ring.fragment_get";
        public const string RING_FUSION_START = "ring.fusion_start";
        public const string RING_FUSION_SPIRAL = "ring.fusion_spiral";
        public const string RING_FUSION_MERGE = "ring.fusion_merge";
        public const string RING_FUSION_STAMP = "ring.fusion_stamp";
        public const string RING_RESEAL = "ring.reseal";
        public const string RING_TALK_FAIL = "ring.talk_fail";
        public const string RING_SCENE_FINISH = "ring.scene_finish";

        public const string END_SCENE_START = "end.scene_start";
        public const string END_RECORD_SAVE = "end.record_save";

        private const string GROUP_CALL = "도입부 (FacilityCall)";
        private const string GROUP_RING = "링 미로 (EyeMazeTest)";
        private const string GROUP_END = "끝 씬 (FacilityEnd)";

        /// <summary>
        /// 순간에 코드가 그리는 연출 하나. 편집기는 이 컴포넌트를 열린 씬에서 찾아 적힌 값 칸만 보인다.
        /// </summary>
        public class Part
        {
            public string Name { get; }
            public Type Component { get; }
            public string[] Fields { get; }
            public string[] Labels { get; }

            /// <summary>
            /// 게임 장면 하나를 만든다.
            /// name(보일 이름), component(그리는 컴포넌트 타입), fields("직렬화 필드 이름|보일 이름")를 사용하며, 속성을 정한다.
            /// </summary>
            public Part(string name, Type component, params string[] fields)
            {
                Name = name;
                Component = component;
                Fields = new string[fields.Length];
                Labels = new string[fields.Length];
                for (int i = 0; i < fields.Length; i++)
                {
                    string[] pieces = fields[i].Split('|');
                    Fields[i] = pieces[0];
                    Labels[i] = pieces.Length > 1 ? pieces[1] : pieces[0];
                }
            }
        }

        /// <summary>
        /// 순간 하나의 정보.
        /// </summary>
        public class Moment
        {
            public string Id { get; }
            public string Group { get; }
            public string Scene { get; }
            public string Name { get; }
            public string Description { get; }
            public bool CanHold { get; }
            public IReadOnlyList<Part> Parts { get; }
            public string Key => KEY_PREFIX + Id;

            /// <summary>
            /// 순간 하나를 만든다.
            /// id, group(편집기 목록 묶음), scene(그 순간이 있는 씬 이름), name, description, canHold(게임 이어가기를 쓰는지), parts(코드가 그리는 장면)를 사용하며, 속성을 정한다.
            /// </summary>
            public Moment(string id, string group, string scene, string name, string description, bool canHold, params Part[] parts)
            {
                Id = id;
                Group = group;
                Scene = scene;
                Name = name;
                Description = description;
                CanHold = canHold;
                Parts = parts;
            }
        }

        private static readonly Moment[] MOMENTS =
        {
            new Moment(CALL_MONOLOGUE_START, GROUP_CALL, "FacilityCall", "시작 독백 시작", "검은 화면에서 캡슐이 열리며 첫 독백 줄이 뜨기 전.", false,
                new Part("검은 화면과 첫 줄 기다림", typeof(OpeningMonologue), "_firstLineDelay|첫 줄까지 기다림(초)", "_gapBetweenLines|줄 사이 빈 시간(초)")),
            new Moment(CALL_MONOLOGUE_END, GROUP_CALL, "FacilityCall", "시작 독백 끝", "독백 마지막 줄을 넘겨 검은 화면이 걷히고 방 소리로 바뀔 때.", false,
                new Part("검은 화면이 걷힘", typeof(OpeningMonologue), "_fadeOutSeconds|검은 화면 걷히는 시간(초)")),
            new Moment(CALL_DOOR, GROUP_CALL, "FacilityCall", "상대 들어옴", "독백 뒤 쉬는 시간이 지나 문이 열릴 때.", false,
                new Part("문 열림과 들어오기", typeof(GameFlow), "_arriveDelaySeconds|독백 뒤 쉬는 시간(초)", "_doorSoundLeadSeconds|문 소리 앞당김(초)", "_arrivalDoorEnterAt|문이 이만큼 열리면 들어옴(0~1)")),
            new Moment(CALL_SIT, GROUP_CALL, "FacilityCall", "상대 자리에 앉음", "상대가 문 쪽에서 자리로 걸어와 나타나기 시작할 때.", false,
                new Part("문 쪽에서 자리로 옮기며 나타남", typeof(DeskView), "_enterOffset|출발 자리(앉은 자리 기준)", "_enterDuration|들어와 앉는 시간(초)")),
            new Moment(CALL_LIE, GROUP_CALL, "FacilityCall", "거짓말 순간 시작", "상대의 거짓말을 알아채 주변이 어두워지기 시작할 때.", false,
                new Part("주변이 어두워지고 얼굴로 다가감", typeof(DeskView), "_slowDarkness|가장 어두울 때 진하기", "_slowDarkenSeconds|어두워지는 시간(초)", "_slowPushSize|다가간 카메라 크기", "_slowPushSeconds|다가가는 시간(초)")),
            new Moment(CALL_DIVE, GROUP_CALL, "FacilityCall", "눈으로 파고듦", "거짓말 순간에 Space를 눌러 눈으로 확대하기 시작할 때.", true,
                new Part("눈으로 확대", typeof(GameFlow), "_zoomDuration|확대 시간(초)"),
                new Part("확대 끝 크기", typeof(DeskView), "_diveSize|눈으로 들어갈 때 마지막 크기")),
            new Moment(FLOW_LEAVE, GROUP_CALL, "FacilityCall", "씬을 떠남", "상담실 씬(도입부, 끝 씬)에서 다른 씬을 부르거나 기록 뒤 다음 씬으로, 또는 다시 하기로 화면이 어두워질 때.", false,
                new Part("화면이 어두워짐", typeof(SceneTransition), "_fadeSeconds|어두워지는 시간(초)")),

            new Moment(RING_SCENE_START, GROUP_RING, "EyeMazeTest", "씬 시작", "링 미로 씬이 열리고 어둠에서 밝아지기 시작할 때.", false),
            new Moment(RING_MAZE_BEAT, GROUP_RING, "EyeMazeTest", "미로 맺힘: 경계 박동", "새 미로가 맺히기 시작해 동공 경계가 박동할 때. 첫 미로와 스테이지가 바뀔 때 모두.", false,
                new Part("동공 경계 박동", typeof(RingMazeStageChange), "_appearDelaySeconds|파동 뒤 맺히기까지(초)", "_coreBeatSeconds|경계 박동 시간(초)", "_coreBeats|박동 횟수", "_coreBeatWidthScale|박동 때 굵기 배율", "_coreFadeSeconds|경계 진해지는 시간(초)")),
            new Moment(RING_MAZE_LAYER, GROUP_RING, "EyeMazeTest", "미로 층 하나 맺힘", "새 미로의 층이 하나 맺힐 때마다. 안쪽 층부터 차례로 일어난다.", false,
                new Part("층이 굵고 옅은 선에서 가늘고 짙은 선으로 맺힘", typeof(RingMazeStageChange), "_appearSeconds|층 하나 맺히는 시간(초)", "_appearWidthScale|처음 선 굵기 배율", "_layerInterval|층 사이 간격(초)")),
            new Moment(RING_SOUL_APPEAR, GROUP_RING, "EyeMazeTest", "영혼 나타남", "새 미로가 다 맺힌 뒤 영혼(빛)이 나타날 때.", false,
                new Part("영혼이 나타남", typeof(RingMazeStageChange), "_soulSeconds|영혼 나타나는 시간(초)"),
                new Part("영혼 나타나는 시간", typeof(RingMazePlayer), "_soulAppearSeconds|동공 닫힌 뒤 영혼 나타나는 시간(초)")),
            new Moment(RING_ARRIVE, GROUP_RING, "EyeMazeTest", "동공 도착", "영혼이 동공에 닿아 동공이 떨리고 금이 가기 시작할 때.", true,
                new Part("동공이 떨리고 금이 벌어지며 빨려 듦", typeof(RingMazePlayer), "_nextStageDelay|가운데에서 맥박치는 시간(초)", "_pullSeconds|동공으로 빨려 드는 시간(초)", "_arrivedPulse|맥박 폭")),
            new Moment(RING_PUPIL_BREAK, GROUP_RING, "EyeMazeTest", "동공 깨짐", "금이 다 벌어져 껍질 조각이 흩어지며 구슬이 드러날 때.", false,
                new Part("껍질 조각이 흩어지며 구슬이 드러남", typeof(PupilSeal), "_breakSeconds|깨지는 시간(초)", "_breakSwell|깨질 때 부푸는 폭")),
            new Moment(RING_MAZE_RIPPLE, GROUP_RING, "EyeMazeTest", "옛 미로 흩어짐(파동)", "동공이 깨지는 순간 파동이 퍼지며 옛 미로 선이 먼지로 흩어질 때.", true,
                new Part("동공에서 파동이 퍼짐", typeof(RingMazeStageChange), "_rippleSeconds|파동 퍼지는 시간(초)", "_rippleWidthScale|파동 굵기 배율", "_rippleAlpha|파동 진하기"),
                new Part("옛 미로 선이 먼지로 흩어짐", typeof(RingMazeStageChange), "_dustPerLength|먼지 알갱이 수(길이 1마다)", "_dustLineFadeSeconds|옛 선 사라지는 시간(초)", "_dustSeconds|먼지 남는 시간(초)", "_dustSpeed|먼지 흩어지는 빠르기", "_dustFall|먼지 가라앉는 정도", "_dustSizeScale|먼지 크기 배율")),
            new Moment(RING_VOICE_START, GROUP_RING, "EyeMazeTest", "마음의 목소리 시작", "깨진 동공에서 속마음 글이 나와 떠다니기 시작할 때.", false,
                new Part("속마음 글이 나와 떠다님", typeof(PupilVoice), "_lineInterval|줄 사이 간격(초)", "_emergeSeconds|한 줄이 나오는 시간(초)", "_orbitRadius|떠다니는 원 반지름", "_orbitSpeed|도는 빠르기(초당 도)", "_bob|출렁이는 폭", "_lineSize|글 크기"),
                new Part("구슬이 조각 크기로 줄어 일렁임", typeof(PupilVoice), "_readDelay|대화창 올라오기까지(초)", "_shrinkSeconds|구슬이 줄어드는 시간(초)", "_fragmentSize|조각 크기", "_wobbleScale|일렁임 크기 폭", "_wobbleAngle|일렁임 기울기(도)", "_wobbleSpeed|일렁임 빠르기")),
            new Moment(RING_FRAGMENT_GET, GROUP_RING, "EyeMazeTest", "조각 얻기", "조각 설명 대화창을 넘긴 뒤 날아간 조각이 파편 칸에 닿아 칸이 채워질 때.", false,
                new Part("목소리가 옅어지고 조각이 칸으로 날아감", typeof(PupilVoice), "_voiceFadeSeconds|글 사라지는 시간(초)", "_compressSeconds|구슬 압축 시간(초)", "_flySeconds|칸까지 날아가는 시간(초)", "_flyArc|날아가는 길 휘는 높이"),
                new Part("칸이 커졌다 돌아옴", typeof(PupilVoice), "_fillPopScale|칸 커지는 배율", "_fillPopSeconds|칸 돌아오는 시간(초)")),
            new Moment(RING_FUSION_START, GROUP_RING, "EyeMazeTest", "조합 시작", "세트가 다 모여 조각들이 파편 칸에서 나와 눈 테두리에 놓일 때.", false,
                new Part("조각들이 테두리에 놓이고 궤적이 그려짐", typeof(FragmentFusion), "_rimRadius|테두리 반지름", "_gatherSeconds|테두리까지 오는 시간(초)", "_pieceSize|조각 크기", "_pathWidth|궤적 두께"),
                new Part("합칠 조각들의 목소리가 떠다님", typeof(PupilVoice), "_chorusInterval|줄 사이 간격(초)", "_chorusRadius|떠다니는 원 반지름", "_chorusSize|글 크기")),
            new Moment(RING_FUSION_SPIRAL, GROUP_RING, "EyeMazeTest", "조합 소용돌이", "스페이스를 눌러 조각들이 궤적을 따라 돌며 가운데로 모일 때.", false,
                new Part("조각들이 소용돌이치며 모임", typeof(FragmentFusion), "_spiralSeconds|합쳐지기까지 시간(초)", "_spiralTurns|도는 바퀴 수", "_spiralEndScale|가운데 닿을 때 크기", "_spiralGlow|빛나는 정도")),
            new Moment(RING_FUSION_MERGE, GROUP_RING, "EyeMazeTest", "조합 합쳐짐", "조각들이 합쳐져 결론 구슬이 번쩍이며 부풀고 충격파가 퍼질 때.", true,
                new Part("결론 구슬이 부풀고 충격파가 퍼짐", typeof(FragmentFusion), "_mergeSeconds|번쩍이며 맺히는 시간(초)", "_swell|부푸는 폭", "_resultSize|결론 구슬 크기", "_shockRadius|충격파 반지름", "_shockSeconds|충격파 시간(초)", "_shockWidth|충격파 두께")),
            new Moment(RING_FUSION_STAMP, GROUP_RING, "EyeMazeTest", "결론 새김 시작", "결론 문장이 한 글자씩 새겨지기 시작할 때.", false,
                new Part("결론 문장이 한 글자씩 새겨짐", typeof(FragmentFusion), "_secondsPerChar|한 글자 새기는 시간(초)", "_conclusionSize|결론 글 크기", "_glyphStartScale|글자 처음 크기 배율", "_glyphSettleSeconds|글자 내려앉는 시간(초)", "_releaseSeconds|넘길 때 사라지는 시간(초)")),
            new Moment(RING_RESEAL, GROUP_RING, "EyeMazeTest", "다시 봉인", "빈 동공에 다음 기억이 봉인되며 껍질 조각이 돌아와 맞물릴 때.", false,
                new Part("껍질 조각이 돌아와 맞물리고 금이 닫힘", typeof(PupilSeal), "_shardReturnSeconds|조각 돌아오는 시간(초)", "_crackCloseSeconds|금 닫히는 시간(초)", "_coreGrowSeconds|파편 맺히는 시간(초)", "_coreSwell|파편 부푸는 폭")),
            new Moment(RING_TALK_FAIL, GROUP_RING, "EyeMazeTest", "실패 선택", "내담자에게 들키는 선택지를 고른 순간. 목소리가 깨지고 눈이 동요한다.", false,
                new Part("떠다니던 목소리가 붉게 떨다 깨짐", typeof(PupilVoice), "_shatterShakeSeconds|떠는 시간(초)", "_shatterShake|떠는 폭", "_shatterBreakSeconds|흩어지는 시간(초)", "_shatterDistance|흩어지는 거리"),
                new Part("홍채가 붉어지며 흔들리고 부정적인 말이 쌓임", typeof(EyePanic), "_tintSeconds|홍채 물드는 시간(초)", "_shakeAmount|흔들림 폭", "_shakeSpeed|흔들림 빠르기", "_spawnInterval|말 생기는 간격(초)", "_popSeconds|말 커지는 시간(초)"),
                new Part("놀란 얼굴과 들킨 얼굴", typeof(PanicFace), "_shockDelay|놀란 얼굴까지(초)", "_shockSeconds|놀란 얼굴 나타나는 시간(초)", "_caughtSeconds|들킨 얼굴로 바뀌는 시간(초)")),
            new Moment(RING_SCENE_FINISH, GROUP_RING, "EyeMazeTest", "끝 씬으로 넘어감", "마지막 대화까지 끝나 화면이 어두워지며 다음 씬을 부를 때.", false,
                new Part("화면이 어두워짐", typeof(SceneTransition), "_fadeSeconds|어두워지는 시간(초)")),

            new Moment(END_SCENE_START, GROUP_END, "FacilityEnd", "씬 시작", "끝 씬이 열릴 때.", false),
            new Moment(END_RECORD_SAVE, GROUP_END, "FacilityEnd", "기록 저장", "상담 기록을 다 쓰고 저장할 때.", false),
        };

        public static IReadOnlyList<Moment> All => MOMENTS;

        /// <summary>
        /// 순간 id를 연출 표의 열쇠로 바꾼다.
        /// id를 사용하며, 앞에 순간 표시를 붙인 열쇠를 반환한다.
        /// </summary>
        public static string KeyOf(string id)
        {
            return KEY_PREFIX + id;
        }

        /// <summary>
        /// 연출 표의 열쇠가 순간의 열쇠인지 본다.
        /// key를 사용하며, 순간 표시로 시작하면 true를 반환한다.
        /// </summary>
        public static bool IsMomentKey(string key)
        {
            return !string.IsNullOrEmpty(key) && key.StartsWith(KEY_PREFIX, StringComparison.Ordinal);
        }

        /// <summary>
        /// 열쇠나 id로 순간을 찾는다.
        /// keyOrId를 사용하며, 찾은 순간을, 없으면 null을 반환한다.
        /// </summary>
        public static Moment Find(string keyOrId)
        {
            if (string.IsNullOrEmpty(keyOrId)) return null;
            string id = IsMomentKey(keyOrId) ? keyOrId.Substring(KEY_PREFIX.Length) : keyOrId;
            foreach (Moment moment in MOMENTS)
            {
                if (moment.Id == id) return moment;
            }
            return null;
        }

        /// <summary>
        /// 편집기 목록에 보일 순간 이름을 만든다. 순간 열쇠가 아니면 받은 글을 그대로 쓴다.
        /// key를 사용하며, 보일 이름을 반환한다.
        /// </summary>
        public static string DisplayName(string key)
        {
            Moment moment = IsMomentKey(key) ? Find(key) : null;
            if (moment != null) return moment.Name;
            return IsMomentKey(key) ? "(없어진 순간) " + key.Substring(KEY_PREFIX.Length) : key;
        }
    }
}
