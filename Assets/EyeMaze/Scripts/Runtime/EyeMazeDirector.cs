using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

namespace EyeMaze
{
    /// <summary>
    /// 만남 화면의 흐름: 시작 대화 → 미로 스테이지(미로 탐색, 기억 파편 모으기, 문 앞과 파편 뒤의 대화) → 더 깊은 층 → 심연.
    /// 미로 스테이지에서는 대화 CSV의 trigger 장면이 문에 막힘, 파편 읽기, 새 층, 부담감을 계기로 나온다.
    /// Play 모드에서는 WASD / 방향키 / 왼쪽 스틱으로 이동하고, 1~4로 대화를 고르고, R로 처음부터 한다.
    /// 대화는 지금 손님의 대화 CSV(ClientCase.DialogueCsv)에서 읽는다.
    /// 에디트 모드에서는 디렉터 인스펙터의 버튼으로 같은 조작을 한다.
    /// </summary>
    [ExecuteAlways]
    public class EyeMazeDirector : MonoBehaviour
    {
        public enum Mode { Talk, Gaze, Ending }

        /// <summary>단서 칸의 열쇠를 사용했을 때의 결과</summary>
        public enum KeyUseResult { NoLock, Wrong, Right }

        // 칸 단위 이동의 한 걸음 방향
        private enum GridStep { None, In, Out, Ccw, Cw }

        // 기본 후보를 F6 자물쇠 맞춤으로 지정
        private const int BLINK_DEFAULT_PRESET_INDEX = 1;
        /// <summary>공용 문구의 손님 이름 칸</summary>
        private const string CLIENT_VAR = "client";
        /// <summary>공용 문구의 손님 3인칭 칸</summary>
        private const string CLIENT_PRONOUN_VAR = "client_pron";
        /// <summary>단서를 다 모은 잠긴 문에 막혔을 때의 계기. 뒤에 문을 여는 플래그가 붙는다</summary>
        private const string TRIGGER_GATE = "gate:";
        /// <summary>단서가 모자란 잠긴 문에 처음 막혔을 때의 계기</summary>
        private const string TRIGGER_GATE_WAIT = "gate_wait:";
        /// <summary>단서가 모자란 잠긴 문에 막힐 때마다 화면 가운데에 띄울 내담자에 대한 의문. 뒤에 문을 여는 플래그가 붙는다</summary>
        private const string TRIGGER_GATE_QUESTION = "gate_question:";
        /// <summary>잠긴 문을 계속 밀어 부담감이 올랐을 때의 계기</summary>
        private const string TRIGGER_GATE_PUSH = "gate_push:";
        /// <summary>파편을 주웠을 때의 계기. 뒤에 파편 플래그가 붙는다</summary>
        private const string TRIGGER_PICKUP = "pickup:";
        /// <summary>새 층에 처음 들어섰을 때의 계기. 뒤에 층 번호가 붙는다</summary>
        private const string TRIGGER_LAYER = "layer:";
        /// <summary>부담감이 정해 둔 값에 닿았을 때의 계기. 뒤에 0~1 값이 붙는다</summary>
        private const string TRIGGER_BURDEN = "burden:";
        /// <summary>잠긴 문에 막힌 것을 기다리는 줄에 넣을 때 쓰는 내부 표시. 꺼낼 때 gate나 gate_wait로 바뀐다</summary>
        private const string PENDING_APPROACH = "approach:";
        /// <summary>두 열쇠를 조합할 때의 계기. 뒤에 두 단서 플래그를 +로 이어 붙인다(순서 상관없음)</summary>
        private const string TRIGGER_COMBINE = "combine:";

        // 손님에게 그 감정의 눈 표현이 없을 때 쓰는 기본 표현
        private static readonly EmotionLook DEFAULT_EMOTION_LOOK = new EmotionLook();

        [Header("연결")]
        [SerializeField, FormerlySerializedAs("maze")] private IrisMaze _maze;
        [SerializeField, FormerlySerializedAs("cursor")] private GazeCursor _cursor;
        [SerializeField, FormerlySerializedAs("person")] private Person _person;
        [Tooltip("동공 한가운데의 가장 반짝이는 파편")]
        [SerializeField, FormerlySerializedAs("core")] private CoreFragment _core;
        [Tooltip("키 입력을 받을지. 필드 화면에 있을 땐 GameFlow가 끈다")]
        [SerializeField, FormerlySerializedAs("acceptInput")] private bool _acceptInput = true;
        [Tooltip("플래그 목록 (Data/Flags.csv). condition이 있는 계산 플래그를 여기서 읽는다")]
        [SerializeField] private TextAsset _flagsCsv;
        [Tooltip("공용 문구 표 (Data/Loc/UI.csv). 안내/시스템 문구를 여기서 읽는다")]
        [SerializeField] private TextAsset _stringsCsv;
        // 회상 대본과 회상 재생기 연결 추가
        [Tooltip("회상 대본 (Data/Flashbacks.csv). Flags.csv와 같은 때에 읽는다")]
        [SerializeField] private TextAsset _flashbacksCsv;
        [Tooltip("파편 회상을 재생하는 회상 화면. 비우면 모든 파편이 글로 나온다")]
        [SerializeField] private FlashbackPlayer _flashback;

        [Header("상태")]
        [SerializeField, FormerlySerializedAs("mode")] private Mode _mode = Mode.Talk;
        [Tooltip("지금 대화 장면 id (대화 CSV의 node)")]
        [SerializeField] private string _currentNodeId;
        [Tooltip("지나온 장면 id들. '다른 질문을 해볼까요?'를 고르면 하나씩 되돌아간다")]
        [SerializeField] private List<string> _nodeHistory = new List<string>();
        [SerializeField, FormerlySerializedAs("message"), TextArea(2, 5)] private string _message;
        [SerializeField, FormerlySerializedAs("inAbyss")] private bool _inAbyss;

        [Header("이야기")]
        [Tooltip("첫 노드가 아닐 때 맨 마지막에 보이는 공통 선택지. 고르면 첫 노드로 돌아간다")]
        [SerializeField, TextArea(1, 2)] private string _returnText = "다른 이야기를 해볼까요?";
        [Tooltip("공통 선택지를 고른 뒤 보이는 문구")]
        [SerializeField, TextArea(1, 2)] private string _returnMessage = "화제를 돌렸다.";
        [SerializeField, FormerlySerializedAs("introMessage"), TextArea(2, 4)] private string _introMessage = "은재는 석 달째 말을 하지 않았다. 눈을 들여다보면 마음속으로 들어갈 수 있다.";
        [SerializeField, TextArea(2, 4)] private string _firstGuide = "Space를 누르면 은재의 눈을 들여다본다.";
        [SerializeField, TextArea(2, 4)] private string _againGuide = "다시 마주 앉았다. Space를 누르면 눈을 들여다본다.";
        [SerializeField, FormerlySerializedAs("idleSituation"), TextArea(2, 4)] private string _idleSituation = "은재가 조용히 나를 바라보고 있다.";
        [SerializeField, FormerlySerializedAs("endingText"), TextArea(3, 6)] private string _endingText;
        [Tooltip("미로를 지나 동공(심연)에 들어섰을 때")]
        [SerializeField, FormerlySerializedAs("abyssMessage"), TextArea(1, 3)] private string _abyssMessage = "그녀의 마음 속 심연에 들어왔다.\n가장 깊은 곳에서 무언가가 반짝인다.";

        [Header("미로 스테이지")]
        [Tooltip("미로를 움직이는 동안 한마디나 안내 글이 대화 칸에 머무는 기본 시간(초)")]
        [SerializeField] private float _barkBaseSeconds = 2f;
        [Tooltip("그 글의 글자 하나마다 더 머무는 시간(초)")]
        [SerializeField] private float _barkSecondsPerChar = 0.08f;

        [Header("결말")]
        [Tooltip("이 손님의 결말들. 파편에 닿거나, 신뢰가 바닥나거나, 특정 선택지를 고르면 끝난다")]
        [SerializeField, FormerlySerializedAs("endings")] private List<EndingDef> _endings = new List<EndingDef>();
        [Tooltip("파편에 닿았을 때 이 신뢰 이상 + 열쇠 파편을 모았으면 truth, 아니면 half 엔딩")]
        [SerializeField, FormerlySerializedAs("truthTrust")] private int _truthTrust = 3;
        [Tooltip("진짜 결말에 꼭 필요한 기억 파편 (없으면 신뢰만 봄). 케이스를 불러오면 회차 CSV의 key_flag로 찾은 파편으로 바뀐다")]
        [SerializeField, FormerlySerializedAs("keyFragment")] private MemoryFragment _keyFragment;
        [Tooltip("신뢰가 이 값 이하로 떨어지면 leave 엔딩 (그 사람이 떠남)")]
        [SerializeField, FormerlySerializedAs("leaveTrust")] private int _leaveTrust = -2;
        [Tooltip("부담감이 이 값(0~1)에 닿으면 leave 엔딩. 케이스를 불러오면 회차 CSV의 burden_limit으로 바뀐다")]
        [SerializeField, Range(0.01f, 1f)] private float _burdenLimit = 1f;
        [Tooltip("지금 진행 중인 엔딩 id")]
        [SerializeField, FormerlySerializedAs("currentEnding")] private string _currentEnding;
        // 케이스의 회차 CSV에서 읽은 열쇠 파편 Flag ID (비면 파편 조건 없음)
        private string _keyFlag = "";

        [Header("상담 케이스")]
        [Tooltip("지금 눈 속에 불러온 손님")]
        [SerializeField, FormerlySerializedAs("activeCase")] private ClientCase _activeCase;

        [Header("이동")]
        [Tooltip("초당 이동 거리")]
        [SerializeField, FormerlySerializedAs("moveSpeed")] private float _moveSpeed = 1.6f;
        [Tooltip("클수록 즉각적으로 출발/정지")]
        [SerializeField, FormerlySerializedAs("acceleration")] private float _acceleration = 10f;
        [Tooltip("벽과의 최소 간격")]
        [SerializeField, FormerlySerializedAs("wallMargin")] private float _wallMargin = 0.07f;
        [Tooltip("에디트 모드에서 버튼 한 번에 움직이는 거리")]
        [SerializeField, FormerlySerializedAs("editNudge")] private float _editNudge = 0.2f;
        [Tooltip("켜면 통로 입구를 살짝 빗나가도 입구 쪽으로 비켜 들어가고, 벽에 비스듬히 밀면 벽을 따라 제 속도로 미끄러진다")]
        [SerializeField] private bool _cornerAssist;
        [Tooltip("입구 쪽으로 비켜 주는 거리. 시선이 칸 경계에서 이만큼 안에 있으면 옆 칸의 열린 입구로 비켜 간다")]
        [SerializeField, Min(0f)] private float _cornerAssistDistance = 0.12f;
        [Tooltip("벽을 따라 미끄러질 때, 입력 중 벽을 따라가는 성분이 이 비율 이상이면 제 속도로 미끄러진다")]
        [SerializeField, Range(0f, 1f)] private float _slideMinRatio = 0.2f;
        [Tooltip("칸 단위 이동 설정. 폭발 미로처럼 다른 곳이 설정을 넘겨주면 그쪽 값을 쓴다")]
        [SerializeField] private GridMoveSettings _grid = new GridMoveSettings();

        [Header("눈 깜빡임")]
        [Tooltip("들여다보는 동안 몇 초마다 눈을 깜빡이는지 (0이면 깜빡이지 않음)")]
        // 깜빡임 주기 기본값을 8초로 조정
        [SerializeField] private float _blinkInterval = 8f;
        // 깜빡임 시간과 회전 방식을 비교할 수 있는 연출 후보 목록으로 교체
        [Tooltip("깜빡임 연출 후보 목록. 쓸 후보는 아래 번호로 고른다")]
        [SerializeField] private BlinkTurnPreset[] _blinkPresets = CreateDefaultBlinkPresets();
        // 자동 깜빡임 기본값을 F6 후보로 지정
        [Tooltip("시간 경과 깜빡임에 쓸 후보 번호 (0부터). 1은 F6 후보")]
        [SerializeField] private int _blinkPresetIndex = BLINK_DEFAULT_PRESET_INDEX;
        // 벽 변화 연출 설정 추가
        [SerializeField] private MazeWallChangeEffect _wallChange = new MazeWallChangeEffect();
        [SerializeField, FormerlySerializedAs("blinkAmount"), Range(0f, 1f)] private float _blinkAmount;
        // 회전량을 칸 단위로 바꾸고 누적 각도 제한과 뜬 직후 유예 추가
        [Tooltip("깜빡임 한 번에 미로가 도는 최소 칸 수")]
        [SerializeField] private int _blinkTurnMinSectors = 1;
        [Tooltip("깜빡임 한 번에 미로가 도는 최대 칸 수")]
        [SerializeField] private int _blinkTurnMaxSectors = 2;
        [Tooltip("처음 방향에서 벗어날 수 있는 최대 각도(도). 넘게 되면 반대로 돈다")]
        [SerializeField] private float _blinkTurnLimitDeg = 45f;
        [Tooltip("눈을 뜬 직후 이동 입력을 받지 않는 시간(초)")]
        [SerializeField] private float _blinkRecoverSeconds = 0.2f;

        [Header("파편 읽은 뒤")]
        [Tooltip("파편을 다 읽고 나면 지금 층을 뺀 나머지 층의 벽을 무작위로 다시 만든다 (멈춰 있는 동안 길을 외우지 못하게)")]
        [SerializeField, FormerlySerializedAs("respawnMazeAfterReading")] private bool _respawnMazeAfterReading = true;
        // 회상을 본 파편 자리의 표시 색 추가
        [Tooltip("회상을 본 파편 자리(기억의 자리)에 남는 표시 색")]
        [SerializeField] private Color _seenMarkColor = new Color(0.6f, 0.95f, 1f, 0.45f);

        [Header("숨은 벽")]
        [Tooltip("손님의 의심이 풀렸을 때 숨은 벽이 다 나타나기까지 걸리는 시간(초)")]
        [SerializeField] private float _hiddenWallRevealSeconds = 0.6f;

        [Header("부담감")]
        [Tooltip("지금 부담감 (0~1). 들여다보는 동안 차오르고, 가득 차면 leave 엔딩이 된다")]
        [SerializeField, Range(0f, 1f)] private float _burden;
        [Tooltip("신뢰 0일 때 0에서 가득까지 걸리는 들여다보기 시간(초)")]
        [SerializeField] private float _burdenFillSeconds = 85.8f;
        [Tooltip("신뢰 1당 늘어나는 시간(초)")]
        [SerializeField] private float _burdenSecondsPerTrust = 17.2f;
        [Tooltip("좋은 말을 처음 했을 때 줄어드는 양")]
        [SerializeField, Range(0f, 1f)] private float _burdenRelief = 0.25f;
        // 안 좋은 말을 했을 때 늘어나는 양 추가
        [Tooltip("안 좋은 말을 했을 때 늘어나는 양")]
        [SerializeField, Range(0f, 1f)] private float _burdenWrongChoice = 0.1f;
        [Tooltip("가득 찼을 때 엔딩 앞에 보이는 한 줄. '은재'는 지금 손님 이름으로 바뀐다")]
        [SerializeField, TextArea(1, 3)] private string _burdenEndLine = "은재가 시선을 피했다. 더는 마주 보기 힘든 것 같다.";
        // 휴식 신호를 보고 쉬어 주었을 때의 감소량, 문구, 눈 연출 추가
        [Tooltip("휴식 신호를 보고 쉬어 준 뒤 돌아왔을 때 줄어드는 양")]
        [SerializeField, Range(0f, 1f)] private float _burdenRestRelief = 0.4f;
        [Tooltip("쉬어 주고 돌아왔을 때 보이는 문구. '은재'는 지금 손님 이름으로 바뀐다")]
        [SerializeField, TextArea(1, 3)] private string _restReturnMessage = "은재의 얼굴이 조금 편해졌다.\n(부담이 줄었다.)";
        [SerializeField] private ClientTearCue _tearCue = new ClientTearCue();

        // 벽 부딪힘 밀려남 설정
        [Header("벽 부딪힘")]
        // 부딪힘 부담감 증가를 툴팁에서 뺌
        [Tooltip("켜면 벽이나 잠긴 문에 세게 부딪혔을 때 밀려남, 지지직 연출, 번쩍임이 일어난다. 끄면 기존처럼 멈추거나 미끄러지기만 한다")]
        [SerializeField] private bool _bumpEnabled;
        [Tooltip("반응하는 최소 벽 쪽 속도 (초당 거리). 이보다 느리게 닿거나 벽을 따라 미끄러지면 반응하지 않는다")]
        [SerializeField] private float _bumpMinSpeed = 0.8f;
        [Tooltip("벽에서 밀려나는 거리. 통로 폭(약 0.21)의 절반 이하를 권장한다")]
        [SerializeField] private float _knockbackDistance = 0.09f;
        [Tooltip("밀려나는 데 걸리는 시간(초). 이 동안 이동 입력을 받지 않는다")]
        [SerializeField] private float _knockbackSeconds = 0.18f;
        [Tooltip("한 번 부딪힌 뒤 다시 부딪힘으로 치기까지 기다리는 시간(초)")]
        [SerializeField] private float _bumpCooldown = 0.45f;
        // 부딪힘마다 오르던 부담감을 잠긴 문 반복 접촉 설정으로 바꿈
        [Tooltip("부담감이 오르는 잠긴 문 접촉 횟수")]
        [SerializeField] private int _gatePushCount = 3;
        [Tooltip("접촉 횟수를 세는 제한 시간(초). 첫 접촉 뒤 이 시간이 지나면 다시 센다")]
        [SerializeField] private float _gatePushWindow = 10f;
        [Tooltip("새 접촉으로 세기 위해 문에서 떨어져 있어야 하는 시간(초)")]
        [SerializeField] private float _gatePushGap = 0.4f;
        [Tooltip("횟수에 닿았을 때 오르는 부담감 (0~1)")]
        [SerializeField, Range(0f, 1f)] private float _gatePushBurden = 0.1f;
        [Tooltip("부딪혔을 때 미로가 지지직 흐려지는 시간(초)")]
        [SerializeField] private float _glitchSeconds = 0.3f;
        [Tooltip("미로 초점이 가장 크게 떨어지는 양. 0이면 지지직 연출이 없다")]
        [SerializeField, Range(0f, 1f)] private float _glitchStrength = 0.6f;
        [Tooltip("초당 초점이 튀는 횟수")]
        [SerializeField] private float _glitchRate = 20f;

        // 감정 상태와 감정 전환 연출 설정 추가
        [Header("감정")]
        [Tooltip("지금 손님의 감정. 상담을 시작하면 손님의 시작 감정이 되고, 선택지의 emotion 값으로 바뀐다")]
        [SerializeField] private ClientEmotion _emotion = ClientEmotion.Calm;
        [Tooltip("눈 표현이 바뀌는 시간(초)")]
        [SerializeField] private float _emotionEyeSeconds = 1f;
        [Tooltip("시선 피함으로 동공이 비켜날 수 있는 최대 거리")]
        [SerializeField] private float _gazeShiftMax = 0.05f;

        [Header("연출")]
        [SerializeField, FormerlySerializedAs("talkWallAlpha"), Range(0f, 1f)] private float _talkWallAlpha = 0.22f;
        [SerializeField, FormerlySerializedAs("startRing")] private int _startRing;
        [SerializeField, FormerlySerializedAs("startSector")] private int _startSector = 4;
        [SerializeField, FormerlySerializedAs("bumpFlash")] private float _bumpFlash;
        [Tooltip("시선(플레이어) 색. 흑백 화면에서 눈에 띄도록 붉은색")]
        [SerializeField, FormerlySerializedAs("cursorColor")] private Color _cursorColor = new Color(1f, 0.25f, 0.25f, 1f);
        [Tooltip("벽에 부딪혔을 때 번쩍이는 색")]
        [SerializeField, FormerlySerializedAs("bumpColor")] private Color _bumpColor = Color.white;

