using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Serialization;

namespace EyeMaze
{
    /// <summary>
    /// 상담 한 건(손님 한 명)의 데이터. 그 사람에게 말을 걸어 눈 속으로 들어갈 때 디렉터가 이 데이터를 불러온다.
    /// 인물·회차 CSV(Data/Dialogue/인물_DayN.csv) 하나에서 상담 대화와 엔딩·문구를 읽고, 기억 파편 묶음과 결말 조건을 가진다.
    /// 상담 순서는 order 값으로 정한다.
    /// </summary>
    public class ClientCase : MonoBehaviour
    {
        [Header("손님")]
        [Tooltip("상담 순서 (작을수록 먼저)")]
        [SerializeField, FormerlySerializedAs("order")] private int _order;
        [SerializeField, FormerlySerializedAs("personName")] private string _personName;
        [Tooltip("켜면 이 사람이 자기 이름을 말하는 줄 전까지 대화창과 대화 기록의 이름을 ???로 보인다")]
        [SerializeField] private bool _hideNameUntilIntro;
        [Tooltip("엔딩/심연 문구에서 쓰는 3인칭 (그녀 / 그)")]
        [SerializeField, FormerlySerializedAs("pronoun")] private string _pronoun = "그녀";
        [Tooltip("필드에 앉아 있는 이 사람")]
        [SerializeField, FormerlySerializedAs("npc")] private Client _npc;

        [Header("눈 속")]
        [Tooltip("이 사람의 인물·회차 CSV (UTF-8, Data/Dialogue/인물_DayN.csv). 상담 대화와 엔딩·문구를 함께 읽는다")]
        [SerializeField] private TextAsset _dialogueCsv;
        [Tooltip("시작 장면이 아닌 곳에서 '다른 이야기를 해볼까요?'로 처음 이야기로 돌아가는 선택지를 붙일지. 한 줄로 이어지는 대화는 끈다")]
        [SerializeField] private bool _returnToStartChoice = true;
        [Tooltip("이 케이스의 기억 파편 묶음들 (층마다 하나)")]
        [SerializeField, FormerlySerializedAs("fragmentGroups")] private List<GameObject> _fragmentGroups = new List<GameObject>();
        [Tooltip("미로 모양 (seed)")]
        [SerializeField, FormerlySerializedAs("mazeSeed")] private int _mazeSeed = 12345;
        // 신뢰 문을 없애며 동공 입구 칸을 더하고, 빈 칸은 닫힌 문이 되게 바꿈
        [Tooltip("층 문과 동공 입구를 여는 플래그. 0번이 1층으로 들어가는 문이고, 마지막 칸(층 문 수 번째 칸)이 동공 입구다. 비우면 그 문은 닫힌 채로 남는다")]
        [SerializeField] private string[] _gateFlags = new string[0];
        [Tooltip("켜지면 손님의 의심이 풀린 것으로 보고 미로의 숨은 벽을 보여 주는 플래그. 비우면 숨은 벽이 처음부터 보인다")]
        [SerializeField] private string _doubtFlag = "";
        [Tooltip("이 손님의 홍채 무늬 장. 파편을 읽을 때마다 앞에서부터 한 장씩 숨은 벽으로 막히고, 다 모으면 무늬가 완성된다")]
        [SerializeField] private List<IrisPatternSheet> _irisPattern = new List<IrisPatternSheet>();
        [Tooltip("켜면 만남에 들어가자마자 시작 대화 없이 눈을 들여다본다. 끄면 손님의 첫마디(@greet)와 시작 대화부터 한다")]
        [SerializeField] private bool _startInGaze = true;
        [Tooltip("끄면 미로를 들여다보기 시작할 때 안내 한 줄과 첫마디(@gaze)를 띄우지 않고 대화 칸 없이 바로 움직인다")]
        [SerializeField] private bool _showGazeStart = true;

        // 이 상담에서만 쓰는 마지막 층 순서 설정 추가
        [Header("마지막 층 순서")]
        [Tooltip("마지막 층에서 입구부터 이 순서대로만 닿을 수 있게 할 파편 플래그. 비우면 마지막 층도 무작위로 만든다")]
        [SerializeField] private string[] _lastLayerOrder = new string[0];
        [Tooltip("이 파편을 지나야 빨간 문(동공 입구)에 닿게 한다. 비우면 빨간 문 자리는 따지지 않는다")]
        [SerializeField] private string _abyssGateAfter = "";
        [Tooltip("순서를 지키는 마지막 층 구조 씨앗. 마지막 층을 만들 때마다 이 중 하나가 나온다. 편집기 메뉴 EyeMaze > 마지막 층 순서 구조 고르기로 채우며, 미로 생성 설정·홍채 무늬·파편 자리를 바꾸면 다시 고른다")]
        [SerializeField] private int[] _lastLayerSeeds = new int[0];