        [NonSerialized] private Vector2 _velocity;
        [NonSerialized] private float _blinkPhase = -1f;
        [NonSerialized] private float _blinkElapsed;
        // 미로 누적 회전각과 이번 깜빡임의 회전량 추가
        [NonSerialized] private float _mazeTurnDeg;
        [NonSerialized] private float _blinkTurnFrom;
        [NonSerialized] private float _blinkTurnDelta;
        // 화면 회전 진행 상태와 재생 중인 후보, 층 목록 추가
        [NonSerialized] private bool _blinkTurning;
        [NonSerialized] private MazeLayer[] _blinkLayers = Array.Empty<MazeLayer>();
        // 지난 프레임에 의심이 풀려 있었는지. 풀리는 순간 숨은 벽을 번쩍이는 데 쓴다.
        [NonSerialized] private bool _doubtWasCleared;
        // 테스트용으로 정한 상처 단계. 음수면 주운 파편 수를 따른다.
        [NonSerialized] private int _stageOverride = -1;
        [NonSerialized] private BlinkTurnPreset _activePreset;
        [NonSerialized] private float _blinkOpenFrom;
        // 눈을 뜬 직후 입력 유예 시간 추가
        [NonSerialized] private float _blinkRecoverT;
        // 눈꺼풀 값을 전달할 눈 그림 참조 추가
        [NonSerialized] private EyeVisual _eye;
        // 이번 이동에서 막힌 축과 방향(+1 바깥쪽/반시계, -1 안쪽/시계, 0 막히지 않음)
        [NonSerialized] private int _hitRadial;
        [NonSerialized] private int _hitTangent;
        // 밀려나는 방향(x 바깥쪽, y 반시계), 경과 시간(음수면 밀려나지 않는 중), 남은 대기 시간
        [NonSerialized] private Vector2 _knockbackDir;
        [NonSerialized] private float _knockbackT = -1f;
        [NonSerialized] private float _bumpCooldownT;
        // 잠긴 문 접촉 횟수, 첫 접촉 뒤 지난 시간, 마지막으로 막힌 뒤 지난 시간
        [NonSerialized] private int _gatePushes;
        [NonSerialized] private float _gatePushWindowT;
        [NonSerialized] private float _gateIdleT;
        // 초점 요동 중인지, 남은 시간, 요동 전 초점, 다음 무작위 값까지 남은 시간, 지금 무작위 값
        [NonSerialized] private bool _glitching;
        [NonSerialized] private float _glitchT;
        [NonSerialized] private float _glitchBaseFocus = 1f;
        [NonSerialized] private float _glitchSampleT;
        [NonSerialized] private float _glitchNoise;
        [NonSerialized] private int _lastLayer = -1;
        [NonSerialized] private int _heartIndex;
        [NonSerialized] private List<string> _endingLines;
        [NonSerialized] private readonly HashSet<string> _usedOptions = new HashSet<string>();
        [NonSerialized] private bool _reading;
        // 파편을 읽은 뒤의 벽 변화 연출 경과 시간(음수면 재생 중 아님)
        [NonSerialized] private float _respawnEffectT = -1f;
        // 미로 스테이지 진행 상태, 이미 나온 계기, 기다리는 계기, 한마디 표시 상태
        [NonSerialized] private bool _mazeStage;
        [NonSerialized] private readonly HashSet<string> _firedTriggers = new HashSet<string>();
        [NonSerialized] private readonly List<string> _pendingTriggers = new List<string>();
        [NonSerialized] private float _barkT;
        [NonSerialized] private string _barkText;
        // 읽는 중인 새 파편과, 줍기 전과 읽은 뒤에 이야기를 꺼낼 수 있던 문
        [NonSerialized] private MemoryFragment _pickedFragment;
        [NonSerialized] private readonly HashSet<string> _readyGatesBefore = new HashSet<string>();
        [NonSerialized] private readonly HashSet<string> _readyGatesNow = new HashSet<string>();
        [NonSerialized] private bool _gateHintPending;
        // 자물쇠에 끼워 쓴 열쇠, 맞는 열쇠를 끼우는 연출을 기다리는 중인지, 자동 문 앞 대화 중인지, 그 대화가 끝날 때 켤 문 플래그
        [NonSerialized] private readonly HashSet<string> _consumedClues = new HashSet<string>();
        // 조합으로 만든 열쇠와 그 색, 단서 칸에 보일 단서 목록과 플래그별 파편
        [NonSerialized] private readonly List<string> _madeKeys = new List<string>();
        [NonSerialized] private readonly Dictionary<string, Color> _madeKeyColors = new Dictionary<string, Color>();
        [NonSerialized] private readonly List<string> _clueList = new List<string>();
        [NonSerialized] private readonly Dictionary<string, MemoryFragment> _fragmentByFlag = new Dictionary<string, MemoryFragment>();
        // 조합 대화의 장면과 두 단서
        [NonSerialized] private DialogueScript.Node _combineNode;
        [NonSerialized] private string _combineA;
        [NonSerialized] private string _combineB;
        [NonSerialized] private bool _keyTalkPending;
        [NonSerialized] private bool _autoTalk;
        [NonSerialized] private readonly List<string> _deferredFlags = new List<string>();
        // 파편을 주운 뒤 대화 칸에 차례로 띄울 조사 글
        [NonSerialized] private readonly Queue<string> _lineQueue = new Queue<string>();
        // 마지막으로 막힌 잠긴 문과, 지금 의문 문장을 띄우고 있는 문
        [NonSerialized] private MazeGate _lastBlockedGate;
        [NonSerialized] private MazeGate _questionGate;
        [NonSerialized] private float _readT;
        [NonSerialized] private bool _typingPrev;
        [NonSerialized] private readonly List<ChoiceView> _choices = new List<ChoiceView>();
        // 여러 줄 결과를 한 줄씩 넘기는 상태
        [NonSerialized] private readonly List<string> _responseLines = new List<string>();
        [NonSerialized] private int _responseIndex;
        [NonSerialized] private string _pendingGoto;
        [NonSerialized] private int _responseDoneFrame = -1;
        // 화면에 보이는 선택지의 CSV 순번 목록 추가
        [NonSerialized] private readonly List<int> _visibleChoiceIndices = new List<int>();
        // 휴식 신호, 대사 표시, 승낙 상태 추가
        [NonSerialized] private bool _restRequested;
        [NonSerialized] private bool _restAccepted;
        [NonSerialized] private string _restLine;
        [NonSerialized] private Pupil _pupil;
        // 마지막으로 상황 문구를 대화 기록에 남긴 장면 추가
        [NonSerialized] private DialogueScript.Node _loggedNode;
        // 눈 표현 전환의 시작, 목표, 지금 값과 경과 시간(음수면 전환 중 아님)
        [NonSerialized] private readonly EmotionLook _lookFrom = new EmotionLook();
        [NonSerialized] private readonly EmotionLook _lookTo = new EmotionLook();
        [NonSerialized] private readonly EmotionLook _lookNow = new EmotionLook();
        [NonSerialized] private float _lookT = -1f;
        // 시선 피함 적용 비율
        [NonSerialized] private float _gazeShiftWeight = 1f;
        // 시선이 칸을 벗어날 때까지 줍지 않는 새로 나타난 파편
        [NonSerialized] private readonly List<MemoryFragment> _pickupWait = new List<MemoryFragment>();
        // 칸 단위 이동: 걸음 진행(음수면 멈춤), 출발과 도착 위치, 도착하면 심연에 들어가는지
        [NonSerialized] private float _gridStepT = -1f;
        [NonSerialized] private float _gridFromR;
        [NonSerialized] private float _gridFromA;
        [NonSerialized] private float _gridToR;
        [NonSerialized] private float _gridDeltaA;
        [NonSerialized] private bool _gridToAbyss;
        // 사각 미로의 걸음은 반지름과 각도 대신 미로 기준 좌표로 곧게 옮긴다.
        [NonSerialized] private bool _gridLinear;
        [NonSerialized] private Vector2 _gridFromP;
        [NonSerialized] private Vector2 _gridToP;
        // 이번 걸음이 누르고 있어 이어 가는 걸음인지, 막혀서 튕겼다 돌아오는 걸음인지
        [NonSerialized] private bool _gridChained;
        [NonSerialized] private bool _gridBounce;
        // 이번 걸음의 방향(미로 기준 단위 벡터)과 착지 찌그러짐 경과(음수면 없음)
        [NonSerialized] private Vector2 _gridMoveDir = Vector2.right;
        [NonSerialized] private float _gridLandT = -1f;
        // 누르고 있는 방향, 누른 시간, 새로 눌러 아직 한 칸 가지 않았는지
        [NonSerialized] private Vector2 _gridHeld;
        [NonSerialized] private float _gridHoldT;
        [NonSerialized] private bool _gridPressPending;

        /// <summary>화면에 보여줄 선택지 하나 (뒤로가기 포함)</summary>
        public struct ChoiceView
        {
            public string Text;
            public bool Available;
            public bool IsBack;
            /// <summary>아직 켜지지 않은 need 플래그들</summary>
            public string Missing;
        }

        public IrisMaze Maze => _maze;
        public GazeCursor Cursor => _cursor;
        public Person Person => _person;
        public Mode CurrentMode => _mode;
        public bool AcceptInput { get => _acceptInput; set => _acceptInput = value; }
        public string Message { get => _message; set => _message = value; }
        /// <summary>켜져 있으면 Space로 시선을 거두지 못하고 미로에 머문다. 테스트 씬에서 쓴다.</summary>
        public bool GazeLocked { get; set; }
        /// <summary>켜져 있으면 들여다보는 동안 부담감이 차지 않는다. 테스트 씬에서 쓴다.</summary>
        public bool BurdenPaused { get; set; }
        /// <summary>켜져 있으면 들여다보는 동안 깜빡임 시간을 세지 않아 눈이 깜빡이지 않는다. 테스트 씬에서 쓴다.</summary>
        public bool BlinkPaused { get; set; }
        /// <summary>눈을 깜빡이는 중이거나 뜬 직후라 움직일 수 없는지</summary>
        public bool IsBlinking => _blinkPhase >= 0f || _blinkRecoverT > 0f;
        /// <summary>
        /// 값이 있으면 디렉터 Inspector의 칸 단위 이동 설정 대신 쓴다. 폭발 미로처럼 이동 방식을 함께 들고 다니는 쪽이 넘겨주고, 비우면 Inspector 값으로 돌아간다.
        /// </summary>
        public GridMoveSettings GridOverride { get; set; }
        private GridMoveSettings Grid => GridOverride ?? _grid;
        /// <summary>
        /// 값이 있으면 칸 단위 이동이 원형 미로의 고리와 칸 대신 이 사각 미로의 칸과 벽으로 움직인다. 폭발 미로가 넘겨주고, 비우면 원형 미로로 돌아간다.
        /// </summary>
        public BoomSquareMaze SquareGrid { get; set; }
        /// <summary>가장 반짝이는 파편에 닿았을 때 엔딩 대신 부를 처리. 비어 있으면 엔딩을 시작한다.</summary>
        public Action CoreTouchOverride { get; set; }
        /// <summary>켜져 있으면 의심 플래그와 상관없이 의심이 풀린 것으로 본다. 테스트 씬에서 쓰고, 리셋하면 꺼진다.</summary>
        public bool ForceDoubtCleared { get; set; }
        /// <summary>손님의 의심이 풀려 숨은 벽을 보여 줄 때인지. 의심 플래그가 없는 손님은 처음부터 풀린 것으로 본다.</summary>
        public bool DoubtCleared => ForceDoubtCleared || _activeCase == null || string.IsNullOrEmpty(_activeCase.DoubtFlag) || Flags.IsOn(_activeCase.DoubtFlag);
        public string IdleSituation => _activeCase != null && !string.IsNullOrEmpty(_activeCase.IdleSituation) ? _activeCase.IdleSituation : _idleSituation;
        /// <summary>지금 손님의 결말 목록 (엔딩 CSV가 바뀌면 바로 반영된다)</summary>
        public List<EndingDef> Endings => _activeCase != null ? _activeCase.Endings : _endings;
        private string IntroText => _activeCase != null && !string.IsNullOrEmpty(_activeCase.IntroMessage) ? _activeCase.IntroMessage : _introMessage;
        private string AbyssText => _activeCase != null && !string.IsNullOrEmpty(_activeCase.AbyssMessage) ? _activeCase.AbyssMessage : _abyssMessage;
        public ClientCase ActiveCase => _activeCase;
        // 부담감 막대를 가리는 데 쓰는 눈꺼풀 닫힘 정도 공개
        public float BlinkAmount => _blinkAmount;
        public string ReturnText => Strings.Get("ui.return_choice", _returnText);
        public float Burden => _burden;
        /// <summary>내담자의 휴식 신호가 나타난 상태인지</summary>
        public bool RestRequested => _restRequested;
        /// <summary>신호 동안 장면 설명 자리에 보여 줄 쉬자는 대사</summary>
        public string RestLine => _restLine;
        /// <summary>쉬어 주기로 해서 상담실로 돌아가는 중이거나 돌아온 상태인지</summary>
        public bool RestAccepted => _restAccepted;
        /// <summary>진실 엔딩에 필요한 신뢰 (지금 손님 기준)</summary>
        public int TruthTrust => _truthTrust;
        /// <summary>이 신뢰 이하가 되면 손님이 떠난다 (지금 손님 기준, 음수)</summary>
        public int LeaveTrust => _leaveTrust;

        /// <summary>대화 중이고 시작 장면이 아니며 4번 칸이 비어 있으면 처음 이야기로 돌아가는 공통 선택지를 고를 수 있다.</summary>
        public bool CanReturnToStart
        {
            get
            {
                // CSV 장면 기준으로 판단하고 뒤로가기가 4번 칸을 차지하면 숨긴다.
                DialogueScript.Node node = CurrentNode;
                // 뒤로가기가 있는 장면에는 공통 선택지를 만들지 않음
                return !_mazeStage && _mode == Mode.Talk && node != null && node != Script.Root && !CanGoBack;
            }
        }

        /// <summary>시작 대화가 끝나 미로 스테이지에 들어와 있는지</summary>
        public bool MazeStage => _mazeStage;
        /// <summary>미로 스테이지의 대화 중이라 다시 미로로 돌아가는 공통 선택지를 고를 수 있는지</summary>
        public bool CanResumeMaze => _mazeStage && _mode == Mode.Talk && !IsReadingResponse;
        /// <summary>맞는 열쇠를 끼운 뒤 선택지 없이 이어지는 문 앞 대화 중인지</summary>
        public bool IsAutoTalk => _autoTalk;
        /// <summary>다시 미로로 돌아가는 공통 선택지의 글</summary>
        public string ResumeText => _combineNode != null
            ? Strings.Get("dialogue.cancel_combine", "(조합을 그만둔다.)")
            : Strings.Get("dialogue.resume_maze", "(말없이 다시 눈을 들여다본다.)");
        /// <summary>단서 칸에 단서(주운 파편이나 조합한 열쇠)가 새로 들어올 때. 단서 플래그를 넘긴다</summary>
        public event Action<string> ClueAdded;
        /// <summary>조합 대화가 끝날 때. 만든 열쇠 플래그를 넘기고, 틀렸거나 그만두면 null을 넘긴다</summary>
        public event Action<string> CombineFinished;
        /// <summary>조합 화면이 열려 있는지</summary>
        public bool IsCombining { get; private set; }
        /// <summary>조합 화면에서 처음 고른 단서 플래그</summary>
        public string CombineFirst { get; private set; }

        /// <summary>지금 화면 가운데에 띄울 잠긴 문의 의문 문장(이름 칸을 채우기 전 글). 그 문 옆에 있는 동안만 있고, 없으면 null이다.</summary>
        public string ActiveGateQuestion { get; private set; }

        /// <summary>미로를 지나 동공 안(심연)에 들어와 있는지</summary>
        public bool InAbyss => _mode == Mode.Gaze && _inAbyss;
        /// <summary>파편 요약 패널을 열 수 있는 상태인지</summary>
        public bool CanOpenRecap => Application.isPlaying && _acceptInput && _mode != Mode.Ending && !_inAbyss && !_reading
            && !IsReadingResponse && !FlashbackPlayer.IsPlaying && _blinkPhase < 0f && !_wallChange.IsPlaying && !DialogueLog.BlocksInput;

        /// <summary>파편을 읽는 중이면 시선이 멈춘다.</summary>
        public bool IsReading => _mode == Mode.Gaze && _reading;

        /// <summary>미로 스테이지에서 움직이는 중에 대화 칸에 글이 떠 있어 이동을 멈춰야 하는지. Space로 글을 넘기면 다시 움직인다.</summary>
        public bool MessageHoldsMaze => _mazeStage && _mode == Mode.Gaze && !_reading && !string.IsNullOrEmpty(_message);

        /// <summary>파편을 주운 뒤의 조사 글이나 그 파편의 대화가 아직 이어지는 중이라 단서 칸을 꺼내지 말아야 하는지</summary>
        public bool ClueRevealHeld => _lineQueue.Count > 0 || MessageHoldsMaze || (_mazeStage && _mode == Mode.Talk)
            || _pendingTriggers.Exists(k => k.StartsWith(TRIGGER_PICKUP));

        /// <summary>선택지 결과를 한 줄씩 넘기는 중인지. 이때는 선택지와 들여다보기 전환을 받지 않는다.</summary>
        public bool IsReadingResponse => _mode == Mode.Talk && _responseLines.Count > 0;
        // 마지막 결과 줄을 넘긴 그 프레임의 Space가 들여다보기를 켜지 않게 한다.
        private bool BlockTalkKeys => IsReadingResponse || _responseDoneFrame == Time.frameCount;

        /// <summary>엔딩 대사를 끝까지 봤는지 (그 다음 입력부터 필드로 돌아갈 수 있음)</summary>
        public bool HeartFinished => _mode == Mode.Ending && _heartIndex >= EndingLines.Count - 1;

        public EndingDef CurrentEnding => FindEnding(_currentEnding);
        /// <summary>지금 손님의 대화 (CSV를 읽은 것)</summary>
        public DialogueScript Script => _activeCase != null ? _activeCase.Script : null;

        /// <summary>지금 대화 장면. id가 비었거나 CSV에 없으면 시작 장면</summary>
        public DialogueScript.Node CurrentNode
        {
            get
            {
                DialogueScript s = Script;
                if (s == null) return null;
                return s.Find(_currentNodeId) ?? s.Root;
            }
        }

        /// <summary>지금 장면에서 뒤로가기('다른 질문을 해볼까요?')를 보여줄지</summary>
        public bool CanGoBack
        {
            get
            {
                // 미로 스테이지의 대화에는 뒤로가기 대신 미로로 돌아가는 공통 선택지가 붙는다.
                DialogueScript.Node n = CurrentNode;
                return !_mazeStage && n != null && n != Script.Root && n.BackLabel != DialogueScript.NoBack;
            }
        }

        /// <summary>지금 케이스의 파편만 (다른 손님의 파편 묶음은 꺼져 있음)</summary>
        public MemoryFragment[] Fragments => _maze != null ? _maze.GetComponentsInChildren<MemoryFragment>(false) : new MemoryFragment[0];

        public bool CanGaze => _mode == Mode.Talk;
        public MazeLayer CursorLayer => _maze != null && _cursor != null ? _maze.GetLayer(_maze.LayerOfRing(_cursor.Ring)) : null;

        private string Name => _person != null ? _person.DisplayName : "그 사람";

        private List<string> EndingLines
        {
            get
            {
                if (_endingLines == null) _endingLines = BuildEndingLines(CurrentEnding, null);
                return _endingLines;
            }
        }

        void OnValidate()
        {
            Strings.Load(_stringsCsv);
            Flags.LoadDefinitions(_flagsCsv);
            // 회상 대본을 Flags.csv와 같은 때에 읽는다
            FlashbackScript.Load(_flashbacksCsv);
            EyeHooks.Repaint();
        }

        void Awake() => Strings.Load(_stringsCsv);

        void Start()
        {
            // 씬에 저장된 시선 위치와 무관하게 Play는 시작 칸에서 시작한다.
            if (Application.isPlaying) _cursor.SnapTo(_startRing, _startSector);
            // 씬에 저장된 상담은 LoadCase를 거치지 않으므로 Play 시작 때 그 상담의 시작 감정으로 맞춘다.
            if (Application.isPlaying) ResetEmotion();
            // 씬에 저장된 상담으로 시작해도 층 문 플래그가 들어간 미로로 새로 만든다.
            if (Application.isPlaying && _activeCase != null) RebuildMaze(_activeCase, true);
            // 처음부터 의심이 풀려 있는 손님은 숨은 벽을 번쩍이지 않고 바로 보인다.
            if (Application.isPlaying) SyncHiddenWalls();
        }

        /// <summary>
        /// 손님의 층 문 플래그를 미로에 알리고, generate가 켜져 있으면 그 손님의 시드로 미로를 새로 만든다.
        /// c(손님)와 generate를 사용하며, 미로의 문 플래그 목록과 벽을 바꾼다.
        /// </summary>
        private void RebuildMaze(ClientCase c, bool generate)
        {
            // 이 손님의 층 문을 여는 플래그를 미로에 알린다.
            _maze.SetGateFlags(c.GateFlags);
            // 손님의 홍채 무늬 장과, 그 장을 나눠 막을 단계 수(파편 수)를 미로에 알린다.
            _maze.SetPatternSheets(c.IrisPattern);
            _maze.ComplexityStages = c.Fragments().Count;
            if (generate) _maze.Generate(c.MazeSeed);
        }

        void OnEnable()
        {
            Strings.Load(_stringsCsv);
            Flags.Values = FlagValue;
            Flags.LoadDefinitions(_flagsCsv);
            // 회상 대본을 Flags.csv와 같은 때에 읽는다
            FlashbackScript.Load(_flashbacksCsv);
        }

        /// <summary>
        /// 계산 플래그의 condition에서 쓰는 수치를 알려준다.
        /// name(trust / dilation)을 사용하며, 지금 상대의 값 또는 null을 반환한다.
        /// </summary>
        private float? FlagValue(string name)
        {
            switch (name)
            {
                case "trust": return _person != null ? _person.Trust : (float?)null;
                case "dilation": return _person != null ? _person.Dilation : (float?)null;
                default: return null;
            }
        }

        void Update()
        {
            if (_maze != null)
            {
                // 회상 중에는 회상 재생기가 가라앉힌 투명도를 곱한다
                float a = (_mode == Mode.Gaze ? 1f : _talkWallAlpha) * (_flashback != null ? _flashback.MazeAlpha : 1f);
                if (!Mathf.Approximately(_maze.WallAlpha, a)) _maze.WallAlpha = a;
            }
            if (_cursor != null)
            {
                Color c = Color.Lerp(_cursorColor, _bumpColor, _bumpFlash);
                if (_cursor.Color != c) _cursor.Color = c;
            }

            if (!Application.isPlaying)
            {
                if (_blinkAmount != 0f) _blinkAmount = 0f;
                if (_bumpFlash != 0f) _bumpFlash = 0f;
                return;
            }

            // 만남 중 장면이 바뀌면 그 장면의 상황 문구를 대화 기록에 남긴다.
            if (_acceptInput && _mode != Mode.Ending) LogSituation();

            float dt = Time.deltaTime;
            _bumpFlash = Mathf.MoveTowards(_bumpFlash, 0f, dt * 3f);
            TickBark(dt);
            TickGateQuestion();
            // 의심이 풀리면 숨은 벽을 번쩍이며 서서히 보이고, 다시 의심하면 서서히 숨긴다.
            if (_maze != null)
            {
                bool cleared = DoubtCleared;
                if (cleared && !_doubtWasCleared) _maze.FlashHiddenWalls();
                _doubtWasCleared = cleared;
                _maze.HiddenWallAlpha = Mathf.MoveTowards(_maze.HiddenWallAlpha, cleared ? 1f : 0f, dt / Mathf.Max(0.01f, _hiddenWallRevealSeconds));
            }

            // 감기, 완전히 감김, 뜨기 순서로 진행하고 눈꺼풀 값을 눈 그림에 전달한다.
            if (_blinkRecoverT > 0f) _blinkRecoverT -= dt;
            if (_blinkPhase >= 0f) AdvanceBlink(dt);
            if (_eye == null && _maze != null) _eye = _maze.GetComponentInParent<EyeVisual>();
            if (_eye != null) _eye.Closed = _blinkAmount;
            // 휴식 상태인 동안 동공 떨림과 눈물 신호를 보여 준다.
            if (_eye != null && _pupil == null) _pupil = _eye.GetComponentInChildren<Pupil>(true);
            _tearCue.Tick(dt, _mode != Mode.Ending && (_restRequested || _restAccepted), _maze, _eye, _pupil);
            // 휴식 신호 뒤에 감정 전환을 진행하고 눈 표현을 전달한다.
            TickEmotion(dt);

            // 벽에 부딪힌 뒤 밀려남, 대기 시간, 초점 요동을 진행한다.
            TickKnockback(dt);
            TickGlitch(dt);
            // 잠긴 문 반복 접촉의 시간을 잰다.
            TickGatePush(dt);

            // 들여다보는 동안 정해진 시간마다 눈을 깜빡이고, 부담감이 차오른다.
            // 파편을 읽은 뒤의 벽 변화 연출을 진행한다.
            if (_respawnEffectT >= 0f) TickRespawnEffect(dt);
            if (_mode == Mode.Gaze && !_inAbyss && !_reading)
            {
                // 벽 변화 연출 중에는 깜빡임 시간을 세지 않는다.
                if (_respawnEffectT < 0f && !BlinkPaused) TickBlink(dt);
                // 깜빡임 회전과 벽 변화 연출 중에는 부담감을 채우지 않음
                if (Application.isPlaying && !_blinkTurning && !_wallChange.IsPlaying && !BurdenPaused) TickBurden(dt);
            }
            if (_reading) _readT += dt;

            // 대화 기록 창이 열려 있으면 입력을 받지 않는다.
            // 파편 요약 패널이나 상황 창이 열려 있어도 입력을 받지 않는다.
            if (!_acceptInput || DialogueLog.BlocksInput || FragmentRecapUI.BlocksInput || SituationPopupUI.BlocksInput)
            {
                // 필드 화면에서는 입력을 받지 않는다.
                _velocity = Vector2.zero;
                _typingPrev = Typewriter.AnyTyping;
                return;
            }
            ProcessTriggers();
            HandleInput(dt);
            _typingPrev = Typewriter.AnyTyping;
        }