        // 시작 감정과 감정별 눈 표현 추가
        [Header("감정")]
        [Tooltip("상담 시작 때의 감정")]
        [SerializeField] private ClientEmotion _startEmotion = ClientEmotion.Calm;
        [Tooltip("이 인물의 감정별 눈 표현. 없는 감정은 기본값(변화 없음)으로 그린다")]
        [SerializeField] private EmotionLook[] _emotionLooks = new EmotionLook[0];
        [Tooltip("이 인물의 핵심 감정 색. 깊이 미로에서 안쪽 깊이로 들어갈수록 벽이 이 색으로 짙어진다. 깊이마다 드는 정도는 미로의 깊이별 모양에서 정하고, 이 색의 투명도만큼 곱해 섞는다. 투명도가 0이면 색이 들지 않는다")]
        [SerializeField] private Color _mazeColor = new Color(1f, 1f, 1f, 0f);

        [Header("문구")]
        [SerializeField, FormerlySerializedAs("introMessage"), TextArea(2, 4)] private string _introMessage;
        [SerializeField, FormerlySerializedAs("idleSituation"), TextArea(2, 4)] private string _idleSituation;
        [SerializeField, FormerlySerializedAs("abyssMessage"), TextArea(1, 3)] private string _abyssMessage;
        [Tooltip("이 사람이 들어와 앉은 뒤 하는 첫마디 (없으면 생략)")]
        [SerializeField, FormerlySerializedAs("entryLine"), SceneText(3)] private string _entryLine;

        [Header("결말")]
        [SerializeField, FormerlySerializedAs("endings")] private List<EndingDef> _endings = new List<EndingDef>();

        [Header("이어지는 상담")]
        [Tooltip("엔딩이 끝나면 호출 없이 바로 이어서 시작할 상담. 같은 사람(Client)의 다른 상담 케이스를 둔다. 비우면 엔딩 뒤 대사로 끝난다")]
        [SerializeField] private ClientCase _continueCase;
        [Tooltip("이어지는 상담으로 넘어가는 엔딩 id")]
        [SerializeField] private string _continueEnding = EndingScript.TRUTH;

        // 이 씬에서는 먼저 하는 말을 건너뛸지
        [NonSerialized] private bool _greetSkipped;

        public int Order => _order;
        public string PersonName => _personName;
        public bool HideNameUntilIntro => _hideNameUntilIntro;
        public string Pronoun => _pronoun;
        public Client Npc => _npc;
        public TextAsset DialogueCsv => _dialogueCsv;
        public bool ReturnToStartChoice => _returnToStartChoice;
        public DialogueScript Script => DialogueScript.Get(_dialogueCsv);

        /// <summary>회차 CSV의 엔딩과 문구. CSV에 없으면 아래 인스펙터 값을 쓴다.</summary>
        public EndingScript EndingData => EndingScript.Get(_dialogueCsv);
        public List<GameObject> FragmentGroups => _fragmentGroups;
        public int MazeSeed => _mazeSeed;
        // 시작 감정 공개
        // 문 플래그 목록 공개
        public string[] GateFlags => _gateFlags;
        public string DoubtFlag => _doubtFlag;
        public List<IrisPatternSheet> IrisPattern => _irisPattern;
        public bool StartInGaze => _startInGaze;
        public bool ShowGazeStart => _showGazeStart;
        public string[] LastLayerOrder => _lastLayerOrder;
        public string AbyssGateAfter => _abyssGateAfter;
        // 빨간 문 앞 파편이 비었으면 -1, 순서 목록에 없는 이름이면 -2를 낸다.
        public int AbyssGateAfterIndex => string.IsNullOrEmpty(_abyssGateAfter) ? -1 : Array.IndexOf(_lastLayerOrder, _abyssGateAfter) is int i && i >= 0 ? i : -2;
        // 순서 목록을 비우면 남은 씨앗이 있어도 마지막 층을 무작위로 만든다.
        public int[] LastLayerSeeds => _lastLayerOrder.Length > 0 ? _lastLayerSeeds : new int[0];
        public ClientEmotion StartEmotion => _startEmotion;
        public Color MazeColor => _mazeColor;
        public string IntroMessage => EndingData?.Text(EndingScript.Intro) ?? _introMessage;
        public string IdleSituation => EndingData?.Text(EndingScript.Idle) ?? _idleSituation;
        public string AbyssMessage => EndingData?.Text(EndingScript.Abyss) ?? _abyssMessage;
        /// <summary>처음 마주 앉자마자 손님이 먼저 하는 말. 회차 CSV의 @greet이며, 없거나 건너뛰기로 했으면 null이다.</summary>
        public string GreetLines => _greetSkipped ? null : EndingData?.Text(EndingScript.Greet);
        /// <summary>미로를 처음 들여다볼 때 안내 한 줄 아래에 붙는 상대의 첫마디. 회차 CSV의 @gaze이며 없으면 null이다.</summary>
        public string GazeLine => EndingData?.Text(EndingScript.Gaze);
        /// <summary>손님이 나가 혼자 남았을 때 기록 전에 나오는 독백. 회차 CSV의 @alone이며 없으면 null이다.</summary>
        public string AloneLines => EndingData?.Text(EndingScript.Alone);
        public string EntryLine => Strings.Scene(_entryLine);
        /// <summary>결말 목록. 엔딩 CSV가 있으면 그걸, 없으면 인스펙터의 목록을 쓴다.</summary>
        public List<EndingDef> Endings
        {
            get
            {
                EndingScript e = EndingData;
                return e != null && e.Endings.Count > 0 ? e.Endings : _endings;
            }
        }