        // 케이스

        /// <summary>
        /// 손님 한 명의 데이터(대화/파편/결말/미로)를 불러오고 처음 상태로 되돌린다.
        /// c를 사용하며, 디렉터의 이야기 설정과 파편 묶음, 대화 루트의 활성 상태, 미로를 바꾼다.
        /// </summary>
        public void LoadCase(ClientCase c)
        {
            if (c == null) return;
            _activeCase = c;
            if (_person != null) _person.DisplayName = c.PersonName;
            _endings = c.Endings;
            // 엔딩 판정 기준은 회차 CSV에서 읽는다. 값이 없거나 열쇠 파편을 못 찾으면 알리고, 파편 조건은 충족되지 않은 것으로 본다.
            _truthTrust = c.TruthTrust ?? _truthTrust;
            _leaveTrust = c.LeaveTrust ?? _leaveTrust;
            _burdenLimit = c.BurdenLimit ?? _burdenLimit;
            _keyFlag = c.KeyFlag;
            _keyFragment = c.FindKeyFragment(out string keyError);
            if (keyError.Length > 0) Debug.LogError($"[엔딩 판정] {keyError} truth 엔딩은 나오지 않는다.", c);
            if (c.TruthTrust == null || c.LeaveTrust == null || c.BurdenLimit == null)
                Debug.LogError($"[엔딩 판정] {c.PersonName}의 회차 CSV에 truth_trust, leave_trust, burden_limit 중 빠진 값이 있다. 디렉터의 값을 쓴다.", c);
            if (!string.IsNullOrEmpty(c.IntroMessage)) _introMessage = c.IntroMessage;
            if (!string.IsNullOrEmpty(c.IdleSituation)) _idleSituation = c.IdleSituation;
            if (!string.IsNullOrEmpty(c.AbyssMessage)) _abyssMessage = c.AbyssMessage;

            ClientCase[] all = FindObjectsByType<ClientCase>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (ClientCase other in all)
                foreach (GameObject g in other.FragmentGroups)
                    if (g != null && g.activeSelf != (other == c)) g.SetActive(other == c);

            if (_maze != null) RebuildMaze(c, Application.isPlaying || _maze.Seed != c.MazeSeed);
            ResetAll();
        }

        /// <summary>
        /// 공용 문구 속 {client}(손님 이름)와 {client_pron}(손님 3인칭) 칸을 지금 손님의 현재 언어 값으로 채운다.
        /// {client|이/가}처럼 조사를 함께 적으면 이름 받침에 맞춰 붙인다. 이름은 name.원래이름, 3인칭은 pron.원래이름 key에서 읽는다.
        /// s와 지금 케이스를 사용하며, 채운 문구를 반환한다.
        /// </summary>
        public string Personalize(string s) => PersonalizeFor(_activeCase, s);

        /// <summary>
        /// Personalize와 같지만 지금 손님 대신 c의 이름과 3인칭으로 채운다.
        /// 대화 기록처럼 나중에 다시 그리는 글이, 그 뒤에 바뀐 손님 이름을 쓰지 않게 할 때 쓴다.
        /// c와 s를 사용하며, 채운 문구를 반환한다.
        /// </summary>
        public static string PersonalizeFor(ClientCase c, string s)
        {
            if (string.IsNullOrEmpty(s) || c == null) return s;
            string name = c.PersonName;
            s = Strings.Fill(s, CLIENT_PRONOUN_VAR, Strings.Get(Strings.PRONOUN_PREFIX + name, c.Pronoun));
            return Strings.Fill(s, CLIENT_VAR, Strings.Name(name));
        }

        /// <summary>
        /// 대화 기록에 남길 글을 가져오는 방법을 만든다. 남기는 때의 손님을 붙잡아 두고, 기록 창이 그릴 때마다 현재 언어로 다시 채운다.
        /// text(글을 돌려주는 방법)와 지금 손님을 사용하며, 기록용 글 가져오기를 반환한다.
        /// </summary>
        private Func<string> LogText(Func<string> text)
        {
            ClientCase c = _activeCase;
            return () => PersonalizeFor(c, text());
        }

        /// <summary>
        /// 결말 목록에서 id로 결말을 찾는다.
        /// id를 사용하며, 찾은 EndingDef 또는 null을 반환한다.
        /// </summary>
        public EndingDef FindEnding(string id)
        {
            List<EndingDef> list = Endings;
            if (list == null || string.IsNullOrEmpty(id)) return null;
            foreach (EndingDef e in list) if (e != null && e.Id == id) return e;
            return null;
        }

        // 시선

        /// <summary>
        /// 눈을 들여다보기 시작하거나 시선을 거둔다. 심연과 엔딩 중에는 거둘 수 없다.
        /// 지금 모드를 사용하며, 모드와 시선 표시, 문구를 바꾼다.
        /// </summary>
        public void ToggleGaze()
        {
            if (_mode == Mode.Ending) return;
            if (_mode == Mode.Gaze && _inAbyss) { _message = AbyssText; return; }
            if (_mode == Mode.Gaze && GazeLocked) return;
            // 관찰을 멈출 때의 문구를 "관찰을 잠시 멈추고 생각에 잠긴다."로 변경
            if (_mode == Mode.Gaze) { ExitGaze(Strings.Get("msg.gaze_off")); return; }
            if (!CanGaze) return;
            EnterGaze();
            _message = Strings.Get("msg.gaze_on", ("name", Strings.Name(Name)));
        }

        /// <summary>
        /// 눈을 들여다보는 모드로 바꾸고 시선을 보인다.
        /// 시선 위치를 사용하며, 모드, 속도, 시선 표시, 마지막 층 기록을 바꾼다.
        /// </summary>
        private void EnterGaze()
        {
            _mode = Mode.Gaze;
            _velocity = Vector2.zero;
            _gridStepT = -1f;
            _gridLandT = -1f;
            if (_cursor != null) { _cursor.Visible = true; _cursor.Stretch = Vector2.zero; }
            _lastLayer = _maze != null && _cursor != null ? _maze.LayerOfRing(_cursor.Ring) : -1;
        }

        /// <summary>
        /// 시작 대화를 마치고 미로 스테이지를 시작한다. 이 뒤로는 대화가 미로 안의 계기로만 나온다.
        /// 입력값은 없으며, _mazeStage와 모드, 시선 표시를 바꾼다.
        /// </summary>
        private void StartMazeStage()
        {
            _mazeStage = true;
            EnterGaze();
        }

        /// <summary>
        /// 미로 스테이지의 대화를 마치고 그 자리에서 미로를 다시 움직인다.
        /// 입력값은 없으며, 모드와 속도, 잠긴 문에서 떨어져 있던 시간을 바꾼다.
        /// </summary>
        private void ResumeMaze()
        {
            _mode = Mode.Gaze;
            _velocity = Vector2.zero;
            // 문을 계속 밀고 있으면 같은 문의 대화가 바로 다시 나오지 않게 한다.
            _gateIdleT = 0f;
        }

        /// <summary>
        /// 미로 스테이지에서 계기 장면의 대화를 시작한다. 미로는 멈추고 시선은 그 자리에 남는다.
        /// node를 사용하며, 모드, 지금 장면, 지나온 장면 목록, 속도, 밀려남을 바꾼다.
        /// </summary>
        private void EnterMazeTalk(DialogueScript.Node node)
        {
            _mode = Mode.Talk;
            _velocity = Vector2.zero;
            StopBump();
            _currentNodeId = node.Id;
            _nodeHistory.Clear();
        }

        /// <summary>
        /// 시선을 거두고 대화로 돌아온다.
        /// why(보여줄 문구)를 사용하며, 모드와 시선 표시, 읽기 상태를 바꾼다.
        /// </summary>
        public void ExitGaze(string why)
        {
            _reading = false;
            _mode = Mode.Talk;
            _velocity = Vector2.zero;
            _gridStepT = -1f;
            _gridLandT = -1f;
            if (_cursor != null) { _cursor.Visible = false; _cursor.Stretch = Vector2.zero; }
            _message = why;
            // 밀려남과 초점 요동을 멈춘다.
            StopBump();
            // 시선을 거두면 잠긴 문 접촉 횟수를 0으로 되돌린다.
            ResetGatePush();
        }

        /// <summary>
        /// 입력 방향(화면 기준, -1~1)으로 가속/감속하며 시선을 움직인다.
        /// input, dt를 사용하며, _velocity와 시선 위치를 바꾼다.
        /// </summary>
        public void Steer(Vector2 input, float dt)
        {
            // 깜빡임 중과 뜬 직후에는 이동 입력을 받지 않음
            // 파편을 읽은 뒤의 벽 변화 연출 중에도 이동 입력을 받지 않는다.
            if (_mode != Mode.Gaze || _reading || _blinkPhase >= 0f || _blinkRecoverT > 0f || _respawnEffectT >= 0f) { _velocity = Vector2.zero; return; }
            // 대화 칸에 글이 떠 있는 동안에는 움직이지 않는다.
            if (MessageHoldsMaze) { _velocity = Vector2.zero; return; }
            // 맞는 열쇠를 자물쇠에 끼우는 동안에는 움직이지 않는다.
            if (_keyTalkPending || IsCombining) { _velocity = Vector2.zero; return; }
            // 밀려나는 동안에는 이동 입력을 받지 않는다.
            if (_knockbackT >= 0f) { _velocity = Vector2.zero; return; }
            // 칸 단위 이동은 미로 안에서만 쓰고, 심연에서는 아래의 자유 이동을 쓴다.
            if (Grid.Enabled && !_inAbyss) { _velocity = Vector2.zero; SteerGrid(input, dt); return; }
            Vector2 target = Vector2.ClampMagnitude(input, 1f) * _moveSpeed;
            _velocity = Vector2.MoveTowards(_velocity, target, _acceleration * _moveSpeed * dt);
            if (_velocity.sqrMagnitude <= 1e-8f) return;

            // 화면 기준 이동량을 미로 기준으로 변환
            Vector2 mazeVelocity = ScreenToMaze(_velocity);
            _hitRadial = 0;
            _hitTangent = 0;
            MoveBy(mazeVelocity * dt);
            TryStartBump(mazeVelocity);
        }

        /// <summary>
        /// 이번 이동에서 막힌 축의 벽 쪽 속도가 충분하면 부딪힘을 시작한다. 막힌 축의 반대 방향을 밀려나는 방향으로 정한다.
        /// mazeVelocity(미로 기준 속도), _hitRadial, _hitTangent를 사용하며, _knockbackDir, _knockbackT, _bumpCooldownT, _velocity를 바꾼다.
        /// 부딪히면 _bumpFlash도 올린다. _bumpEnabled가 꺼져 있으면 아무것도 하지 않는다.
        /// </summary>
        private void TryStartBump(Vector2 mazeVelocity)
        {
            if (!_bumpEnabled) return;
            // 파편을 읽기 시작한 프레임에는 밀려남을 시작하지 않는다.
            if (_mode != Mode.Gaze || _inAbyss || _reading) return;
            if (_bumpCooldownT > 0f || _knockbackT >= 0f) return;
            if (_hitRadial == 0 && _hitTangent == 0) return;

            float rad = _cursor.Angle * Mathf.Deg2Rad;
            var radialU = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            var tangentU = new Vector2(-Mathf.Sin(rad), Mathf.Cos(rad));
            Vector2 dir = Vector2.zero;

            // 벽을 따라 미끄러지거나 살짝 닿은 축은 거르고, 세게 막힌 축만 반대로 밀어낸다.
            if (_hitRadial != 0 && Mathf.Abs(Vector2.Dot(mazeVelocity, radialU)) >= _bumpMinSpeed) dir.x = -_hitRadial;
            if (_hitTangent != 0 && Mathf.Abs(Vector2.Dot(mazeVelocity, tangentU)) >= _bumpMinSpeed) dir.y = -_hitTangent;
            if (dir == Vector2.zero) return;

            _knockbackDir = dir.normalized;
            _knockbackT = 0f;
            _bumpCooldownT = _bumpCooldown;
            _velocity = Vector2.zero;

            // 일반 벽도 잠긴 문과 같이 시선을 번쩍이게 한다. 잠긴 문 문구는 GateBlocked가 이미 띄웠다.
            _bumpFlash = Mathf.Max(_bumpFlash, 0.6f);
            StartGlitch();
            // 일반 벽 부딪힘으로는 부담감을 바꾸지 않는다. 잠긴 문 반복 접촉은 GateBlocked에서 센다.
        }

        /// <summary>
        /// 미로 초점 요동을 시작한다. 이미 요동 중이면 남은 시간만 다시 채우고 처음 기준값을 유지한다.
        /// _glitchSeconds와 지금 미로 초점을 사용하며, _glitching, _glitchT, _glitchBaseFocus, _glitchSampleT를 바꾼다.
        /// </summary>
        private void StartGlitch()
        {
            if (_maze == null || _glitchSeconds <= 0f) return;
            if (!_glitching) _glitchBaseFocus = _maze.Focus;
            _glitching = true;
            _glitchT = _glitchSeconds;
            _glitchSampleT = 0f;
        }

        /// <summary>
        /// 요동 중이면 남은 비율과 무작위 값으로 미로 초점을 낮추고, 시간이 끝나면 기준값으로 되돌린다.
        /// dt, _glitchStrength, _glitchRate, _glitchBaseFocus를 사용하며, 미로 초점과 요동 상태를 바꾼다.
        /// </summary>
        private void TickGlitch(float dt)
        {
            if (!_glitching) return;
            _glitchT -= dt;
            if (_glitchT <= 0f) { StopGlitch(); return; }

            // 정해진 간격마다 새 무작위 값을 뽑아 초점이 불규칙하게 튀게 한다.
            _glitchSampleT -= dt;
            if (_glitchSampleT <= 0f)
            {
                _glitchNoise = UnityEngine.Random.value;
                _glitchSampleT = 1f / Mathf.Max(1f, _glitchRate);
            }
            float remain = _glitchT / Mathf.Max(0.01f, _glitchSeconds);
            _maze.Focus = Mathf.Clamp01(_glitchBaseFocus - _glitchStrength * remain * _glitchNoise);
        }

        /// <summary>
        /// 초점 요동을 끝내고 미로 초점을 요동 전 기준값으로 되돌린다.
        /// _glitchBaseFocus를 사용하며, 미로 초점과 _glitching, _glitchT를 바꾼다.
        /// </summary>
        private void StopGlitch()
        {
            if (!_glitching) return;
            _glitching = false;
            _glitchT = 0f;
            if (_maze != null) _maze.Focus = _glitchBaseFocus;
        }

        /// <summary>
        /// 밀려남을 즉시 멈추고 초점 요동을 끝낸다. 시선 거두기, 엔딩, 리셋, 깜빡임, 파편 읽기가 시작될 때 부른다.
        /// 입력값은 없으며, _knockbackT와 미로 초점을 바꾼다.
        /// </summary>
        private void StopBump()
        {
            _knockbackT = -1f;
            StopGlitch();
        }

        /// <summary>
        /// 대기 시간을 줄이고, 밀려나는 중이면 감속 곡선으로 이번 프레임 몫만큼 시선을 옮긴다.
        /// dt, _knockbackDistance, _knockbackSeconds를 사용하며, _bumpCooldownT, _knockbackT와 시선 위치를 바꾼다.
        /// </summary>
        private void TickKnockback(float dt)
        {
            if (_bumpCooldownT > 0f) _bumpCooldownT -= dt;
            if (_knockbackT < 0f) return;
            if (_mode != Mode.Gaze || _inAbyss || _maze == null || _cursor == null) { _knockbackT = -1f; return; }

            // 처음엔 빠르고 끝은 느리게 밀리도록 ease-out 곡선의 증가분만큼 옮긴다.
            float duration = Mathf.Max(0.01f, _knockbackSeconds);
            float prev = 1f - (1f - _knockbackT / duration) * (1f - _knockbackT / duration);
            _knockbackT = Mathf.Min(_knockbackT + dt, duration);
            float next = 1f - (1f - _knockbackT / duration) * (1f - _knockbackT / duration);
            MoveKnockback(_knockbackDir * (_knockbackDistance * (next - prev)));
            if (_knockbackT >= duration) _knockbackT = -1f;
        }

        /// <summary>
        /// 밀려나는 이동량을 적용한다. 안쪽/바깥쪽은 지금 고리 띠 안으로 제한하고, 둘레 방향은 칸막이 벽 판정을 거친다.
        /// delta(x 바깥쪽, y 반시계 거리)를 사용하며, 시선의 반지름과 각도를 바꾼다.
        /// </summary>
        private void MoveKnockback(Vector2 delta)
        {
            float r = _cursor.Radius;
            float a = _cursor.Angle;

            // 고리 띠를 벗어나지 않으므로 원호를 넘거나 심연에 들어가지 않는다.
            int ring = _maze.RingAt(r);
            r = Mathf.Clamp(r + delta.x, _maze.RingInner(ring) + _wallMargin, _maze.RingOuter(ring) - _wallMargin);
            if (Mathf.Abs(delta.y) > 1e-6f) ResolveAngular(ref r, ref a, delta.y);

            _cursor.Radius = r;
            _cursor.Angle = Mathf.Repeat(a, 360f);
            OnMoved();
        }

        /// <summary>
        /// 칸 단위 이동을 한 프레임 처리한다. 진행 중인 걸음을 마저 하고, 새로 누른 방향은 바로, 누르고 있는 방향은 잠깐 뒤부터 이어서 한 칸씩 간다.
        /// input(화면 기준 방향), dt, 이동 설정의 이어 가기 시간을 사용하며, 누른 방향 기록과 걸음 상태, 시선 위치를 바꾼다.
        /// </summary>
        private void SteerGrid(Vector2 input, float dt)
        {
            // 누르고 있는지는 칸 방향이 아니라 누른 키(화면 축)로 판단한다. 화면 기준에서는 같은 키라도 칸마다 걸음 방향이 바뀐다.
            Vector2 axis = InputAxis(input);
            if (axis != _gridHeld)
            {
                _gridHeld = axis;
                _gridHoldT = 0f;
                _gridPressPending = axis != Vector2.zero;
            }
            else if (axis != Vector2.zero) _gridHoldT += dt;

            TickGridLanding(dt);
            if (_gridStepT >= 0f && !AdvanceGridStep(dt)) return;
            if (axis == Vector2.zero || _mode != Mode.Gaze || _inAbyss) return;
            if (!_gridPressPending && _gridHoldT < Grid.RepeatDelay) return;
            // 누르고 있어 이어 가는 걸음은 따로 정한 시간을 쓴다.
            _gridChained = !_gridPressPending;
            _gridPressPending = false;
            if (SquareGrid != null) StepSquare(axis);
            else if (Grid.Control == GridControl.Ring) TryGridStep(RingDirection(axis), true);
            else StepTowardScreen(axis);
        }

        /// <summary>
        /// 진행 중인 한 칸 걸음을 dt만큼 옮긴다. 다 가면 걸음을 끝내고 착지 찌그러짐을 시작하며, 심연으로 가는 걸음이면 심연에 들어가 가운데 파편에 닿는다.
        /// 걷는 동안 시선이 움직이는 쪽으로 늘어나고, 튕기는 걸음은 막힌 쪽으로 살짝 갔다가 찌그러지며 돌아온다.
        /// dt, 이동 설정의 시간과 늘어남, 걸음의 출발·도착 위치와 종류를 사용하며, 시선 위치와 모양, 걸음 진행을 바꾸고, 걸음이 끝났으면 true를 반환한다.
        /// </summary>
        private bool AdvanceGridStep(float dt)
        {
            float seconds = Mathf.Max(0.01f, _gridBounce ? Grid.BumpSeconds : _gridChained ? Grid.ChainStepSeconds : Grid.StepSeconds);
            _gridStepT = Mathf.Min(1f, _gridStepT + dt / seconds);
            float t = GridEase(_gridStepT);
            if (_gridLinear) SetCursorLocal(Vector2.LerpUnclamped(_gridFromP, _gridToP, t));
            else
            {
                _cursor.Radius = Mathf.Max(0f, Mathf.Lerp(_gridFromR, _gridToR, t));
                _cursor.Angle = Mathf.Repeat(_gridFromA + _gridDeltaA * t, 360f);
            }
            // 걷는 동안은 가는 쪽으로 늘어나고, 벽에 튕길 때는 벽 쪽으로 납작해진다.
            float wave = Mathf.Sin(_gridStepT * Mathf.PI);
            _cursor.Stretch = _gridBounce ? Perp(_gridMoveDir) * (Grid.Stretch * wave) : _gridMoveDir * (Grid.Stretch * wave);
            OnMoved();
            if (_gridStepT < 1f) return false;
            _gridStepT = -1f;
            _cursor.Stretch = Vector2.zero;
            if (_gridBounce) { _gridBounce = false; return true; }
            // 칸에 내려앉는 순간 가는 방향과 수직으로 살짝 찌그러졌다 돌아온다.
            _gridLandT = 0f;
            if (_gridToAbyss && _mode == Mode.Gaze)
            {
                EnterAbyss();
                // 가운데에 도착했으므로 파편 닿음 판정을 바로 한다.
                MoveInAbyss(Vector2.zero);
            }
            return true;
        }

        /// <summary>
        /// 착지 찌그러짐을 한 프레임 진행한다. 내려앉은 직후 가는 방향과 수직으로 납작해졌다가 원래 모양으로 돌아온다.
        /// dt, 이동 설정의 착지 찌그러짐 세기와 시간, 마지막 걸음 방향을 사용하며, _gridLandT와 시선 모양을 바꾼다.
        /// </summary>
        private void TickGridLanding(float dt)
        {
            if (_gridLandT < 0f || _gridStepT >= 0f) return;
            _gridLandT += dt;
            float k = 1f - _gridLandT / Mathf.Max(0.01f, Grid.LandSquashSeconds);
            if (k <= 0f)
            {
                _gridLandT = -1f;
                _cursor.Stretch = Vector2.zero;
                return;
            }
            _cursor.Stretch = Perp(_gridMoveDir) * (Grid.LandSquash * k * k);
        }

        /// <summary>
        /// 벡터를 90도 돌린다.
        /// v를 사용하며, 돌린 벡터를 반환한다.
        /// </summary>
        private static Vector2 Perp(Vector2 v) => new Vector2(-v.y, v.x);

        /// <summary>
        /// 걸음 진행(0~1)을 움직인 비율로 바꾼다. 튕김은 갔다가 돌아오고(끝에서 0), 심연으로 가는 걸음은 부드럽게 멈추며,
        /// 그 밖의 걸음은 빠르게 튀어 나가 칸 한가운데를 살짝 지나쳤다가 되돌아와 앉는다(ease-out-back).
        /// t, _gridBounce, _gridToAbyss, 이동 설정의 지나침 세기를 사용하며, 출발에서 도착까지 움직인 비율을 반환한다.
        /// </summary>
        private float GridEase(float t)
        {
            if (_gridBounce) return Mathf.Sin(t * Mathf.PI) * (1f - 0.35f * t);
            // 심연은 동공 한가운데로 들어가므로 지나치면 반대편으로 넘어간다. 지나침 없이 멈춘다.
            if (_gridToAbyss) return t * t * t * (t * (t * 6f - 15f) + 10f);
            float c1 = Grid.Overshoot;
            float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        /// <summary>
        /// 입력을 위·아래·왼쪽·오른쪽 중 한 축으로 바꾼다. 두 축을 함께 누르면 더 크게 누른 축 하나만 쓴다.
        /// input(화면 기준)을 사용하며, 단위 축 벡터 또는 누르지 않았으면 0 벡터를 반환한다.
        /// </summary>
        private static Vector2 InputAxis(Vector2 input)
        {
            if (input.sqrMagnitude < 0.25f) return Vector2.zero;
            return Mathf.Abs(input.x) >= Mathf.Abs(input.y) ? new Vector2(Mathf.Sign(input.x), 0f) : new Vector2(0f, Mathf.Sign(input.y));
        }

        /// <summary>
        /// 원 기준으로 누른 축을 걸음 방향으로 바꾼다. 위 = 바깥쪽, 아래 = 안쪽(동공 쪽), 왼쪽 = 반시계, 오른쪽 = 시계다.
        /// axis를 사용하며, 걸음 방향을 반환한다.
        /// </summary>
        private static GridStep RingDirection(Vector2 axis)
        {
            if (axis.y > 0f) return GridStep.Out;
            if (axis.y < 0f) return GridStep.In;
            return axis.x < 0f ? GridStep.Ccw : GridStep.Cw;
        }

        /// <summary>
        /// 월드(화면) 좌표 기준으로 한 칸 간다. 지금 칸에서 옆 칸 한가운데로 가는 방향이 누른 방향과 가장 가까운 칸부터 해 보고,
        /// 막혔으면 이동 설정의 비껴 가기 기준 이상으로 비슷한 다음 칸으로 비껴 간다. 모두 막히면 가장 가까운 쪽 벽에 막힌 것으로 알린다.
        /// axis(화면 기준), 지금 칸, 미로 회전을 사용하며, 걸음 상태와 막혔을 때의 표시를 바꾼다.
        /// </summary>
        private void StepTowardScreen(Vector2 axis)
        {
            Vector2 m = ScreenToMaze(axis);
            int ring = _cursor.Ring;
            int s = _cursor.Sector;
            Vector2 here = _maze.CellLocal(ring, s);
            GridStep best = GridStep.None;
            GridStep second = GridStep.None;
            float bestDot = -2f;
            float secondDot = -2f;
            foreach (GridStep dir in new[] { GridStep.In, GridStep.Out, GridStep.Ccw, GridStep.Cw })
            {
                if (dir == GridStep.Out && ring == 0) continue;
                float dot = Vector2.Dot(m, (NeighborCenter(ring, s, dir) - here).normalized);
                if (dot > bestDot) { second = best; secondDot = bestDot; best = dir; bestDot = dot; }
                else if (dot > secondDot) { second = dir; secondDot = dot; }
            }
            if (bestDot <= 0f) return;
            if (TryGridStep(best, false)) return;
            if (secondDot >= Grid.SlideMinDot && TryGridStep(second, false)) return;
            TryGridStep(best, true);
        }

        /// <summary>
        /// 옆 칸 한가운데의 미로 기준 좌표를 계산한다. 가장 안쪽 고리에서 안쪽은 동공 한가운데다.
        /// ring, s, dir을 사용하며, 미로 기준 좌표를 반환한다.
        /// </summary>
        private Vector2 NeighborCenter(int ring, int s, GridStep dir)
        {
            switch (dir)
            {
                case GridStep.In: return ring == _maze.Rings - 1 ? Vector2.zero : (Vector2)_maze.CellLocal(ring + 1, s);
                case GridStep.Out: return _maze.CellLocal(ring - 1, s);
                case GridStep.Ccw: return _maze.CellLocal(ring, _maze.Mod(s + 1));
                default: return _maze.CellLocal(ring, _maze.Mod(s - 1));
            }
        }

        /// <summary>
        /// 지금 칸에서 dir 쪽 옆 칸으로 한 칸 걸음을 시작한다. 벽이나 잠긴 문에 막히면 가지 않고, report가 켜져 있으면 시선을 번쩍여 알린다.
        /// dir, report, 지금 칸, 미로의 벽과 문을 사용하며, 걸음의 출발·도착 위치와 _gridStepT, 막혔을 때의 문구와 _bumpFlash를 바꾼다. 걸음을 시작했으면 true를 반환한다.
        /// </summary>
        private bool TryGridStep(GridStep dir, bool report)
        {
            int ring = _cursor.Ring;
            int s = _cursor.Sector;
            int toRing = ring;
            int toSector = s;
            bool open;
            MazeGate gate = null;
            MazeWall wall;
            _gridToAbyss = false;
            switch (dir)
            {
                case GridStep.In:
                    open = _maze.IsArcOpen(ring, s, out gate);
                    wall = _maze.ArcWallAt(ring, s);
                    if (ring == _maze.Rings - 1) _gridToAbyss = true;
                    else toRing = ring + 1;
                    break;
                case GridStep.Out:
                    // 가장 바깥 고리 밖으로는 나갈 수 없다.
                    if (ring == 0)
                    {
                        if (report) StartGridBounce(dir);
                        return false;
                    }
                    open = _maze.IsArcOpen(ring - 1, s, out gate);
                    wall = _maze.ArcWallAt(ring - 1, s);
                    toRing = ring - 1;
                    break;
                case GridStep.Ccw:
                    open = _maze.IsRadialOpen(ring, s);
                    wall = _maze.RadialWallAt(ring, s);
                    toSector = _maze.Mod(s + 1);
                    break;
                default:
                    open = _maze.IsRadialOpen(ring, _maze.Mod(s - 1));
                    wall = _maze.RadialWallAt(ring, _maze.Mod(s - 1));
                    toSector = _maze.Mod(s - 1);
                    break;
            }
            if (open && gate != null && !gate.CanPass(_person))
            {
                if (!report) return false;
                GateBlocked(gate);
                StartGridBounce(dir);
                return false;
            }
            if (!open)
            {
                if (!report) return false;
                TouchScar(wall);
                // 막은 벽이 빛나고 시선은 벽에 부딪혔다 튕겨 나온다.
                if (wall != null) wall.Glow(Grid.WallGlowColor, Grid.WallGlowSeconds);
                _bumpFlash = Mathf.Max(_bumpFlash, 0.3f);
                StartGridBounce(dir);
                return false;
            }

            _gridFromR = _cursor.Radius;
            _gridFromA = _cursor.Angle;
            _gridToR = _gridToAbyss ? 0f : _maze.RingMid(toRing);
            // 심연으로 들어갈 때는 각도를 그대로 두고 가운데로 곧장 간다.
            _gridDeltaA = _gridToAbyss ? 0f : Mathf.DeltaAngle(_gridFromA, (toSector + 0.5f) * _maze.SectorDeg);
            _gridLinear = false;
            _gridBounce = false;
            SetGridMoveDir();
            _gridLandT = -1f;
            _gridStepT = 0f;
            return true;
        }

        /// <summary>
        /// 이번 걸음의 출발점에서 도착점으로 가는 방향을 미로 기준 단위 벡터로 정한다. 늘어남과 찌그러짐의 방향에 쓴다.
        /// 걸음의 출발·도착 반지름과 각도를 사용하며, _gridMoveDir을 바꾼다.
        /// </summary>
        private void SetGridMoveDir()
        {
            if (_gridLinear)
            {
                Vector2 dp = _gridToP - _gridFromP;
                if (dp.sqrMagnitude > 1e-10f) _gridMoveDir = dp.normalized;
                return;
            }
            Vector2 from = Shapes.Polar(_gridFromR, _gridFromA);
            Vector2 to = Shapes.Polar(_gridToR, _gridFromA + _gridDeltaA);
            Vector2 d = to - from;
            if (d.sqrMagnitude > 1e-10f) _gridMoveDir = d.normalized;
        }

        /// <summary>
        /// 막힌 쪽으로 살짝 밀렸다가 제자리로 돌아오는 튕김 걸음을 시작한다. 밀리는 거리는 칸 반 폭을 넘지 않아 칸을 벗어나지 않는다.
        /// dir(막힌 방향), 이동 설정의 튕김 거리, 지금 시선 위치를 사용하며, 걸음의 출발·도착 위치와 _gridBounce, _gridStepT를 바꾼다.
        /// </summary>
        private void StartGridBounce(GridStep dir)
        {
            float r = _cursor.Radius;
            float half = _maze.RingWidth * 0.45f;
            float distance = Mathf.Min(Grid.BumpDistance, half);
            _gridFromR = r;
            _gridFromA = _cursor.Angle;
            _gridToR = r;
            _gridDeltaA = 0f;
            _gridToAbyss = false;
            _gridLinear = false;
            switch (dir)
            {
                case GridStep.In: _gridToR = r - distance; break;
                case GridStep.Out: _gridToR = r + distance; break;
                case GridStep.Ccw: _gridDeltaA = distance / Mathf.Max(0.2f, r) * Mathf.Rad2Deg; break;
                default: _gridDeltaA = -distance / Mathf.Max(0.2f, r) * Mathf.Rad2Deg; break;
            }
            _gridBounce = true;
            SetGridMoveDir();
            _gridLandT = -1f;
            _gridStepT = 0f;
        }

        /// <summary>
        /// 사각 미로에서 화면 기준으로 한 칸 간다. W(위)는 화면 위, S(아래)는 화면 아래, A(왼쪽)는 화면 왼쪽, D(오른쪽)는 화면 오른쪽 칸이다.
        /// 막혔으면 막은 벽을 빛내고 튕기며, 닫힌 문이면 문 안내도 띄운다. 동공 자리로 들어서면 가운데 파편까지 곧장 간다.
        /// axis(화면 기준), 지금 시선 위치, 사각 미로의 벽과 문을 사용하며, 걸음 상태와 막혔을 때의 벽 빛남, _bumpFlash, 문구를 바꾼다.
        /// </summary>
        private void StepSquare(Vector2 axis)
        {
            Vector2Int cell = SquareGrid.CellAtMaze(_cursor.LocalPos);
            Vector2Int dir = SquareGrid.GridDirection(axis);
            if (!SquareGrid.IsOpen(cell, dir))
            {
                if (SquareGrid.IsClosedGate(cell, dir)) _message = SquareGrid.GateLockedMessage;
                SquareGrid.GlowWall(cell, dir, Grid.WallGlowColor, Grid.WallGlowSeconds);
                _bumpFlash = Mathf.Max(_bumpFlash, 0.3f);
                StartSquareBounce(dir);
                return;
            }
            _gridToAbyss = SquareGrid.LeadsToHole(cell, dir);
            _gridFromP = _cursor.LocalPos;
            // 동공 자리는 벽이 없으므로 가운데 파편이 있는 미로 한가운데로 곧장 간다.
            _gridToP = _gridToAbyss ? Vector2.zero : SquareGrid.CellCenterMaze(cell + dir);
            _gridLinear = true;
            _gridBounce = false;
            SetGridMoveDir();
            _gridLandT = -1f;
            _gridStepT = 0f;
        }

        /// <summary>
        /// 사각 미로에서 막힌 쪽으로 살짝 밀렸다가 제자리로 돌아오는 튕김 걸음을 시작한다. 밀리는 거리는 칸 반 폭을 넘지 않는다.
        /// dir(칸 방향), 이동 설정의 튕김 거리, 사각 미로의 칸 크기, 지금 시선 위치를 사용하며, 걸음의 출발·도착 위치와 _gridBounce, _gridStepT를 바꾼다.
        /// </summary>
        private void StartSquareBounce(Vector2Int dir)
        {
            float distance = Mathf.Min(Grid.BumpDistance, SquareGrid.CellSizeMaze() * 0.45f);
            _gridFromP = _cursor.LocalPos;
            _gridToP = _gridFromP + SquareGrid.DirectionMaze(dir) * distance;
            _gridToAbyss = false;
            _gridLinear = true;
            _gridBounce = true;
            SetGridMoveDir();
            _gridLandT = -1f;
            _gridStepT = 0f;
        }

        /// <summary>
        /// 시선을 미로 기준 좌표로 옮긴다. 시선은 반지름과 각도로 위치를 가지므로 좌표를 그 둘로 바꾼다.
        /// p(미로 기준 좌표)를 사용하며, 시선의 반지름과 각도를 바꾼다. 한가운데면 각도는 그대로 둔다.
        /// </summary>
        private void SetCursorLocal(Vector2 p)
        {
            _cursor.Radius = p.magnitude;
            if (p.sqrMagnitude > 1e-10f) _cursor.Angle = Mathf.Repeat(Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg, 360f);
        }

        /// <summary>
        /// 들여다보는 중의 시선을 벽 판정 없이 미로 기준 좌표로 옮기고, 걸음과 밀려남을 멈춘다. flash가 켜져 있으면 시선을 번쩍인다.
        /// mazeLocal, flash를 사용하며, 시선 위치, _velocity, 걸음 상태, _lastLayer, _bumpFlash를 바꾼다. 들여다보는 중이 아니면 아무것도 하지 않는다.
        /// </summary>
        public void WarpGazeTo(Vector2 mazeLocal, bool flash)
        {
            if (_mode != Mode.Gaze || _inAbyss || _maze == null || _cursor == null) return;
            StopBump();
            _velocity = Vector2.zero;
            _gridStepT = -1f;
            _gridLandT = -1f;
            _cursor.Stretch = Vector2.zero;
            SetCursorLocal(mazeLocal);
            _lastLayer = _maze.LayerOfRing(_cursor.Ring);
            if (!flash) return;
            _bumpFlash = 1f;
            StartGlitch();
        }

        /// <summary>
        /// 들여다보는 중의 시선을 벽 판정 없이 칸 한가운데로 옮기고, 속도와 밀려남을 멈춘 뒤 시선을 번쩍인다.
        /// ring, sector(미로 기준)를 사용하며, 시선 위치, _velocity, _lastLayer, _bumpFlash를 바꾼다. 들여다보는 중이 아니면 아무것도 하지 않는다.
        /// </summary>
        public void WarpGaze(int ring, int sector)
        {
            if (_mode != Mode.Gaze || _inAbyss || _maze == null || _cursor == null) return;
            StopBump();
            _velocity = Vector2.zero;
            _gridStepT = -1f;
            _gridLandT = -1f;
            _cursor.Stretch = Vector2.zero;
            _cursor.SnapTo(ring, sector);
            _lastLayer = _maze.LayerOfRing(_cursor.Ring);
            _bumpFlash = 1f;
            StartGlitch();
        }

        /// <summary>
        /// 에디트 모드 버튼용으로 화면 방향으로 editNudge만큼 움직인다.
        /// dir을 사용하며, 시선 위치를 바꾼다.
        /// </summary>
        public void Nudge(Vector2 dir)
        {
            if (_mode != Mode.Gaze) return;
            // 화면 기준 이동량을 미로 기준으로 변환
            MoveBy(ScreenToMaze(dir.normalized * _editNudge));
        }

        /// <summary>
        /// 미로 기준 이동량만큼 시선을 옮긴다. 벽에 막히면 그 축만 막고 나머지 축으로 미끄러진다.
        /// delta를 사용하며, 시선의 반지름과 각도를 바꾼다.
        /// </summary>
        public void MoveBy(Vector2 delta)
        {
            if (_maze == null || _cursor == null) return;
            int steps = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / 0.04f));
            Vector2 step = delta / steps;
            for (int i = 0; i < steps && _mode == Mode.Gaze; i++)
            {
                float r = _cursor.Radius;
                float a = _cursor.Angle;
                if (_inAbyss) { MoveInAbyss(step); continue; }
                float rad = a * Mathf.Deg2Rad;
                var radialU = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                var tangentU = new Vector2(-Mathf.Sin(rad), Mathf.Cos(rad));
                float dr = Vector2.Dot(step, radialU);
                float dTan = Vector2.Dot(step, tangentU);
                float len = step.magnitude;
                // 이번 걸음에서 막힌 축만 따로 보고, 끝나면 이번 이동 전체의 기록에 합친다.
                int hitRadialBefore = _hitRadial;
                int hitTangentBefore = _hitTangent;
                _hitRadial = 0;
                _hitTangent = 0;

                if (Mathf.Abs(dr) > 1e-6f) ResolveRadial(ref r, ref a, dr);
                if (_mode != Mode.Gaze) return;
                bool radialBlocked = _hitRadial != 0;
                if (_cornerAssist && radialBlocked && !_inAbyss)
                {
                    // 주로 안쪽/바깥쪽으로 가려던 걸음이면 옆 칸 입구로 비켜 가고, 아니면 벽을 따라 제 속도로 미끄러진다.
                    bool rounded = Mathf.Abs(dr) > Mathf.Abs(dTan) && TryRoundCorner(r, ref a, dr, len);
                    if (!rounded && Mathf.Abs(dTan) >= _slideMinRatio * len) dTan = Mathf.Sign(dTan) * len;
                }
                if (!_inAbyss && Mathf.Abs(dTan) > 1e-6f) ResolveAngular(ref r, ref a, dTan);
                // 둘레로 막혔으면 남은 걸음을 안쪽/바깥쪽 이동에 돌려 벽을 따라 제 속도로 미끄러진다.
                if (_cornerAssist && _hitTangent != 0 && !radialBlocked && !_inAbyss && Mathf.Abs(dr) >= _slideMinRatio * len)
                {
                    ResolveRadial(ref r, ref a, Mathf.Sign(dr) * (len - Mathf.Abs(dr)));
                    if (_mode != Mode.Gaze) return;
                }

                if (_hitRadial == 0) _hitRadial = hitRadialBefore;
                if (_hitTangent == 0) _hitTangent = hitTangentBefore;
                _cursor.Radius = r;
                _cursor.Angle = Mathf.Repeat(a, 360f);
            }
            OnMoved();
        }

        /// <summary>
        /// 파편을 읽은 뒤 지금 시선이 있는 층을 뺀 나머지 층의 벽을 무작위로 새로 만든다. Play 중에는 바뀌는 모습을 파문 교차 전환으로 보여 준다.
        /// 지금 시선의 층을 사용하며, 미로의 벽과 문구, _wallChange의 연출 상태, _respawnEffectT를 바꾼다.
        /// </summary>
        public void RespawnMaze()
        {
            // 벽을 다시 만들지 않아도 읽은 파편 수만큼 상처 무늬를 새긴다.
            if (!_respawnMazeAfterReading || _maze == null) { UpdateComplexityStage(); return; }
            int keep = _cursor != null ? _maze.LayerOfRing(_cursor.Ring) : -1;
            // 깜빡임이나 다른 벽 변화 연출과 겹치지 않을 때만 옛 벽을 잔상으로 남긴다.
            bool animate = Application.isPlaying && _blinkPhase < 0f && !_wallChange.IsPlaying;
            if (animate) _wallChange.Capture(_maze, keep);
            _maze.Generate(UnityEngine.Random.Range(1, 999999), keep);
            if (animate)
            {
                _wallChange.Begin();
                _wallChange.Tick(0f);
                _respawnEffectT = 0f;
            }
            // 벽을 새로 만든 뒤에 단계를 올려야 모든 층의 새 상처가 금이 번지듯 새겨진다.
            UpdateComplexityStage();
            _message = Strings.Get("msg.respawn");
        }

        /// <summary>
        /// 숨은 벽의 표시를 지금 의심 상태에 바로 맞춘다. 연출 없이 보이거나 숨긴다.
        /// DoubtCleared를 사용하며, 미로의 HiddenWallAlpha와 _doubtWasCleared를 바꾼다.
        /// </summary>
        private void SyncHiddenWalls()
        {
            _doubtWasCleared = DoubtCleared;
            if (_maze != null) _maze.HiddenWallAlpha = _doubtWasCleared ? 1f : 0f;
        }

        /// <summary>
        /// 지금 손님의 주운 파편 수(테스트로 정한 단계가 있으면 그 단계)를 미로의 복잡도 단계로 정한다.
        /// Fragments의 수집 상태, _stageOverride, 미로의 ComplexityStages를 사용하며, 미로의 복잡도 단계와 무늬 벽을 바꾼다.
        /// </summary>
        private void UpdateComplexityStage()
        {
            if (_maze == null) return;
            int stage = _stageOverride >= 0 ? _stageOverride : Fragments.Count(f => f.Collected);
            _maze.SetComplexityStage(Mathf.Min(stage, _maze.ComplexityStages));
        }

        /// <summary>
        /// 테스트용으로 상처 단계를 바로 정한다. 정한 단계는 파편을 읽어도 바뀌지 않고, 리셋하면 풀린다.
        /// stage(음수면 주운 파편 수를 다시 따른다)를 사용하며, _stageOverride와 미로의 복잡도 단계를 바꾼다.
        /// </summary>
        public void SetStageOverride(int stage)
        {
            _stageOverride = stage;
            UpdateComplexityStage();
        }

        /// <summary>
        /// 파편을 읽은 뒤의 벽 변화 연출을 한 프레임 진행하고, 연출 시간이 지나면 정리한다.
        /// dt와 _wallChange.Duration을 사용하며, _respawnEffectT와 파문, 잔상, 새 벽의 표시값을 바꾼다.
        /// </summary>
        private void TickRespawnEffect(float dt)
        {
            _respawnEffectT += dt;
            if (_respawnEffectT < _wallChange.Duration) { _wallChange.Tick(_respawnEffectT); return; }
            StopRespawnEffect();
        }