        // 신뢰와 부담감을 없애며 truth·leave 판정 기준 공개를 지움
        /// <summary>truth 판정 열쇠 파편 Flag ID. 회차 CSV truth 행의 key_flag이며 비면 파편 조건이 없다.</summary>
        public string KeyFlag => EndingData?.KeyFlag ?? "";

        void OnValidate()
        {
            // 층 문 수와 동공 입구까지 문 플래그 칸이 모자라면 편집기에서 알린다.
            IrisMaze maze = FindAnyObjectByType<IrisMaze>(FindObjectsInactive.Include);
            if (maze == null) return;
            // 칸 수가 맞아도 비어 있는 칸을 함께 세어 알림
            int missing = 0;
            for (int i = 0; i < maze.GateCount; i++)
                if (i >= _gateFlags.Length || string.IsNullOrEmpty(_gateFlags[i])) missing++;
            if (missing == 0) return;
            Debug.LogWarning($"[상담] '{_personName}'의 문 플래그 {maze.GateCount}칸 중 {missing}칸이 비었다. 층 문 {maze.GateCount - 1}개와 동공 입구까지 {maze.GateCount}칸이 필요하다. 빠진 문은 닫힌 채로 남는다.", this);
        }

        /// <summary>
        /// 이 씬에서는 손님이 먼저 하는 말을 건너뛰게 한다. 다른 씬에 다녀와 이미 들은 말을 되풀이하지 않을 때 쓴다.
        /// 입력값은 없으며, _greetSkipped를 켠다.
        /// </summary>
        public void SkipGreet() => _greetSkipped = true;

        /// <summary>
        /// 이 케이스의 파편 묶음 안에 있는 기억 파편을 모두 모은다 (꺼진 것 포함).
        /// 입력값은 없으며, 파편 목록을 반환한다.
        /// </summary>
        public List<MemoryFragment> Fragments()
        {
            var list = new List<MemoryFragment>();
            foreach (GameObject g in _fragmentGroups)
                if (g != null) list.AddRange(g.GetComponentsInChildren<MemoryFragment>(true));
            return list;
        }

        /// <summary>
        /// 마지막 층 순서 플래그마다 파편을 찾아 (고리, 칸) 자리로 바꾼다. 칸 번호는 미로 칸 수 안으로 돌린다.
        /// _lastLayerOrder, 파편 목록, maze를 사용하며, 순서대로의 칸 목록을 반환한다. 찾지 못한 파편이 있으면 null을 반환한다.
        /// </summary>
        public List<Vector2Int> LastLayerCells(IrisMaze maze)
        {
            var cells = new List<Vector2Int>();
            List<MemoryFragment> fragments = Fragments();
            foreach (string flag in _lastLayerOrder)
            {
                MemoryFragment f = fragments.Find(x => x.Flag == flag);
                if (f == null) return null;
                cells.Add(new Vector2Int(f.Ring, maze.Mod(f.Sector)));
            }
            return cells;
        }

        /// <summary>
        /// 끝난 엔딩 뒤에 이어서 시작할 상담을 찾는다.
        /// endingId와 _continueCase, _continueEnding을 사용하며, 이어지는 상담 또는 (없으면) null을 반환한다.
        /// </summary>
        public ClientCase ContinueAfter(string endingId)
        {
            return _continueCase != null && _continueCase != this && endingId == _continueEnding ? _continueCase : null;
        }

        /// <summary>
        /// 감정의 눈 표현을 찾는다.
        /// emotion과 _emotionLooks를 사용하며, 처음 맞는 표현 또는 (없으면) null을 반환한다.
        /// </summary>
        public EmotionLook LookOf(ClientEmotion emotion)
        {
            foreach (EmotionLook l in _emotionLooks)
                if (l != null && l.Emotion == emotion) return l;
            return null;
        }

        /// <summary>
        /// key_flag와 Flag가 같은 이 케이스의 파편을 찾는다. 하나뿐일 때만 그 파편을 돌려준다.
        /// 입력값은 없으며, 파편(조건이 없거나 못 찾으면 null)을 반환하고 못 찾은 이유를 error에 쓴다.
        /// </summary>
        public MemoryFragment FindKeyFragment(out string error)
        {
            error = "";
            string flag = KeyFlag;
            if (flag.Length == 0) return null;
            MemoryFragment found = null;
            int count = 0;
            foreach (MemoryFragment f in Fragments())
                if (f.Flag == flag) { found = f; count++; }
            if (count == 1) return found;
            error = count == 0 ? $"열쇠 파편 '{flag}'가 '{_personName}' 케이스의 파편에 없다." : $"열쇠 파편 '{flag}'가 '{_personName}' 케이스에 {count}개 있다.";
            return null;
        }
    }
}