        /// <summary>
        /// 파편을 읽은 뒤의 벽 변화 연출을 바로 정리한다. 재생 중이 아니면 아무것도 하지 않는다.
        /// _respawnEffectT를 사용하며, _respawnEffectT와 _wallChange의 연출 상태를 바꾼다.
        /// </summary>
        private void StopRespawnEffect()
        {
            if (_respawnEffectT < 0f) return;
            _respawnEffectT = -1f;
            _wallChange.Finish();
        }

        /// <summary>
        /// 눈을 깜빡인다. 이미 깜빡이는 중이면 무시하고, 이번 연출 후보와 미로가 돌 칸 수, 방향을 정한다.
        /// 후보 목록, 칸 수 범위, _blinkTurnLimitDeg를 사용하며, 깜빡임 단계와 재생 후보, 이번 회전량을 바꾼다.
        /// </summary>
        public void Blink()
        {
            // 칸 단위로 돌고 처음 방향에서 제한 각도를 넘으면 반대로 돈다.
            if (_blinkPhase >= 0f || _blinkPresets.Length == 0) return;
            // 깜빡임이 시작되면 파편을 읽은 뒤의 벽 변화 연출을 정리한다.
            StopRespawnEffect();
            // 깜빡임이 끝날 때까지 시작할 때 고른 후보를 유지한다.
            _activePreset = _blinkPresets[Mathf.Clamp(_blinkPresetIndex, 0, _blinkPresets.Length - 1)];
            _blinkOpenFrom = Mathf.Max(0.01f, _activePreset.CloseSeconds) + Mathf.Max(0.01f, _activePreset.HoldSeconds);
            _blinkPhase = 0f;
            // 밀려남과 초점 요동을 멈춘다.
            StopBump();
            _blinkTurnFrom = _mazeTurnDeg;
            float sectorDeg = _maze != null ? _maze.SectorDeg : 0f;
            int sectors = UnityEngine.Random.Range(_blinkTurnMinSectors, _blinkTurnMaxSectors + 1);
            float direction = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            _blinkTurnDelta = direction * sectors * sectorDeg;
            if (Mathf.Abs(_mazeTurnDeg + _blinkTurnDelta) > _blinkTurnLimitDeg + 0.01f) _blinkTurnDelta = -_blinkTurnDelta;
        }

        /// <summary>
        /// 들여다보는 동안 부담감을 채운다. 신뢰가 높을수록 느리게 차고, 가득 차면 leave 엔딩을 시작한다.
        /// dt와 상대의 신뢰를 사용하며, _burden과 모드를 바꾼다.
        /// </summary>
        private void TickBurden(float dt)
        {
            int trust = _person != null ? Mathf.Max(0, _person.Trust) : 0;
            float seconds = Mathf.Max(0.1f, _burdenFillSeconds + _burdenSecondsPerTrust * trust);
            _burden = Mathf.Min(1f, _burden + dt / seconds);
            QueueBurdenTriggers();
            if (_burden < _burdenLimit) return;
            EndByBurden();
        }

        /// <summary>
        /// 부담감이 burden 계기 장면의 값에 닿았으면 그 계기를 기다리는 줄에 넣는다.
        /// 지금 대화의 장면들과 _burden, _firedTriggers를 사용하며, _pendingTriggers를 바꾼다.
        /// </summary>
        private void QueueBurdenTriggers()
        {
            DialogueScript s = Script;
            if (!_mazeStage || s == null) return;
            foreach (DialogueScript.Node n in s.Nodes)
            {
                if (!n.Trigger.StartsWith(TRIGGER_BURDEN) || _firedTriggers.Contains(n.Trigger)) continue;
                if (float.TryParse(n.Trigger.Substring(TRIGGER_BURDEN.Length), NumberStyles.Float, CultureInfo.InvariantCulture, out float at) && _burden >= at)
                    QueueTrigger(n.Trigger);
            }
        }

        /// <summary>
        /// 부담감이 가득 차서 상담을 끝낸다. leave 엔딩이 없는 손님이면 시선만 거둔다.
        /// _burdenEndLine과 지금 손님의 엔딩 목록을 사용하며, 모드를 엔딩 또는 대화로 바꾼다.
        /// </summary>
        private void EndByBurden()
        {
            string line = Personalize(Strings.Get("msg.burden_end", _burdenEndLine));
            if (FindEnding("leave") != null) StartEnding("leave", line);
            else ExitGaze(line);
        }

        /// <summary>
        /// 들여다본 시간을 쌓아 _blinkInterval초마다 눈을 깜빡인다.
        /// dt를 사용하며, _blinkElapsed와 깜빡임 단계를 바꾼다.
        /// </summary>
        private void TickBlink(float dt)
        {
            // 깜빡임이 끝난 뒤부터 다음 깜빡임 시간을 셈
            if (_blinkInterval <= 0f || _blinkPhase >= 0f) return;
            _blinkElapsed += dt;
            if (_blinkElapsed < _blinkInterval) return;
            _blinkElapsed -= _blinkInterval;
            Blink();
        }

        // 심연과 결말

        /// <summary>
        /// 가장 반짝이는 파편에 닿아 마음이 들린다. 신뢰와 열쇠 파편에 따라 truth / half 엔딩이 된다.
        /// 상대의 신뢰와 열쇠 파편을 사용하며, 엔딩을 시작한다. CoreTouchOverride가 있으면 엔딩 대신 그것을 부른다.
        /// </summary>
        public void TouchCore()
        {
            if (_core != null) _core.Touch();
            if (CoreTouchOverride != null) { CoreTouchOverride(); return; }
            int trust = _person != null ? _person.Trust : 0;
            // key_flag가 정해져 있으면 그 파편을 주웠을 때만 충족된다. 파편을 못 찾았으면 충족되지 않는다.
            bool keyOk = string.IsNullOrEmpty(_keyFlag) ? _keyFragment == null || _keyFragment.Collected : _keyFragment != null && _keyFragment.Collected;
            StartEnding(trust >= _truthTrust && keyOk ? "truth" : "half", null);
        }

        /// <summary>
        /// 엔딩을 시작한다.
        /// id와 prefix(엔딩 대사 앞에 먼저 보여줄 한 줄)를 사용하며, 모드를 Ending으로 바꾸고 첫 줄을 띄운다.
        /// </summary>
        public void StartEnding(string id, string prefix)
        {
            _mode = Mode.Ending;
            _inAbyss = false;
            _velocity = Vector2.zero;
            _pendingTriggers.Clear();
            _lineQueue.Clear();
            _barkT = 0f;
            // 밀려남과 초점 요동을 멈춘다.
            StopBump();
            if (_cursor != null) _cursor.Visible = false;
            _currentEnding = id;
            _responseLines.Clear();
            _endingLines = BuildEndingLines(FindEnding(id), prefix);
            _heartIndex = 0;
            ShowHeartLine();
        }

        /// <summary>
        /// 엔딩 대사를 다음 줄로 넘긴다. 입력은 GameFlow가 받아서 이 메서드를 부른다.
        /// 입력값은 없으며, 엔딩 줄 번호와 문구를 바꾼다.
        /// </summary>
        public void NextHeartLine()
        {
            if (_mode != Mode.Ending || _heartIndex >= EndingLines.Count - 1) return;
            _heartIndex++;
            ShowHeartLine();
        }

        // 대화

        /// <summary>
        /// 선택지를 고를 수 있는지 판단한다.
        /// o의 need 플래그들을 사용하며, 모두 켜져 있으면 true를 반환한다.
        /// </summary>
        public bool IsAvailable(DialogueScript.Choice o) => o != null && Flags.AllSet(o.Need);

        /// <summary>
        /// 지금 장면에서 보여줄 선택지 목록을 만든다. 시작 장면이 아니면 맨 끝에 뒤로가기가 붙는다.
        /// 지금 장면과 플래그를 사용하며, 선택지 목록을 반환한다 (매번 같은 리스트를 다시 채운다).
        /// </summary>
        public IReadOnlyList<ChoiceView> CurrentChoices()
        {
            _choices.Clear();
            DialogueScript.Node node = CurrentNode;
            if (node == null) return _choices;
            // 이미 고른 안 좋은 말을 목록에서 제외
            foreach (int i in VisibleChoiceIndices(node))
            {
                DialogueScript.Choice c = node.Choices[i];
                bool ok = IsAvailable(c);
                _choices.Add(new ChoiceView
                {
                    Text = c.Text,
                    Available = ok,
                    Missing = ok ? "" : string.Join(", ", c.Need.Where(f => !Flags.IsOn(f))),
                });
            }
            if (CanGoBack)
                _choices.Add(new ChoiceView
                {
                    Text = string.IsNullOrEmpty(node.BackLabel) ? Strings.Get("dialogue.back", DialogueScript.DefaultBackLabel) : node.BackLabel,
                    Available = true,
                    IsBack = true,
                    Missing = "",
                });
            return _choices;
        }

        /// <summary>
        /// 지금 손님의 미로에서 지나갈 수 있는 문의 수를 센다.
        /// 활성화된 문과 _person을 사용하며, 열린 문의 수를 반환한다.
        /// </summary>
        private int OpenGateCount() => _maze.GetComponentsInChildren<MazeGate>(false).Count(g => g.CanPass(_person));

        /// <summary>
        /// 숫자키로 고른 번호를 처리한다. 공통 선택지의 번호면 처음 이야기로 돌아가고, 아니면 그 선택지를 고른다.
        /// 화면 번호 index와 공통 선택지 표시 여부를 사용하며, ReturnToStart 또는 ChooseOption이 바꾸는 상태를 바꾼다.
        /// </summary>
        private void PressChoice(int index)
        {
            if ((CanReturnToStart || CanResumeMaze) && index == CurrentChoices().Count) ChooseCommonChoice();
            else ChooseOption(index);
        }

        /// <summary>
        /// 공통 선택지를 고른다. 미로 스테이지의 대화면 미로로 돌아가고, 시작 대화면 처음 이야기로 돌아간다. UI 버튼에서 쓴다.
        /// 입력값은 없으며, ResumeMaze 또는 ReturnToStart가 바꾸는 상태를 바꾼다.
        /// </summary>
        public void ChooseCommonChoice()
        {
            // 조합 대화에서는 조합을 그만두고 미로로 돌아간다. 추리 질문을 지워 대화 칸이 내려가게 한다.
            if (_combineNode != null && CanResumeMaze)
            {
                _combineNode = null;
                _message = "";
                ResumeMaze();
                CombineFinished?.Invoke(null);
            }
            else if (CanResumeMaze) ResumeMaze();
            else ReturnToStart();
        }

        /// <summary>
        /// 장면에서 화면에 보일 선택지의 CSV 순번을 모은다.
        /// node와 _usedOptions를 사용하며, 다시 채운 _visibleChoiceIndices를 반환한다.
        /// </summary>
        private List<int> VisibleChoiceIndices(DialogueScript.Node node)
        {
            _visibleChoiceIndices.Clear();
            for (int i = 0; i < node.Choices.Count; i++)
                if (!IsHiddenChoice(node, i)) _visibleChoiceIndices.Add(i);
            return _visibleChoiceIndices;
        }

        /// <summary>
        /// 이미 고른 안 좋은 말이라 숨겨야 하는지 판단한다.
        /// node와 CSV 순번 index, _usedOptions를 사용하며, 숨겨야 하면 true를 반환한다.
        /// </summary>
        private bool IsHiddenChoice(DialogueScript.Node node, int index)
        {
            // 안 좋은 말 판정을 IsWrongChoice로 모음
            // 신뢰와 동공만 바꾸는 좋은 말도 고른 뒤에는 숨긴다
            DialogueScript.Choice c = node.Choices[index];
            return (IsWrongChoice(c) || IsPlainGoodChoice(c)) && _usedOptions.Contains(node.Id + ":" + index);
        }

        /// <summary>
        /// 신뢰와 동공만 바꾸는 좋은 말인지 판단한다. 장면 이동, 엔딩, 플래그, 휴식 신호, 감정 변화가 하나도 없어야 한다.
        /// c의 Trust, Dilation, Goto, Ending, Set, Rest, Emotion을 사용하며, 해당하면 true를 반환한다.
        /// </summary>
        private static bool IsPlainGoodChoice(DialogueScript.Choice c)
        {
            bool good = c.Trust > 0 || c.Dilation > 0f;
            bool story = !string.IsNullOrEmpty(c.Goto) || !string.IsNullOrEmpty(c.Ending) || c.Set.Length > 0
                || !string.IsNullOrEmpty(c.Rest) || c.Emotion.HasValue;
            return good && !story;
        }

        /// <summary>
        /// 안 좋은 말(신뢰 또는 동공이 내려가고 오르는 값이 없는 선택지)인지 판단한다.
        /// c의 Trust와 Dilation을 사용하며, 안 좋은 말이면 true를 반환한다.
        /// </summary>
        private static bool IsWrongChoice(DialogueScript.Choice c)
        {
            return c.Trust <= 0 && c.Dilation <= 0f && (c.Trust < 0 || c.Dilation < 0f);
        }

        /// <summary>
        /// 대화 선택지를 고른다. 좋은 말은 한 번만 통하며, 신뢰가 바닥나면 leave 엔딩이 된다.
        /// 마지막 번호가 뒤로가기면 이전 장면으로 돌아간다.
        /// index를 사용하며, 상대의 신뢰와 동공, 부담감, 플래그, 문구, 대화 장면 또는 엔딩을 바꾼다.
        /// </summary>
        public void ChooseOption(int index)
        {
            if (_mode == Mode.Ending || IsReadingResponse) return;
            if (_mode == Mode.Gaze) { _message = Strings.Get("msg.no_talk_in_gaze"); return; }
            DialogueScript.Node node = CurrentNode;
            if (node == null || index < 0) return;
            // 화면 번호를 CSV 순번으로 변환
            List<int> visible = VisibleChoiceIndices(node);
            if (index == visible.Count && CanGoBack) { GoBack(); return; }
            if (index >= visible.Count) return;
            int choiceIndex = visible[index];
            DialogueScript.Choice o = node.Choices[choiceIndex];
            if (!IsAvailable(o)) { _message = Strings.Get("msg.locked_choice"); return; }

            // 같은 말을 반복해서 신뢰를 올릴 수 없게 좋은 말은 한 번만 통한다.
            // 다른 장면으로 넘어가는 말이면 수치는 다시 주지 않고 그 장면으로만 간다 (뒤로 갔다가 다시 들어올 때).
            // 기록 키를 CSV 순번 기준으로 저장
            string key = node.Id + ":" + choiceIndex;
            bool helpful = o.Trust > 0 || o.Dilation > 0f;
            if (helpful && _usedOptions.Contains(key))
            {
                if (!string.IsNullOrEmpty(o.Goto) && string.IsNullOrEmpty(o.Ending))
                {
                    // 다른 장면으로 넘어가는 말은 다시 골라도 대화 기록에 남긴다.
                    DialogueLog.Add("", LogText(() => o.Text), true);
                    DialogueLog.Add(Name, LogText(() => o.Response), false, FieldNPC.PortraitOf(Name));
                    ShowResponse(o.Response, "", o.Goto, null);
                }
                else _message = Strings.Get("msg.already", ("name", Strings.Name(Name)));
                return;
            }
            _usedOptions.Add(key);
            // 고른 말을 대화 기록에 남긴다.
            DialogueLog.Add("", LogText(() => o.Text), true);

            // 선택 전에 열려 있던 문 수를 기억
            int openBefore = OpenGateCount();
            if (_person != null)
            {
                _person.Trust += o.Trust;
                // 옳은 대답의 신뢰를 문 판정용으로 따로 누적
                if (o.Trust > 0) _person.EarnedTrust += o.Trust;
                _person.Dilation = Mathf.Clamp01(_person.Dilation + o.Dilation);
            }
            float burdenBefore = _burden;
            if (helpful) _burden = Mathf.Max(0f, _burden - _burdenRelief);
            // 안 좋은 말을 고르면 부담감을 올린다.
            if (IsWrongChoice(o)) _burden = Mathf.Min(1f, _burden + _burdenWrongChoice);
            // 열쇠로 연 문 앞 대화는 대화가 끝날 때 문 플래그를 켠다.
            foreach (string f in o.Set)
            {
                if (_autoTalk) _deferredFlags.Add(f);
                else Flags.Set(f);
            }
            // 선택지의 emotion 값으로 감정 변경
            if (o.Emotion.HasValue) ChangeEmotion(o.Emotion.Value);
            // 결과 분기 조건이 모두 맞을 때만 엔딩으로 가고, 아니면 일반 선택지처럼 진행한다.
            if (!string.IsNullOrEmpty(o.Ending) && Flags.AllSet(o.EndingNeed)) { StartEnding(o.Ending, o.Response); return; }
            var sb = new StringBuilder();
            // 신뢰 안내와 문 안내를 따로 붙인다. 문은 선택지가 켠 플래그로 열린다.
            if (o.Trust > 0) sb.Append("\n" + Strings.Get("msg.trust_up_no_gate"));
            if (OpenGateCount() > openBefore) sb.Append("\n" + Strings.Get("msg.gate_open"));
            if (o.Trust < 0) sb.Append(Strings.Get("msg.trust_down", "") is string td && td.Length > 0 ? "\n" + td : "");
            if (o.Dilation > 0.05f) sb.Append("\n" + Strings.Get("msg.dilation_up"));
            if (o.Dilation < -0.05f) sb.Append("\n" + Strings.Get("msg.dilation_down"));
            if (_burden < burdenBefore) sb.Append("\n" + Strings.Get("msg.burden_down"));
            // 부담감이 오른 선택지에 증가 문구를 붙인다.
            if (_burden > burdenBefore) sb.Append("\n" + Strings.Get("msg.burden_up"));
            // rest 대사가 있는 선택지를 처음 고르면 휴식 신호를 켠다.
            if (!string.IsNullOrEmpty(o.Rest)) { _restRequested = true; _restLine = o.Rest; }
            bool leave = _person != null && _person.Trust <= _leaveTrust && FindEnding("leave") != null;
            // 신뢰 leave가 아니고 부담감이 가득 찼으면 _burdenEndLine으로 끝낸다.
            if (!leave && _burden > burdenBefore && _burden >= _burdenLimit) { EndByBurden(); return; }
            // 엔딩으로 이어지지 않을 때만 반응을 남긴다. 엔딩이면 엔딩 줄로 남는다.
            if (!leave) DialogueLog.Add(Name, LogText(() => o.Response), false, FieldNPC.PortraitOf(Name));
            // 열쇠로 연 문 앞 대화는 장면 설명, 내 말, 반응 순서로 한 줄씩 보인다.
            string response = _autoTalk ? AutoTalkLines(node, o) : o.Response;
            ShowResponse(response, sb.ToString(), o.Goto, leave ? o.Response : null);
        }

        /// <summary>
        /// 선택지 결과를 메시지 줄에 띄운다. 결과가 여러 줄이면 첫 줄만 띄우고 장면 이동을 마지막 줄 뒤로 미룬다. leave 판정이면 결과 줄을 앞줄로 leave 엔딩을 시작한다.
        /// response(줄바꿈으로 나눈 결과), notes(마지막 줄 뒤에 붙일 안내 문구), gotoId, leaveLine(leave 엔딩 앞줄, 판정이 없으면 null)을 사용하며,
        /// _message와 결과 넘기기 상태를 바꾸고, 한 줄이면 바로 엔딩이나 장면 이동을 한다.
        /// </summary>
        private void ShowResponse(string response, string notes, string gotoId, string leaveLine)
        {
            _responseLines.Clear();
            // leave 엔딩이면 결과 줄을 엔딩 앞줄로 넘겨 엔딩 안에서 한 줄씩 보인다 (같은 줄을 두 번 보이지 않게).
            if (leaveLine != null) { StartEnding("leave", leaveLine); return; }
            string[] lines = (response ?? "").Split('\n');
            if (lines.Length <= 1)
            {
                _message = (response ?? "") + notes;
                AfterResponse(gotoId);
                return;
            }
            _responseLines.AddRange(lines);
            _responseLines[_responseLines.Count - 1] += notes;
            _responseIndex = 0;
            _pendingGoto = gotoId;
            _message = _responseLines[0];
        }

        /// <summary>
        /// 선택지 결과를 다음 줄로 넘긴다. 마지막 줄 다음이면 미뤄 둔 장면 이동을 한다. 입력은 GameFlow가 받아서 이 메서드를 부른다.
        /// 입력값은 없으며, 결과 줄 번호와 _message, 대화 장면 또는 엔딩을 바꾼다.
        /// </summary>
        public void NextResponseLine()
        {
            if (!IsReadingResponse) return;
            if (_responseIndex < _responseLines.Count - 1)
            {
                _responseIndex++;
                _message = _responseLines[_responseIndex];
                return;
            }
            // 마지막 줄은 메시지 줄에 남긴 채 다음 장면으로 간다.
            string gotoId = _pendingGoto;
            _responseLines.Clear();
            _pendingGoto = null;
            _responseDoneFrame = Time.frameCount;
            AfterResponse(gotoId);
        }

        /// <summary>
        /// 선택지 반응을 다 보인 뒤 다음으로 넘어간다. @maze면 미로 스테이지를 시작하고, 장면 id면 그 장면으로 간다.
        /// 갈 곳이 없으면 시작 대화에서는 그 장면에 머물고, 미로 스테이지의 대화에서는 미로로 돌아간다.
        /// gotoId를 사용하며, 지금 장면 또는 모드를 바꾼다.
        /// </summary>
        private void AfterResponse(string gotoId)
        {
            if (_combineNode != null)
            {
                FinishCombineTalk();
                return;
            }
            if (_autoTalk)
            {
                FinishAutoTalk();
                return;
            }
            if (gotoId == DialogueScript.MazeGoto) StartMazeStage();
            else if (!string.IsNullOrEmpty(gotoId)) GoTo(gotoId);
            else if (_mazeStage && _mode == Mode.Talk) ResumeMaze();
        }

        /// <summary>
        /// 다른 장면으로 간다. 이미 지나온 장면이면 그곳까지 되감는다 (뒤로가기가 꼬이지 않게).
        /// id를 사용하며, 지금 장면과 지나온 장면 목록을 바꾼다.
        /// </summary>
        public void GoTo(string id)
        {
            DialogueScript s = Script;
            if (s == null || s.Find(id) == null) return;
            DialogueScript.Node cur = CurrentNode;
            if (cur != null && cur.Id == id) return;
            int seen = _nodeHistory.LastIndexOf(id);
            if (seen >= 0) _nodeHistory.RemoveRange(seen, _nodeHistory.Count - seen);
            else if (cur != null) _nodeHistory.Add(cur.Id);
            _currentNodeId = id;
        }

        /// <summary>
        /// 바로 전 장면으로 돌아간다 ('다른 질문을 해볼까요?').
        /// 지나온 장면 목록을 사용하며, 지금 장면과 문구를 바꾼다.
        /// </summary>
        public void GoBack()
        {
            DialogueScript s = Script;
            DialogueScript.Node node = CurrentNode;
            if (s == null || node == null) return;
            _message = string.IsNullOrEmpty(node.BackLabel) ? Strings.Get("dialogue.back", DialogueScript.DefaultBackLabel) : node.BackLabel;
            if (_nodeHistory.Count > 0)
            {
                _currentNodeId = _nodeHistory[_nodeHistory.Count - 1];
                _nodeHistory.RemoveAt(_nodeHistory.Count - 1);
            }
            else _currentNodeId = s.Root != null ? s.Root.Id : "";
        }

        /// <summary>
        /// 첫 번째 선택지를 고른다. UI 버튼에서 쓴다.
        /// 입력값은 없으며, ChooseOption(0)과 같은 상태를 바꾼다.
        /// </summary>
        public void ChooseOption0() => ChooseOption(0);

        /// <summary>
        /// 두 번째 선택지를 고른다. UI 버튼에서 쓴다.
        /// 입력값은 없으며, ChooseOption(1)과 같은 상태를 바꾼다.
        /// </summary>
        public void ChooseOption1() => ChooseOption(1);

        /// <summary>
        /// 세 번째 선택지를 고른다. UI 버튼에서 쓴다.
        /// 입력값은 없으며, ChooseOption(2)와 같은 상태를 바꾼다.
        /// </summary>
        public void ChooseOption2() => ChooseOption(2);

        /// <summary>
        /// 공통 선택지를 고르고 대화를 시작 장면으로 되돌린다. 신뢰, 동공, 파편, 이야기 기록은 그대로 둔다.
        /// 입력값은 없으며, 지금 장면과 지나온 장면 목록, 문구를 바꾼다.
        /// </summary>
        public void ReturnToStart()
        {
            if (!CanReturnToStart) return;
            // CSV 대화의 시작 장면으로 돌아가고 지나온 장면 목록을 비운다.
            _currentNodeId = Script.Root.Id;
            _nodeHistory.Clear();
            _message = Strings.Get("msg.return", _returnMessage);
        }

        /// <summary>
        /// 지금 케이스에서 모은 파편 목록을 글로 만든다.
        /// 활성화된 파편들을 사용하며, 화면에 보일 요약 글을 반환한다.
        /// </summary>
        public string CollectedSummary()
        {
            MemoryFragment[] all = Fragments;
            string[] got = all.Where(f => f.Collected).Select(f => "· " + f.Title).ToArray();
            return Strings.Get("ui.fragments", ("got", got.Length), ("all", all.Length)) + "\n"
                + (got.Length > 0 ? string.Join("\n", got) : Strings.Get("ui.fragments_none"));
        }

        /// <summary>
        /// 만남을 시작할 때 안내 문구를 보여준다. 휴식 신호를 보고 쉬어 준 뒤라면 부담감을 줄이고 돌아온 문구를 보여준다.
        /// first(처음 만나는지)와 _restAccepted를 사용하며, 문구와 _burden, _restAccepted를 바꾼다.
        /// </summary>
        public void ShowEncounterGuide(bool first)
        {
            _message = first ? Strings.Get("msg.first_guide", _firstGuide) : Strings.Get("msg.again_guide", _againGuide);
            if (!_restAccepted) return;
            // 막대가 내려가는 모습이 보이도록 돌아왔을 때 줄인다.
            _restAccepted = false;
            _burden = Mathf.Max(0f, _burden - _burdenRestRelief);
            _message = Strings.Get("msg.rest_return", _restReturnMessage);
        }

        /// <summary>
        /// 휴식 신호 중 Q를 눌러 쉬어 주기로 한 것을 기록한다.
        /// 입력값은 없으며, _restRequested와 _restAccepted를 바꾼다.
        /// </summary>
        public void AcceptRest()
        {
            _restRequested = false;
            _restAccepted = true;
        }

        /// <summary>
        /// 만남을 처음 상태로 되돌린다.
        /// 입력값은 없으며, 모드와 대화 진행, 상대 상태, 안내 문구, 파편, 층 회전, 시선 위치를 초기화한다.
        /// </summary>
        public void ResetAll()
        {
            _mode = Mode.Talk;
            _inAbyss = false;
            _reading = false;
            _heartIndex = 0;
            _currentEnding = "";
            _endingLines = null;
            _responseLines.Clear();
            _pendingGoto = null;
            _usedOptions.Clear();
            if (_core != null) _core.ResetState();
            DialogueScript script = Script;
            _currentNodeId = script != null && script.Root != null ? script.Root.Id : "";
            _nodeHistory.Clear();
            // 이 대화의 선택지가 켜는 플래그는 만남을 다시 시작하면 끈다 (필드에서 켠 플래그는 유지).
            if (script != null) foreach (string f in script.FlagsSet()) Flags.Set(f, false);
            _message = IntroText;
            _blinkAmount = 0f;
            _blinkPhase = -1f;
            _blinkElapsed = 0f;
            // 진행 중인 화면 회전 각도를 바로 지움
            ClearBlinkVisual();
            // 진행 중인 벽 변화 연출을 바로 정리
            _wallChange.Finish();
            _respawnEffectT = -1f;
            // 시작 대화부터 다시 하고, 미로 스테이지의 계기와 한마디를 지운다.
            _mazeStage = false;
            _firedTriggers.Clear();
            _pendingTriggers.Clear();
            _barkT = 0f;
            _pickedFragment = null;
            _readyGatesBefore.Clear();
            _gateHintPending = false;
            _lineQueue.Clear();
            _consumedClues.Clear();
            _madeKeys.Clear();
            _madeKeyColors.Clear();
            _combineNode = null;
            IsCombining = false;
            CombineFirst = null;
            _keyTalkPending = false;
            _autoTalk = false;
            _deferredFlags.Clear();
            _lastBlockedGate = null;
            _questionGate = null;
            ActiveGateQuestion = null;
            // 밀려남과 초점 요동을 눈물 초점 복원보다 먼저 멈춘다.
            StopBump();
            // 잠긴 문 접촉 횟수를 0으로 되돌린다.
            ResetGatePush();
            // 휴식 상태와 눈물 신호를 바로 해제
            _restRequested = false;
            _restAccepted = false;
            _tearCue.Clear(_maze, _eye, _pupil);
            // 감정을 시작 감정으로 되돌리고 눈 표현과 사물 표시를 맞춤
            ResetEmotion();
            // 깜빡임으로 돌아간 미로를 원래 각도로 복원
            SetMazeTurn(0f);
            _blinkRecoverT = 0f;
            _burden = 0f;
            _velocity = Vector2.zero;
            _gridStepT = -1f;
            _gridLandT = -1f;
            if (_cursor != null) _cursor.Stretch = Vector2.zero;
            // 옳은 대답으로 얻은 신뢰도 함께 초기화
            if (_person != null) { _person.Trust = 0; _person.EarnedTrust = 0; _person.Dilation = 0.2f; }
            ShowEncounterGuide(true);
            foreach (MemoryFragment f in Fragments) f.Collected = false;
            // 무늬 벽을 다시 열고 숨은 벽을 바로 숨긴다.
            ForceDoubtCleared = false;
            _stageOverride = -1;
            if (_maze != null) { _maze.SetComplexityStage(0); _maze.ClearDiscovered(); }
            SyncHiddenWalls();
            // 기억의 자리를 지우고, 회상 뒤에 나타나는 파편을 다시 숨긴다
            ResetFlashbackFragments();
            if (_maze != null) foreach (MazeLayer l in _maze.Layers) l.Offset = 0;
            if (_cursor != null) { _cursor.SnapTo(_startRing, _startSector); _cursor.Visible = false; }
        }

        /// <summary>
        /// 지금 손님 파편의 회상 본 상태를 지우고, _appearAfter가 있는 파편은 줍지 않은 상태로 숨긴다. 숨기기는 Play 중에만 한다.
        /// _activeCase를 사용하며, 파편의 회상 본 상태, 수집 상태, 활성 상태와 _pickupWait를 바꾼다.
        /// </summary>
        private void ResetFlashbackFragments()
        {
            _pickupWait.Clear();
            if (_activeCase == null) return;
            foreach (MemoryFragment f in _activeCase.Fragments())
            {
                f.ClearSeen();
                if (string.IsNullOrEmpty(f.AppearAfter)) continue;
                f.Collected = false;
                if (Application.isPlaying) f.Hide();
            }
        }

        // 감정

        /// <summary>
        /// 감정을 바꾸고 눈 표현 전환을 시작한다.
        /// 전환 중에 다시 바뀌면 진행 중인 전환을 끝 상태로 건너뛴다. 같은 감정이거나 에디트 모드면 아무것도 하지 않는다.
        /// emotion을 사용하며, _emotion과 눈 표현 전환 상태를 바꾼다.
        /// </summary>
        private void ChangeEmotion(ClientEmotion emotion)
        {
            if (!Application.isPlaying || emotion == _emotion) return;
            if (_lookT >= 0f)
            {
                _lookNow.CopyFrom(_lookTo);
                _lookT = -1f;
            }

            _emotion = emotion;
            _lookFrom.CopyFrom(_lookNow);
            _lookTo.CopyFrom(LookOf(emotion));
            _lookT = 0f;
        }

        /// <summary>
        /// 감정 전환을 한 프레임 진행하고 눈 표현을 눈 그림과 동공에 전달한다.
        /// 들여다보는 동안은 시선 피함을 0으로 두고, 대화로 돌아오면 _emotionEyeSeconds초에 걸쳐 되돌린다.
        /// dt와 전환 상태를 사용하며, _lookNow, _lookT, _gazeShiftWeight와 눈 그림, 동공의 감정 값을 바꾼다.
        /// </summary>
        private void TickEmotion(float dt)
        {
            float eyeSeconds = Mathf.Max(0.01f, _emotionEyeSeconds);
            if (_lookT >= 0f)
            {
                _lookT += dt;
                float t = Mathf.Clamp01(_lookT / eyeSeconds);
                _lookNow.Lerp(_lookFrom, _lookTo, Mathf.SmoothStep(0f, 1f, t));
                if (t >= 1f) _lookT = -1f;
            }
            _gazeShiftWeight = _mode == Mode.Gaze ? 0f : Mathf.MoveTowards(_gazeShiftWeight, 1f, dt / eyeSeconds);
            ApplyEmotionLook();
        }

        /// <summary>
        /// 지금 눈 표현 값을 눈 그림과 동공의 감정 입력에 쓴다. 시선 피함은 _gazeShiftMax 길이로 줄이고 적용 비율을 곱한다.
        /// _lookNow, _gazeShiftMax, _gazeShiftWeight를 사용하며, 눈 그림과 동공의 감정 값을 바꾼다.
        /// </summary>
        private void ApplyEmotionLook()
        {
            if (_eye == null || _pupil == null) return;
            _eye.EmotionClosed = _lookNow.LidClosed;
            _eye.EmotionTint = _lookNow.IrisTint;
            _eye.EmotionTearLevel = _lookNow.TearLevel;
            _pupil.EmotionTrembleDistance = _lookNow.TrembleDistance;
            _pupil.EmotionTrembleSpeed = _lookNow.TrembleSpeed;
            _pupil.EmotionShift = Vector2.ClampMagnitude(_lookNow.GazeShift, _gazeShiftMax) * _gazeShiftWeight;
        }

        /// <summary>
        /// 감정을 지금 손님의 시작 감정으로 되돌리고, 눈 표현을 연출 없이 그 감정에 맞춘다.
        /// _activeCase를 사용하며, _emotion, 전환 상태, 눈 그림과 동공의 감정 값을 바꾼다.
        /// </summary>
        private void ResetEmotion()
        {
            if (_activeCase != null) _emotion = _activeCase.StartEmotion;
            _lookT = -1f;
            _gazeShiftWeight = 1f;
            _lookNow.CopyFrom(LookOf(_emotion));
            ApplyEmotionLook();
        }

        /// <summary>
        /// 지금 손님의 감정 눈 표현을 찾는다. 없으면 기본 표현을 쓴다.
        /// emotion과 _activeCase를 사용하며, 눈 표현을 반환한다.
        /// </summary>
        private EmotionLook LookOf(ClientEmotion emotion)
        {
            EmotionLook look = _activeCase != null ? _activeCase.LookOf(emotion) : null;
            return look ?? DEFAULT_EMOTION_LOOK;
        }

        // 내부 처리

        /// <summary>
        /// 만남 화면의 키 입력을 처리한다. 파편을 읽는 중에는 넘기기 입력만 받는다.
        /// dt를 사용하며, 시선 이동과 시선 거두기, 대화 선택, 처음부터를 실행한다.
        /// </summary>
        private void HandleInput(float dt)
        {
            Vector2 move = Vector2.zero;
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;
            if (_reading)
            {
                // 찍히는 중의 Space는 GameFlow가 글자를 다 보여주는 데 쓰고, 다 찍힌 뒤의 입력으로 계속한다.
                bool next = (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                            || (pad != null && pad.buttonSouth.wasPressedThisFrame);
                // 회상 중의 진행 키는 회상 재생기가 받으므로 읽기를 끝내지 않는다
                if (next && !FlashbackPlayer.IsPlaying && _readT > 0.3f && !Typewriter.AnyTyping && !_typingPrev)
                {
                    _reading = false;
                    RespawnMaze();
                    FinishFragmentRead();
                }
                Steer(Vector2.zero, dt);
                return;
            }
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;

                // 결과 줄을 넘기는 동안 숫자는 받지 않는다. 줄 넘기기는 GameFlow가 한다.
                if (kb.rKey.wasPressedThisFrame) ResetAll();
                if (_mode == Mode.Talk && !BlockTalkKeys)
                {
                    // 공통 선택지의 번호가 바뀌므로 모든 숫자키를 같은 처리로 보냄
                    if (kb.digit1Key.wasPressedThisFrame) PressChoice(0);
                    else if (kb.digit2Key.wasPressedThisFrame) PressChoice(1);
                    else if (kb.digit3Key.wasPressedThisFrame) PressChoice(2);
                    else if (kb.digit4Key.wasPressedThisFrame) PressChoice(3);
                }
            }
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.04f) move += stick;
            }
            // 미로 중 대화 칸의 글은 Space(패드 A)로 넘긴다. 글이 찍히는 중이면 먼저 다 보여 준다.
            // 미로 대화의 마지막 반응 줄을 넘긴 프레임의 누름으로는 넘기지 않는다.
            bool skip = (kb != null && kb.spaceKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame);
            if (skip && MessageHoldsMaze && !BlockTalkKeys)
            {
                if (Typewriter.AnyTyping) Typewriter.SkipAll();
                else
                {
                    _message = "";
                    ShowNextLine();
                }
            }
            Steer(move, dt);
        }

        /// <summary>
        /// 안쪽/바깥쪽 이동을 벽과 문에 맞춰 보정한다.
        /// r, a(참조), dr을 사용하며, 보정된 반지름과 각도를 r, a에 쓴다. 가장 안쪽을 지나면 심연에 들어간다.
        /// 벽이나 잠긴 문에 막히면 막힌 방향을 _hitRadial에 기록한다.
        /// </summary>
        private void ResolveRadial(ref float r, ref float a, float dr)
        {
            int ring = _maze.RingAt(r);
            int s = _maze.SectorAt(a);
            float m = _wallMargin;
            float outerB = _maze.RingOuter(ring);
            float innerB = _maze.RingInner(ring);
            float target = r + dr;

            if (dr > 0f)
            {
                // 바깥쪽으로 움직인다.
                if (target <= outerB - m) { r = target; return; }
                if (ring > 0 && CanCrossArc(ring - 1, s, r, ref a)) { r = target; return; }
                r = Mathf.Min(r, outerB - m);
                // 바깥쪽으로 가다 막혔음을 기록하고, 막은 벽이 숨은 상처면 드러낸다.
                _hitRadial = 1;
                if (ring > 0) TouchScar(_maze.ArcWallAt(ring - 1, s));
            }
            else
            {
                // 안쪽으로 움직인다.
                if (target >= innerB + m) { r = target; return; }
                if (CanCrossArc(ring, s, r, ref a))
                {
                    r = target;
                    if (ring == _maze.Rings - 1 && r < innerB) EnterAbyss();
                    return;
                }
                r = Mathf.Max(r, innerB + m);
                // 안쪽으로 가다 막혔음을 기록하고, 막은 벽이 숨은 상처면 드러낸다.
                _hitRadial = -1;
                TouchScar(_maze.ArcWallAt(ring, s));
            }
        }

        /// <summary>
        /// 둘레 방향 이동을 칸막이 벽에 맞춰 보정한다.
        /// r, a(참조), dTan을 사용하며, 보정된 반지름과 각도를 r, a에 쓴다.
        /// 칸막이 벽에 막히면 막힌 방향을 _hitTangent에 기록한다.
        /// </summary>
        private void ResolveAngular(ref float r, ref float a, float dTan)
        {
            int ring = _maze.RingAt(r);
            int s = _maze.SectorAt(a);
            float d = _maze.SectorDeg;
            float m = _wallMargin;
            float rr = Mathf.Max(0.2f, r);
            float dDeg = dTan / rr * Mathf.Rad2Deg;
            float mDeg = m / rr * Mathf.Rad2Deg;
            float local = Mathf.Repeat(a, 360f) - s * d;
            float target = local + dDeg;

            if (dDeg > 0f)
            {
                // 반시계 방향으로 움직인다.
                if (target <= d - mDeg) { a += dDeg; return; }
                if (_maze.IsRadialOpen(ring, s)) { KeepInBand(ref r, ring); a += dDeg; return; }
                a = s * d + Mathf.Max(local, d - mDeg);
                // 반시계 방향으로 가다 막혔음을 기록하고, 막은 벽이 숨은 상처면 드러낸다.
                _hitTangent = 1;
                TouchScar(_maze.RadialWallAt(ring, s));
            }
            else
            {
                // 시계 방향으로 움직인다.
                if (target >= mDeg) { a += dDeg; return; }
                if (_maze.IsRadialOpen(ring, _maze.Mod(s - 1))) { KeepInBand(ref r, ring); a += dDeg; return; }
                a = s * d + Mathf.Min(local, mDeg);
                // 시계 방향으로 가다 막혔음을 기록하고, 막은 벽이 숨은 상처면 드러낸다.
                _hitTangent = -1;
                TouchScar(_maze.RadialWallAt(ring, _maze.Mod(s - 1)));
            }
        }

        /// <summary>
        /// 시선을 막은 벽이 아직 찾지 못한 숨은 상처면 금이 번지듯 드러내고 시선을 번쩍인다. Play 중에만 한다.
        /// wall을 사용하며, 미로의 찾아낸 상처 기록과 _bumpFlash를 바꾼다.
        /// </summary>
        private void TouchScar(MazeWall wall)
        {
            if (!Application.isPlaying || wall == null) return;
            if (_maze.Discover(wall)) _bumpFlash = Mathf.Max(_bumpFlash, 0.5f);
        }

        /// <summary>
        /// 원호 통로를 지날 수 있는지 판단한다. 통로 가장자리에 걸쳐 있으면 살짝 가운데로 끌어당긴다.
        /// arcRing, sector, r, a(참조)를 사용하며, 지날 수 있으면 true를 반환하고 a를 보정한다.
        /// </summary>
        private bool CanCrossArc(int arcRing, int sector, float r, ref float a)
        {
            if (!_maze.IsArcOpen(arcRing, sector, out MazeGate gate)) return false;
            if (gate != null && !gate.CanPass(_person)) { GateBlocked(gate); return false; }

            float d = _maze.SectorDeg;
            float mDeg = _wallMargin / Mathf.Max(0.2f, r) * Mathf.Rad2Deg;
            float local = Mathf.Repeat(a, 360f) - sector * d;
            if (local < mDeg) a += mDeg - local;
            else if (local > d - mDeg) a -= local - (d - mDeg);
            return true;
        }

        /// <summary>
        /// 안쪽/바깥쪽으로 가다 막혔을 때, 칸 경계 가까이에 옆 칸의 열린 입구가 있으면 그쪽으로 비켜 간다. 가까운 경계부터 본다.
        /// r, a(참조), dr(막힌 방향), len(이번 걸음 길이), _cornerAssistDistance를 사용하며, 비켜 갔으면 true를 반환하고 a를 바꾼다.
        /// </summary>
        private bool TryRoundCorner(float r, ref float a, float dr, float len)
        {
            int ring = _maze.RingAt(r);
            int arcRing = dr > 0f ? ring - 1 : ring;
            if (arcRing < 0) return false;
            int s = _maze.SectorAt(a);
            float d = _maze.SectorDeg;
            float rr = Mathf.Max(0.2f, r);
            float local = Mathf.Repeat(a, 360f) - s * d;
            float toNext = (d - local) * Mathf.Deg2Rad * rr;
            float toPrev = local * Mathf.Deg2Rad * rr;
            if (toNext <= toPrev)
                return TryRoundTo(ring, arcRing, s, 1, toNext, rr, len, ref a) || TryRoundTo(ring, arcRing, s, -1, toPrev, rr, len, ref a);
            return TryRoundTo(ring, arcRing, s, -1, toPrev, rr, len, ref a) || TryRoundTo(ring, arcRing, s, 1, toNext, rr, len, ref a);
        }

        /// <summary>
        /// 옆 칸(side +1 반시계, -1 시계)의 입구가 열려 있고 그 사이 칸막이도 열려 있으면, 이번 걸음 길이만큼 그쪽으로 비켜 간다.
        /// ring, arcRing, s, side, dist(경계까지 거리), rr, len을 사용하며, 비켜 갔으면 true를 반환하고 a를 바꾼다.
        /// </summary>
        private bool TryRoundTo(int ring, int arcRing, int s, int side, float dist, float rr, float len, ref float a)
        {
            if (dist > _cornerAssistDistance) return false;
            int next = _maze.Mod(s + side);
            if (!_maze.IsRadialOpen(ring, side > 0 ? s : next)) return false;
            if (!_maze.IsArcOpen(arcRing, next, out MazeGate gate)) return false;
            if (gate != null && !gate.CanPass(_person)) return false;
            // 경계를 넘어 벽 간격만큼 들어갈 때까지만 옮긴다.
            float move = Mathf.Min(len, dist + _wallMargin);
            a += side * move / rr * Mathf.Rad2Deg;
            return true;
        }

        /// <summary>
        /// 반지름을 고리 안쪽 띠 범위로 맞춘다.
        /// r(참조), ring을 사용하며, r을 보정한다.
        /// </summary>
        private void KeepInBand(ref float r, int ring)
        {
            float m = _wallMargin;
            r = Mathf.Clamp(r, _maze.RingInner(ring) + m, _maze.RingOuter(ring) - m);
        }

        /// <summary>
        /// 잠긴 문에 막혔을 때 문구를 띄우고 시선을 번쩍이게 한다.
        /// gate를 사용하며, 문구와 _bumpFlash를 바꾼다.
        /// </summary>
        private void GateBlocked(MazeGate gate)
        {
            // 미로 스테이지에서는 잠긴 문에 닿아도 대화 칸을 올리지 않는다.
            if (!_mazeStage && _message != gate.LockedMessage) _message = gate.LockedMessage;
            _lastBlockedGate = gate;
            _bumpFlash = Mathf.Max(_bumpFlash, 0.6f);
            // 문에서 떨어져 있다 다시 막힐 때만 접촉 1회로 센다.
            if (!Application.isPlaying) return;
            bool newPush = _gateIdleT >= _gatePushGap;
            _gateIdleT = 0f;
            if (!newPush) return;
            float burdenBefore = _burden;
            CountGatePush();
            // 문을 여는 플래그가 있는 문이면 문 앞 대화의 계기를 기다리는 줄에 넣는다.
            if (string.IsNullOrEmpty(gate.RequiredFlag)) return;
            if (_burden > burdenBefore) QueueTrigger(TRIGGER_GATE_PUSH + gate.RequiredFlag);
            QueueTrigger(PENDING_APPROACH + gate.RequiredFlag);
        }

        /// <summary>
        /// 잠긴 문 접촉을 1회 세고, 횟수가 _gatePushCount에 닿으면 부담감을 올린 뒤 횟수를 0으로 되돌린다.
        /// _gatePushCount, _gatePushBurden, _burdenLimit을 사용하며, _gatePushes, _gatePushWindowT, _burden을 바꾸고 부담감이 가득 차면 상담을 끝낸다.
        /// </summary>
        private void CountGatePush()
        {
            if (_gatePushes == 0) _gatePushWindowT = 0f;
            _gatePushes++;
            if (_gatePushes < _gatePushCount) return;
            _gatePushes = 0;
            _burden = Mathf.Min(1f, _burden + _gatePushBurden);
            if (_burden >= _burdenLimit) EndByBurden();
        }

        /// <summary>
        /// 잠긴 문에서 떨어져 있던 시간과 첫 접촉 뒤 시간을 잰다. 제한 시간이 지나면 접촉 횟수를 0으로 되돌린다.
        /// dt와 _gatePushWindow를 사용하며, _gateIdleT, _gatePushWindowT, _gatePushes를 바꾼다.
        /// </summary>
        private void TickGatePush(float dt)
        {
            _gateIdleT += dt;
            if (_gatePushes == 0) return;
            _gatePushWindowT += dt;
            if (_gatePushWindowT >= _gatePushWindow) ResetGatePush();
        }

        /// <summary>
        /// 잠긴 문 접촉 횟수와 제한 시간을 처음 상태로 되돌린다.
        /// 입력값은 없으며, _gatePushes와 _gatePushWindowT를 바꾼다.
        /// </summary>
        private void ResetGatePush()
        {
            _gatePushes = 0;
            _gatePushWindowT = 0f;
        }

        /// <summary>
        /// 시선이 움직인 뒤 층이 바뀌었는지와 파편에 닿았는지 확인한다.
        /// 시선 위치를 사용하며, 문구와 마지막 층 기록을 바꾼다.
        /// </summary>
        private void OnMoved()
        {
            if (_mode != Mode.Gaze || _cursor == null) return;
            int layer = _maze.LayerOfRing(_cursor.Ring);
            // 사각 미로에는 층이 없으므로 고리 경계를 지나도 더 깊이 들어갔다고 알리지 않는다.
            if (SquareGrid != null) _lastLayer = layer;
            if (layer != _lastLayer)
            {
                MazeLayer l = _maze.GetLayer(layer);
                if (layer > _lastLayer && l != null)
                {
                    _message = Strings.Get("msg.deeper", ("layer", l.DisplayName));
                    QueueTrigger(TRIGGER_LAYER + layer);
                }
                _lastLayer = layer;
            }
            CheckFragment();
        }

        /// <summary>
        /// 시선이 있는 칸의 파편을 줍는다. 회상이나 글 읽기 없이 바로 기억 목록에 들어가고, Play 모드에서는 주운 뒤 처리를 바로 한다.
        /// 시선 위치와 파편들을 사용하며, 파편의 수집 상태와 ApplyPickup이 바꾸는 상태를 바꾼다.
        /// </summary>
        private void CheckFragment()
        {
            Vector3 pos = _cursor.LocalPos;
            // 시선이 벗어난 칸의 새 파편은 다시 주울 수 있게 한다
            if (_pickupWait.Count > 0) ReleasePickupWait();
            foreach (MemoryFragment f in Fragments)
            {
                if (f.Collected || f.Ring != _cursor.Ring || f.WorldSector != _cursor.Sector) continue;
                if (Vector3.Distance(pos, _maze.CellLocal(f.Ring, f.WorldSector)) > _maze.RingWidth * 0.55f) continue;
                // 새로 나타난 파편은 시선이 그 칸을 벗어났다 다시 들어올 때 줍는다
                if (_pickupWait.Contains(f)) continue;
                // 다 읽은 뒤 새로 이야기를 꺼낼 수 있게 된 문을 알 수 있게 줍기 전의 상태를 기억한다.
                if (Application.isPlaying)
                {
                    CollectReadyGates(_readyGatesBefore);
                    _pickedFragment = f;
                }
                f.Collected = true;
                if (Application.isPlaying) ApplyPickup(f);
            }
        }

        /// <summary>
        /// 문 앞 대화에서 그 문을 여는 이야기를 꺼낼 수 있는지 판단한다. 문이 아직 닫혀 있고, gate 계기 장면에 그 플래그를 켜는 고를 수 있는 선택지가 있어야 한다.
        /// flag(문을 여는 플래그)와 지금 대화, 플래그를 사용하며, 꺼낼 수 있으면 true를 반환한다.
        /// </summary>
        private bool IsGateTalkReady(string flag)
        {
            DialogueScript.Node node = Script?.FindTrigger(TRIGGER_GATE + flag);
            return node != null && !Flags.IsOn(flag) && node.Choices.Any(c => c.Set.Contains(flag) && IsAvailable(c));
        }

        /// <summary>
        /// 방금 막힌 문의 의문 문장을 화면 가운데에 띄운다. 그 문 옆을 떠나면 TickGateQuestion이 지운다. 처음 띄울 때만 대화 기록에 서술로 남긴다.
        /// flag, _lastBlockedGate, gate_question 계기 장면을 사용하며, ActiveGateQuestion, _questionGate, _firedTriggers, 대화 기록을 바꾼다.
        /// </summary>
        private void ShowGateQuestion(string flag)
        {
            string key = TRIGGER_GATE_QUESTION + flag;
            DialogueScript.Node node = Script?.FindTrigger(key);
            if (node == null || _lastBlockedGate == null || _lastBlockedGate.RequiredFlag != flag) return;
            if (_firedTriggers.Add(key)) DialogueLog.Add("", LogText(() => node.Situation));
            _questionGate = _lastBlockedGate;
            ActiveGateQuestion = node.Situation;
        }

        /// <summary>
        /// 시선이 의문을 띄운 문 옆 칸을 떠났거나, 미로를 움직이는 중이 아니거나, 그 문의 이야기를 꺼낼 수 있게 되면 의문 문장을 지운다.
        /// _questionGate와 시선 칸을 사용하며, ActiveGateQuestion과 _questionGate를 바꾼다.
        /// </summary>
        private void TickGateQuestion()
        {
            if (_questionGate == null) return;
            bool keep = _mazeStage && _mode == Mode.Gaze && !_inAbyss && IsNextToGate(_questionGate);
            if (keep) return;
            _questionGate = null;
            ActiveGateQuestion = null;
        }

        /// <summary>
        /// 단서 칸에 보일 단서 플래그 목록을 만든다. 주운 미로 파편(씬 순서) 뒤에 조합으로 만든 열쇠(만든 순서)가 오고, 쓴 단서는 뺀다.
        /// 파편들과 _madeKeys, _consumedClues를 사용하며, 다시 채운 목록을 반환하고 _fragmentByFlag를 다시 채운다.
        /// </summary>
        public IReadOnlyList<string> Clues()
        {
            _clueList.Clear();
            _fragmentByFlag.Clear();
            foreach (MemoryFragment f in Fragments)
            {
                _fragmentByFlag[f.Flag] = f;
                if (f.Collected && !_consumedClues.Contains(f.Flag)) _clueList.Add(f.Flag);
            }
            foreach (string k in _madeKeys)
                if (!_consumedClues.Contains(k)) _clueList.Add(k);
            return _clueList;
        }

        /// <summary>
        /// 단서 플래그의 미로 파편을 찾는다. 조합으로 만든 열쇠면 null이다.
        /// flag와 _fragmentByFlag(없으면 파편들)를 사용하며, 파편 또는 null을 반환한다.
        /// </summary>
        public MemoryFragment ClueFragment(string flag)
        {
            if (string.IsNullOrEmpty(flag)) return null;
            if (_fragmentByFlag.TryGetValue(flag, out MemoryFragment f)) return f;
            foreach (MemoryFragment m in Fragments) if (m.Flag == flag) return m;
            return null;
        }

        /// <summary>
        /// 단서의 이름을 가져온다. 파편이면 파편 이름, 조합한 열쇠면 Flags.csv의 title이다.
        /// flag를 사용하며, 이름을 반환한다.
        /// </summary>
        public string ClueTitle(string flag)
        {
            MemoryFragment f = ClueFragment(flag);
            return f != null ? f.Title : Flags.TitleOf(flag) ?? flag;
        }

        /// <summary>
        /// 단서의 설명 글을 가져온다. 파편이면 파편 글, 조합한 열쇠면 Flags.csv의 text다.
        /// flag를 사용하며, 설명 글을 반환한다.
        /// </summary>
        public string ClueText(string flag)
        {
            MemoryFragment f = ClueFragment(flag);
            return f != null ? f.Text : Flags.TextOf(flag) ?? "";
        }

        /// <summary>
        /// 단서 열쇠의 색을 가져온다. 파편이면 미로 속 빛 색, 조합한 열쇠면 조합한 두 열쇠 색을 섞은 색이다.
        /// flag를 사용하며, 색을 반환한다.
        /// </summary>
        public Color ClueColor(string flag)
        {
            MemoryFragment f = ClueFragment(flag);
            if (f != null) return f.Tint;
            return _madeKeyColors.TryGetValue(flag, out Color c) ? c : Color.white;
        }

        /// <summary>
        /// 지금 의문을 띄운 문을 여는 열쇠의 색을 정한다. 그 열쇠를 아직 만들지 않았어도 조합 장면을 거슬러 올라가 만들어질 색을 계산한다.
        /// _questionGate와 그 문의 gate 계기 장면을 사용하며, 색을 반환하고 문이 없거나 열쇠를 알 수 없으면 null을 반환한다.
        /// </summary>
        public Color? ActiveGateKeyColor()
        {
            if (_questionGate == null) return null;
            DialogueScript.Choice choice = GateChoice(_questionGate.RequiredFlag, out _);
            if (choice == null || choice.Need.Length == 0) return null;
            return KeyColorOf(choice.Need[0], 0);
        }

        /// <summary>
        /// 단서 열쇠의 색을 계산한다. 파편이나 이미 만든 열쇠는 그 색이고, 아직 만들지 않은 열쇠는 그 열쇠를 만드는 조합 장면의 두 단서 색을 섞는다.
        /// flag와 depth(조합을 거슬러 올라간 횟수)를 사용하며, 색을 반환한다.
        /// </summary>
        private Color KeyColorOf(string flag, int depth)
        {
            if (ClueFragment(flag) != null || _madeKeyColors.ContainsKey(flag) || depth > 8) return ClueColor(flag);
            DialogueScript s = Script;
            if (s == null) return Color.white;
            foreach (DialogueScript.Node n in s.Nodes)
            {
                if (!n.Trigger.StartsWith(TRIGGER_COMBINE) || !n.Choices.Exists(c => Array.IndexOf(c.Set, flag) >= 0)) continue;
                string[] pair = n.Trigger.Substring(TRIGGER_COMBINE.Length).Split('+');
                if (pair.Length == 2) return Color.Lerp(KeyColorOf(pair[0], depth + 1), KeyColorOf(pair[1], depth + 1), 0.5f);
            }
            return Color.white;
        }

        /// <summary>
        /// 단서를 자물쇠나 조합에 써서 단서 칸에서 사라졌는지 판단한다.
        /// flag와 _consumedClues를 사용하며, 쓴 단서면 true를 반환한다.
        /// </summary>
        public bool IsClueConsumed(string flag) => _consumedClues.Contains(flag);

        /// <summary>
        /// 단서 칸의 열쇠를 지금 의문을 띄운 문의 자물쇠에 끼운다. 그 문의 gate 계기 장면에서 문 플래그를 켜는 선택지의 need에 이 열쇠가 있고, need를 모두 모았으면 맞는 열쇠다.
        /// 맞으면 열쇠를 쓴 것으로 하고 끼우는 연출 동안 움직이지 않게 한다. 연출이 끝나면 StartKeyTalk를 불러야 한다.
        /// flag(열쇠 단서 플래그)와 _questionGate, 대화 장면, 플래그를 사용하며, 결과를 반환하고 _consumedClues와 _keyTalkPending을 바꾼다.
        /// </summary>
        public KeyUseResult UseKey(string flag)
        {
            if (!_mazeStage || _mode != Mode.Gaze || _keyTalkPending || IsCombining || _questionGate == null || string.IsNullOrEmpty(flag)) return KeyUseResult.NoLock;
            string gateFlag = _questionGate.RequiredFlag;
            DialogueScript.Choice choice = GateChoice(gateFlag, out _);
            bool right = choice != null && !Flags.IsOn(gateFlag) && Array.IndexOf(choice.Need, flag) >= 0 && IsAvailable(choice);
            if (!right) return KeyUseResult.Wrong;
            _consumedClues.Add(flag);
            _keyTalkPending = true;
            _velocity = Vector2.zero;
            return KeyUseResult.Right;
        }

        /// <summary>
        /// 조합 화면을 연다. 그동안 미로가 움직이지 않고 계기를 띄우지 않는다.
        /// flag(처음 고른 단서)를 사용하며, IsCombining, CombineFirst, 속도를 바꾼다.
        /// </summary>
        public void BeginCombine(string flag)
        {
            IsCombining = true;
            CombineFirst = flag;
            _velocity = Vector2.zero;
        }

        /// <summary>
        /// 조합 화면을 닫는다.
        /// 입력값은 없으며, IsCombining과 CombineFirst를 바꾼다.
        /// </summary>
        public void EndCombine()
        {
            IsCombining = false;
            CombineFirst = null;
        }

        /// <summary>
        /// 두 단서의 조합 장면이 있으면 그 추리 대화를 시작한다. 질문은 대화 칸에, 답은 선택지로 나온다.
        /// a, b(두 단서 플래그)와 combine 계기 장면을 사용하며, 시작했으면 true를 반환하고 조합 대화 상태, 모드, 지금 장면, 대화 칸 글을 바꾼다.
        /// </summary>
        public bool StartCombineTalk(string a, string b)
        {
            DialogueScript s = Script;
            DialogueScript.Node node = s?.FindTrigger(TRIGGER_COMBINE + a + "+" + b) ?? s?.FindTrigger(TRIGGER_COMBINE + b + "+" + a);
            if (node == null) return false;
            _combineNode = node;
            _combineA = a;
            _combineB = b;
            EnterMazeTalk(node);
            _message = node.Situation;
            return true;
        }

        /// <summary>
        /// 조합 대화의 답을 다 보인 뒤 미로로 돌아간다. 맞는 답으로 열쇠 플래그가 켜졌으면 두 단서를 쓰고 새 열쇠를 단서 칸에 넣는다.
        /// 새 열쇠로 이야기를 꺼낼 수 있게 된 문이 생기면 안내를 붙인다.
        /// _combineNode, _combineA, _combineB와 플래그를 사용하며, 단서 목록, 열쇠 색, 모드, 대화 칸 글을 바꾸고 CombineFinished를 부른다.
        /// </summary>
        private void FinishCombineTalk()
        {
            DialogueScript.Node node = _combineNode;
            _combineNode = null;
            string made = null;
            foreach (DialogueScript.Choice c in node.Choices)
                foreach (string f in c.Set)
                    if (Flags.IsOn(f) && !_madeKeys.Contains(f)) made = f;
            ResumeMaze();
            if (made != null)
            {
                CollectReadyGates(_readyGatesBefore);
                _madeKeyColors[made] = Color.Lerp(ClueColor(_combineA), ClueColor(_combineB), 0.5f);
                _consumedClues.Add(_combineA);
                _consumedClues.Add(_combineB);
                _madeKeys.Add(made);
                CollectReadyGates(_readyGatesNow);
                bool newGate = _readyGatesNow.Any(g => !_readyGatesBefore.Contains(g));
                _readyGatesBefore.Clear();
                if (newGate)
                {
                    string hint = Strings.Get("msg.gate_talk_ready");
                    if (string.IsNullOrEmpty(_message)) ShowBark(hint, "");
                    else AppendBark(hint);
                }
                ClueAdded?.Invoke(made);
            }
            CombineFinished?.Invoke(made);
        }

        /// <summary>
        /// 맞는 열쇠를 끼우는 연출이 끝난 뒤 의문 문장을 지우고, 그 문의 문 앞 대화를 선택지 없이 시작한다. 대화가 끝나면 문이 열린다.
        /// _questionGate와 그 문의 gate 계기 장면을 사용하며, 의문 문장, 모드, 지금 장면, 자동 대화 상태를 바꾸고 문을 여는 선택지를 고른다.
        /// </summary>
        public void StartKeyTalk()
        {
            if (!_keyTalkPending) return;
            _keyTalkPending = false;
            MazeGate gate = _questionGate;
            _questionGate = null;
            ActiveGateQuestion = null;
            if (gate == null) return;
            DialogueScript.Choice choice = GateChoice(gate.RequiredFlag, out DialogueScript.Node node);
            if (choice == null) return;
            EnterMazeTalk(node);
            _autoTalk = true;
            _deferredFlags.Clear();
            int screenIndex = VisibleChoiceIndices(node).IndexOf(node.Choices.IndexOf(choice));
            ChooseOption(screenIndex);
        }

        /// <summary>
        /// 문의 gate 계기 장면에서 그 문 플래그를 켜는 선택지를 찾는다.
        /// flag와 지금 대화를 사용하며, 선택지(없으면 null)를 반환하고 그 장면을 node에 쓴다.
        /// </summary>
        private DialogueScript.Choice GateChoice(string flag, out DialogueScript.Node node)
        {
            node = Script?.FindTrigger(TRIGGER_GATE + flag);
            return node?.Choices.Find(c => Array.IndexOf(c.Set, flag) >= 0);
        }

        /// <summary>
        /// 열쇠로 연 문 앞 대화의 줄을 만든다. 장면 설명, 따옴표로 묶은 내 말, 반응 줄 순서다.
        /// node의 장면 설명과 o의 글과 반응을 사용하며, 줄바꿈으로 이은 글을 반환한다.
        /// </summary>
        private static string AutoTalkLines(DialogueScript.Node node, DialogueScript.Choice o)
        {
            var lines = new List<string>();
            if (!string.IsNullOrEmpty(node.Situation)) lines.Add(node.Situation);
            lines.Add("\"" + o.Text + "\"");
            if (!string.IsNullOrEmpty(o.Response)) lines.Add(o.Response);
            return string.Join("\n", lines);
        }

        /// <summary>
        /// 열쇠로 연 문 앞 대화가 끝났을 때 미뤄 둔 문 플래그를 켜 문을 열고 미로로 돌아간다. 문이 열렸으면 한마디로 알린다.
        /// _deferredFlags를 사용하며, 플래그, 자동 대화 상태, 모드, 대화 칸 글을 바꾼다.
        /// </summary>
        private void FinishAutoTalk()
        {
            _autoTalk = false;
            int openBefore = OpenGateCount();
            foreach (string f in _deferredFlags) Flags.Set(f);
            _deferredFlags.Clear();
            ResumeMaze();
            if (OpenGateCount() > openBefore) ShowBark(Strings.Get("msg.gate_open"), "");
        }

        /// <summary>
        /// 시선이 있는 칸의 안쪽이나 바깥쪽 원호가 그 문인지 판단한다.
        /// gate와 시선의 고리, 칸을 사용하며, 문 옆 칸이면 true를 반환한다.
        /// </summary>
        private bool IsNextToGate(MazeGate gate)
        {
            int ring = _cursor.Ring;
            int sector = _cursor.Sector;
            if (_maze.IsArcOpen(ring, sector, out MazeGate inner) && inner == gate) return true;
            return ring > 0 && _maze.IsArcOpen(ring - 1, sector, out MazeGate outer) && outer == gate;
        }

        /// <summary>
        /// 지금 이야기를 꺼낼 수 있는 문의 플래그를 모은다.
        /// 지금 대화의 gate 계기 장면들을 사용하며, into를 다시 채운다.
        /// </summary>
        private void CollectReadyGates(HashSet<string> into)
        {
            into.Clear();
            DialogueScript s = Script;
            if (s == null) return;
            foreach (DialogueScript.Node n in s.Nodes)
            {
                if (!n.Trigger.StartsWith(TRIGGER_GATE)) continue;
                string flag = n.Trigger.Substring(TRIGGER_GATE.Length);
                if (IsGateTalkReady(flag)) into.Add(flag);
            }
        }

        /// <summary>
        /// 새로 주운 파편의 파편 계기를 기다리는 줄에 넣는다. 이 파편으로 새로 이야기를 꺼낼 수 있게 된 문이 있으면 안내를 붙이게 한다.
        /// _pickedFragment와 줍기 전의 문 상태를 사용하며, _pickedFragment, _gateHintPending, _pendingTriggers를 바꾼다.
        /// </summary>
        private void FinishFragmentRead()
        {
            MemoryFragment f = _pickedFragment;
            _pickedFragment = null;
            if (f == null) return;
            CollectReadyGates(_readyGatesNow);
            _gateHintPending = _readyGatesNow.Any(g => !_readyGatesBefore.Contains(g));
            _readyGatesBefore.Clear();
            QueueTrigger(TRIGGER_PICKUP + f.Flag);
        }

        /// <summary>
        /// 미로 스테이지의 계기를 기다리는 줄에 넣는다. 이미 줄에 있으면 넣지 않는다.
        /// key와 _mazeStage를 사용하며, _pendingTriggers를 바꾼다.
        /// </summary>
        private void QueueTrigger(string key)
        {
            if (!_mazeStage || _pendingTriggers.Contains(key)) return;
            _pendingTriggers.Add(key);
        }

        /// <summary>
        /// 미로를 움직이는 중이고 읽기, 깜빡임, 회상, 심연이 아니면 기다리는 계기를 하나 꺼내 장면을 띄운다.
        /// 잠긴 문 계기는 단서를 다 모았으면 gate, 아니면 gate_wait 장면이 된다. 파편 계기에는 새로 열린 문 안내를 붙인다.
        /// _pendingTriggers와 지금 상태를 사용하며, _pendingTriggers, _gateHintPending과 FireTrigger가 바꾸는 상태를 바꾼다.
        /// </summary>
        private void ProcessTriggers()
        {
            // 대화 칸에 글이 떠 있는 동안에는 그 글이 끝날 때까지 기다린다.
            if (_pendingTriggers.Count == 0 || !_mazeStage || _mode != Mode.Gaze || _inAbyss || _reading || _blinkPhase >= 0f || FlashbackPlayer.IsPlaying || MessageHoldsMaze || IsCombining) return;
            string key = _pendingTriggers[0];
            _pendingTriggers.RemoveAt(0);
            if (key.StartsWith(PENDING_APPROACH))
            {
                string flag = key.Substring(PENDING_APPROACH.Length);
                // 잠긴 문에 닿으면 의문 문장과 자물쇠가 나오고, 문 앞 대화는 맞는 열쇠를 써야 나온다.
                ShowGateQuestion(flag);
                if (!IsGateTalkReady(flag)) FireTrigger(TRIGGER_GATE_WAIT + flag, true);
                return;
            }
            bool fired = FireTrigger(key, !key.StartsWith(TRIGGER_GATE_PUSH));
            if (!key.StartsWith(TRIGGER_PICKUP) || !_gateHintPending) return;
            _gateHintPending = false;
            // 파편 장면이 대화를 시작했으면 안내는 붙이지 않는다.
            if (_mode != Mode.Gaze) return;
            string hint = Strings.Get("msg.gate_talk_ready");
            if (fired) AppendBark(hint);
            else ShowBark(hint, "");
        }

        /// <summary>
        /// 계기에 맞는 장면을 찾아 한마디로 보이거나 대화를 시작한다.
        /// key와 once(이미 나온 계기면 다시 띄우지 않을지)를 사용하며, 장면을 띄웠으면 true를 반환하고 _firedTriggers와 모드 또는 한마디를 바꾼다.
        /// </summary>
        private bool FireTrigger(string key, bool once)
        {
            DialogueScript.Node node = Script?.FindTrigger(key);
            if (node == null || (once && _firedTriggers.Contains(key))) return false;
            _firedTriggers.Add(key);
            if (node.IsBark) ShowBark(node.Situation, node.Speaker);
            else EnterMazeTalk(node);
            return true;
        }

        /// <summary>
        /// 한마디를 대화 칸에 띄우고 대화 기록에 남긴다. 글자 수에 비례한 시간이 지나면 대화 칸에서 지운다.
        /// text(이름 칸을 채우기 전 글)와 speaker(비면 서술, player면 주인공, 그 밖에는 인물 이름)를 사용하며, _message, _barkText, _barkT, 대화 기록을 바꾼다.
        /// </summary>
        private void ShowBark(string text, string speaker)
        {
            _message = text;
            _barkText = text;
            _barkT = _barkBaseSeconds + _barkSecondsPerChar * text.Length;
            if (string.IsNullOrEmpty(speaker)) DialogueLog.Add("", LogText(() => text));
            else if (speaker == DialogueScript.PlayerSpeaker) DialogueLog.Add("", LogText(() => text), true);
            else DialogueLog.Add(speaker, LogText(() => text), false, FieldNPC.PortraitOf(speaker));
        }

        /// <summary>
        /// 떠 있는 한마디 아래에 서술 한 줄을 더하고, 머무는 시간을 그만큼 늘린다.
        /// line을 사용하며, _message, _barkText, _barkT, 대화 기록을 바꾼다.
        /// </summary>
        private void AppendBark(string line)
        {
            _message += "\n" + line;
            _barkText = _message;
            _barkT += _barkSecondsPerChar * line.Length;
            DialogueLog.Add("", LogText(() => line));
        }

        /// <summary>
        /// 미로를 움직이는 동안 대화 칸의 글이 머무는 시간을 줄이고, 다 지나면 지운다. 한마디가 아닌 글(층 안내, 잠긴 문 문구, 반응)도 새로 바뀌면 글자 수에 맞춰 시간을 잰다.
        /// 미로 스테이지가 아니거나, 대화 중이거나, 파편을 읽는 중에는 지우지 않는다.
        /// dt를 사용하며, _barkT, _barkText, _message를 바꾼다.
        /// </summary>
        private void TickBark(float dt)
        {
            if (!_mazeStage || _mode != Mode.Gaze || _reading || string.IsNullOrEmpty(_message))
            {
                _barkT = 0f;
                _barkText = null;
                return;
            }
            if (_message != _barkText)
            {
                _barkText = _message;
                _barkT = _barkBaseSeconds + _barkSecondsPerChar * _message.Length;
            }
            _barkT -= dt;
            if (_barkT > 0f) return;
            _message = "";
            _barkText = null;
            ShowNextLine();
        }

        /// <summary>
        /// 주운 파편의 글을 문장마다 나눠 조사 글로 차례에 넣고 첫 문장을 대화 칸에 띄운다.
        /// f의 글을 사용하며, _lineQueue와 대화 칸 글을 바꾼다.
        /// </summary>
        private void QueueInvestigation(MemoryFragment f)
        {
            string text = f.Text;
            if (string.IsNullOrEmpty(text)) return;
            // 대화 칸에 두 줄 안으로 들어가도록 문장 끝과 줄바꿈마다 나눈다.
            foreach (string line in Regex.Split(text.Replace("\\n", "\n").Trim(), @"(?<=[.!?…])\s+|\n+"))
                if (line.Trim().Length > 0) _lineQueue.Enqueue(line.Trim());
            ShowNextLine();
        }

        /// <summary>
        /// 차례를 기다리는 조사 글이 있으면 다음 글을 서술 한마디로 띄운다.
        /// _lineQueue를 사용하며, _lineQueue와 대화 칸 글, 대화 기록을 바꾼다.
        /// </summary>
        private void ShowNextLine()
        {
            if (_lineQueue.Count > 0) ShowBark(_lineQueue.Dequeue(), "");
        }

        /// <summary>
        /// 파편에 다시 재생할 회상(회상 방과 대본)이 있는지 판단한다.
        /// fragment의 플래그와 _flashback을 사용하며, 재생할 수 있으면 true를 반환한다.
        /// </summary>
        public bool CanReplay(MemoryFragment fragment) => _flashback != null && _flashback.CanPlay(fragment.Flag);

        /// <summary>
        /// 이미 본 파편의 회상을 처음부터 다시 재생한다. 재생하는 동안 읽기 상태로 두어 이동과 입력을 멈춘다.
        /// fragment의 플래그를 사용하며, 읽기 상태와 속도, 밀려남, 회상 재생 상태를 바꾼다.
        /// </summary>
        public void ReplayFlashback(MemoryFragment fragment)
        {
            if (!CanOpenRecap || !CanReplay(fragment)) return;
            _reading = true;
            _readT = 0f;
            _velocity = Vector2.zero;
            StopBump();
            _flashback.Play(fragment.Flag, FinishReplay);
        }

        /// <summary>
        /// 다시 재생한 회상이 끝났을 때 읽기 상태만 끝낸다. 감정, 추가 파편, 미로 벽은 바꾸지 않는다.
        /// 입력값은 없으며, _reading을 바꾼다.
        /// </summary>
        private void FinishReplay() => _reading = false;

        /// <summary>
        /// 시선이 칸을 벗어난 새로 나타난 파편을 다시 주울 수 있게 한다.
        /// 시선 칸과 _pickupWait를 사용하며, _pickupWait에서 시선이 없는 칸의 파편을 뺀다.
        /// </summary>
        private void ReleasePickupWait()
        {
            _pickupWait.RemoveAll(f => f == null || f.Ring != _cursor.Ring || f.WorldSector != _cursor.Sector);
        }

        /// <summary>
        /// 파편을 주운 뒤 처리를 바로 한다. 회상 대본의 감정 변화, 이 파편 뒤에 나타나는 파편, 기억의 자리 표시, 조사 글, 파편 계기를 처리한다.
        /// f와 회상 대본의 emotion_after를 사용하며, _emotion, 추가 파편 표시, 파편의 기억의 자리 표시, 조사 글 차례, 기다리는 계기를 바꾼다.
        /// </summary>
        private void ApplyPickup(MemoryFragment f)
        {
            FlashbackScript.Flashback script = FlashbackScript.Find(f.Flag);
            if (script != null && script.EmotionAfter.HasValue) ChangeEmotion(script.EmotionAfter.Value);
            ShowFragmentsAfter(f.Flag);
            f.MarkSeen(_seenMarkColor);
            QueueInvestigation(f);
            FinishFragmentRead();
            ClueAdded?.Invoke(f.Flag);
        }

        /// <summary>
        /// _appearAfter가 flag인 지금 손님의 파편을 미로에 나타낸다. 시선이 서 있는 칸에 나타난 파편은 시선이 그 칸을 벗어날 때까지 줍지 않는다.
        /// flag와 _activeCase를 사용하며, 파편의 활성 상태와 _pickupWait를 바꾼다.
        /// </summary>
        private void ShowFragmentsAfter(string flag)
        {
            if (_activeCase == null || string.IsNullOrEmpty(flag)) return;
            foreach (MemoryFragment f in _activeCase.Fragments())
            {
                if (f.AppearAfter != flag || f.gameObject.activeSelf) continue;
                f.Appear();
                // 나타난 파편과 자리를 Console에 남겨, 미로에서 보이지 않을 때 원인을 찾을 수 있게 한다.
                Debug.Log($"[파편] '{f.Title}' 나타남 (고리 {f.Ring}, 칸 {f.WorldSector}, 켜짐 {f.gameObject.activeInHierarchy})", f);
                // 시선이 서 있는 칸에 나타난 파편만 줍기를 미룬다
                if (f.Ring == _cursor.Ring && f.WorldSector == _cursor.Sector) _pickupWait.Add(f);
            }
        }

        /// <summary>
        /// 깜빡임을 한 프레임 진행한다. 구간 경계에서 시간을 멈춰 눈을 뜨기 전에 화면 회전이나 벽 변화 연출이 시작되지 않게 한다.
        /// dt와 깜빡임 시간 설정을 사용하며, _blinkPhase(경과 초), _blinkAmount, 문구, 미로 회전각, 화면 회전 각도, 벽과 벽 변화 연출을 바꾼다.
        /// </summary>
        private void AdvanceBlink(float dt)
        {
            // 감긴 채 머문 뒤 눈을 뜨면서 재생 중인 후보대로 화면 회전을 진행한다.
            BlinkTurnPreset preset = _activePreset;
            float close = Mathf.Max(0.01f, preset.CloseSeconds);
            float open = Mathf.Max(0.01f, preset.OpenSeconds);
            float turn = Mathf.Max(0.01f, preset.TurnSeconds);
            float delay = preset.LayerOrder == BlinkLayerOrder.Together ? 0f : Mathf.Max(0f, preset.LayerDelaySeconds);
            float openFrom = _blinkOpenFrom;
            // 회전이 아닌 후보는 벽 변화 연출을 재생한다.
            bool changesWalls = preset.ChangeKind != BlinkChangeKind.Rotate;

            float prev = _blinkPhase;
            float next = prev + dt;
            if (prev < close) next = Mathf.Min(next, close);
            else if (prev < openFrom) next = Mathf.Min(next, openFrom);
            _blinkPhase = next;

            if (prev < close && next >= close)
            {
                // 후보 종류에 따라 벽 교체 또는 회전을 확정
                if (changesWalls) CommitBlinkWallChange();
                else CommitBlinkRotation();
            }
            // 눈을 뜨기 시작한 뒤 후보의 출발 지연만큼 늦게 회전을 시작
            float startDelay = Mathf.Max(0f, preset.TurnStartDelaySeconds);
            if (_blinkTurning) ApplyBlinkVisual(next - openFrom - startDelay, turn, delay);
            if (_wallChange.IsPlaying) _wallChange.Tick(next - openFrom);

            if (next < close) _blinkAmount = Mathf.SmoothStep(0f, 1f, next / close);
            else if (next <= openFrom) _blinkAmount = 1f;
            else _blinkAmount = 1f - Mathf.SmoothStep(0f, 1f, (next - openFrom) / open);

            // 벽 변화 후보는 연출 길이가 끝날 때까지 깜빡임을 이어 간다.
            // 회전 후보의 전체 길이에 출발 지연을 포함
            float effectTotal = changesWalls ? _wallChange.Duration : startDelay + turn + delay * Mathf.Max(0, _blinkLayers.Length - 1);
            if (next < openFrom + Mathf.Max(open, effectTotal)) return;
            _blinkRecoverT = _blinkRecoverSeconds;
            _blinkPhase = -1f;
            _blinkAmount = 0f;
            ClearBlinkVisual();
            _wallChange.Finish();
        }

        /// <summary>
        /// 눈이 완전히 감긴 순간 시선이 있는 층을 뺀 층의 벽과 문을 새로 만들고 벽 변화 연출을 준비한다.
        /// 시선의 층을 사용하며, 미로의 벽과 _wallChange의 연출 상태를 바꾼다.
        /// </summary>
        private void CommitBlinkWallChange()
        {
            int keepLayer = _maze.LayerOfRing(_cursor.Ring);
            _wallChange.Capture(_maze, keepLayer);
            _maze.Generate(UnityEngine.Random.Range(1, 999999), keepLayer);
            _wallChange.Begin();
        }

        /// <summary>
        /// 눈이 완전히 감긴 순간 미로를 시선과 함께 최종 각도로 확정하고 화면 회전을 준비한다.
        /// 이번 회전량과 미로의 층 목록을 사용하며, 미로의 회전각, _blinkLayers, _blinkTurning을 바꾼다.
        /// </summary>
        private void CommitBlinkRotation()
        {
            // 판정 각도는 눈이 감긴 순간 한 번에 확정한다.
            SetMazeTurn(_blinkTurnFrom + _blinkTurnDelta);
            _blinkLayers = _maze != null ? _maze.Layers : Array.Empty<MazeLayer>();
            _blinkTurning = true;
        }

        /// <summary>
        /// 층과 시선의 화면 표시 각도를 후보의 곡선에 맞춰 줄이고, 층이 도는 동안 벽과 문을 옅게 한다. 후보의 층 순서대로 시간차를 둔다.
        /// elapsed(회전이 출발한 뒤 지난 초), turn(층 하나의 회전 시간), delay(층 사이 시간차)를 사용하며, 층과 시선의 BlinkVisualDeg, 벽과 문의 표시 투명도를 바꾼다.
        /// </summary>
        private void ApplyBlinkVisual(float elapsed, float turn, float delay)
        {
            int cursorLayer = _maze != null && _cursor != null ? _maze.LayerOfRing(_cursor.Ring) : -1;
            for (int i = 0; i < _blinkLayers.Length; i++)
            {
                MazeLayer layer = _blinkLayers[i];
                float timeRatio = Mathf.Clamp01((elapsed - delay * i) / turn);
                float progress = _activePreset.Curve.Evaluate(timeRatio);
                float side = _activePreset.AlternateLayers && layer.Index % 2 == 1 ? -1f : 1f;
                float degrees = -_blinkTurnDelta * side * (1f - progress);
                layer.BlinkVisualDeg = degrees;
                // 층이 도는 동안 벽과 문이 옅어졌다가 멈추면서 선명해짐
                layer.SetWallVisualAlpha(1f - _activePreset.WallFadeAmount * Mathf.Sin(timeRatio * Mathf.PI));
                if (layer.Index == cursorLayer) _cursor.BlinkVisualDeg = degrees;
            }
        }

        /// <summary>
        /// 기본 연출 후보 2종을 만든다.
        /// 입력값은 없으며, F5와 F6 순서의 후보 배열을 반환한다.
        /// </summary>
        private static BlinkTurnPreset[] CreateDefaultBlinkPresets()
        {
            // 남긴 후보를 F5 동공 파문, F6 자물쇠 맞춤으로 구성
            return new[]
            {
                new BlinkTurnPreset("F5 동공 파문", 0.4f, 0.08f, 0.55f, 1f, 0f, BlinkLayerOrder.Together, false, AnimationCurve.EaseInOut(0f, 0f, 1f, 1f), BlinkChangeKind.PupilRipple),
                // F6 후보에 회전 출발 지연과 벽 옅어짐 값 추가
                new BlinkTurnPreset("F6 자물쇠 맞춤", 0.4f, 0.08f, 0.55f, 1f, 0.12f, BlinkLayerOrder.OuterFirst, true, AnimationCurve.EaseInOut(0f, 0f, 1f, 1f), turnStartDelaySeconds: 0.2f, wallFadeAmount: 0.9f),            };
        }

        /// <summary>
        /// 층과 시선의 화면 표시 각도와 벽과 문의 표시 투명도를 지우고 화면 회전을 끝낸다.
        /// _blinkLayers를 사용하며, 층과 시선의 BlinkVisualDeg, 벽과 문의 표시 투명도, _blinkTurning을 바꾼다.
        /// </summary>
        private void ClearBlinkVisual()
        {
            _blinkTurning = false;
            // 깜빡임이 끝나거나 초기화될 때 벽과 문의 표시 투명도를 복원
            foreach (MazeLayer layer in _blinkLayers)
            {
                layer.BlinkVisualDeg = 0f;
                layer.SetWallVisualAlpha(1f);
            }
            if (_cursor != null) _cursor.BlinkVisualDeg = 0f;
        }

        /// <summary>
        /// 미로의 깜빡임 회전각을 지정한 값으로 맞춘다. 씬에 저장된 기본 각도는 그대로 두고 차이만큼만 돌린다.
        /// degrees를 사용하며, 미로 Transform의 회전과 _mazeTurnDeg를 바꾼다.
        /// </summary>
        private void SetMazeTurn(float degrees)
        {
            if (_maze == null || Mathf.Approximately(degrees, _mazeTurnDeg)) return;
            _maze.transform.Rotate(0f, 0f, degrees - _mazeTurnDeg, Space.Self);
            _mazeTurnDeg = degrees;
        }

        /// <summary>
        /// 화면 기준 벡터를 지금 미로 회전을 뺀 미로 기준 벡터로 바꾼다.
        /// screen과 미로 Transform의 회전을 사용하며, 변환된 벡터를 반환한다.
        /// </summary>
        private Vector2 ScreenToMaze(Vector2 screen)
        {
            // 씬 기본 회전까지 반영하도록 Transform 기준으로 변환
            return _maze != null ? _maze.transform.InverseTransformDirection(screen) : screen;
        }

        /// <summary>
        /// 미로의 가장 안쪽을 지나 동공(심연)으로 들어선다. 여기서부턴 벽이 없다.
        /// 입력값은 없으며, _inAbyss와 문구를 바꾼다.
        /// </summary>
        private void EnterAbyss()
        {
            _inAbyss = true;
            _message = AbyssText;
        }

        /// <summary>
        /// 심연 안에서 벽 없이 움직인다. 동공 밖으로는 못 나가고, 한가운데 파편에 닿으면 마음이 들린다.
        /// step을 사용하며, 시선 위치를 바꾸고 닿으면 TouchCore를 부른다.
        /// </summary>
        private void MoveInAbyss(Vector2 step)
        {
            Vector2 p = (Vector2)Shapes.Polar(_cursor.Radius, _cursor.Angle) + step;
            float limit = Mathf.Max(0.1f, _maze.InnerRadius - _wallMargin);
            if (p.magnitude > limit) p = p.normalized * limit;
            _cursor.Radius = p.magnitude;
            if (p.sqrMagnitude > 1e-8f) _cursor.Angle = Mathf.Repeat(Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg, 360f);
            float touch = _core != null ? _core.TouchRadius : 0.22f;
            if (_cursor.Radius <= touch) TouchCore();
        }

        /// <summary>
        /// 엔딩에서 보여줄 줄 목록을 만든다.
        /// e와 prefix를 사용하며, 앞줄 + 엔딩 대사 + 제목 줄 목록을 반환한다.
        /// </summary>
        private List<string> BuildEndingLines(EndingDef e, string prefix)
        {
            var list = new List<string>();
            // 직접 엔딩 선택지의 결과가 여러 줄이면 한 줄씩 넘긴다.
            if (!string.IsNullOrEmpty(prefix)) foreach (string l in prefix.Split('\n')) if (l.Length > 0) list.Add(l);
            if (e != null)
            {
                if (e.Lines != null) foreach (string l in e.Lines) if (!string.IsNullOrEmpty(l)) list.Add(l);
                // 제목을 감싸는 모양도 언어별 글(ui.ending_title)이 정한다.
                list.Add(Strings.Get("ui.ending_title", ("title", e.Title)));
            }
            else if (!string.IsNullOrEmpty(_endingText)) list.Add(_endingText);
            if (list.Count == 0) list.Add("…");
            return list;
        }

        /// <summary>
        /// 지금 엔딩 줄을 문구로 띄운다.
        /// _heartIndex를 사용하며, _message를 바꾼다.
        /// </summary>
        private void ShowHeartLine()
        {
            List<string> l = EndingLines;
            _message = l[Mathf.Clamp(_heartIndex, 0, l.Count - 1)];
            // 엔딩 줄을 서술로 대화 기록에 남긴다. 남길 때의 손님으로 채운다.
            string line = _message;
            DialogueLog.Add("", LogText(() => line));
        }

        /// <summary>
        /// 지금 장면이 마지막으로 기록한 장면과 다르면 그 장면의 상황 문구를 대화 기록에 남긴다.
        /// CurrentNode와 _loggedNode를 사용하며, DialogueLog와 _loggedNode를 바꾼다.
        /// </summary>
        private void LogSituation()
        {
            DialogueScript.Node node = CurrentNode;
            if (node == null || node == _loggedNode) return;
            _loggedNode = node;
            DialogueLog.Add("", LogText(() => node.Situation));
        }
    }
}
