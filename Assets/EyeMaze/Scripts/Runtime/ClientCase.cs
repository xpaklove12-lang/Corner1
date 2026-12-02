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
        [SerializeField, FormerlySerializedAs("personName")] private string _personName = "은재";
        [Tooltip("엔딩/심연 문구에서 쓰는 3인칭 (그녀 / 그)")]
        [SerializeField, FormerlySerializedAs("pronoun")] private string _pronoun = "그녀";
        [Tooltip("필드에 앉아 있는 이 사람")]
        [SerializeField, FormerlySerializedAs("npc")] private FieldNPC _npc;

        [Header("눈 속")]
        [Tooltip("이 사람의 인물·회차 CSV (UTF-8, Data/Dialogue/인물_DayN.csv). 상담 대화와 엔딩·문구를 함께 읽는다")]
        [SerializeField] private TextAsset _dialogueCsv;
        [Tooltip("시작 장면이 아닌 곳에서 '다른 이야기를 해볼까요?'로 처음 이야기로 돌아가는 선택지를 붙일지. 한 줄로 이어지는 대화는 끈다")]
        [SerializeField] private bool _returnToStartChoice = true;
        [Tooltip("이 케이스의 기억 파편 묶음들 (층마다 하나)")]
        [SerializeField, FormerlySerializedAs("fragmentGroups")] private List<GameObject> _fragmentGroups = new List<GameObject>();
        [Tooltip("미로 모양 (seed)")]
        [SerializeField, FormerlySerializedAs("mazeSeed")] private int _mazeSeed = 12345;
        // 층 문을 여는 플래그 목록 추가
        [Tooltip("층 문을 여는 플래그. 0번이 1층으로 들어가는 문이다. 층 문 다음 칸은 동공 입구 문이다. 비우면 층 문은 처음부터 열려 있고, 동공 입구는 동공 열림으로 열린다")]
        [SerializeField] private string[] _gateFlags = new string[0];

        // 시작 감정과 감정별 눈 표현 추가
        [Header("감정")]
        [Tooltip("상담 시작 때의 감정")]
        [SerializeField] private ClientEmotion _startEmotion = ClientEmotion.Calm;
        [Tooltip("이 인물의 감정별 눈 표현. 없는 감정은 기본값(변화 없음)으로 그린다")]
        [SerializeField] private EmotionLook[] _emotionLooks = new EmotionLook[0];

        [Header("문구")]
        [SerializeField, FormerlySerializedAs("introMessage"), TextArea(2, 4)] private string _introMessage;
        [SerializeField, FormerlySerializedAs("idleSituation"), TextArea(2, 4)] private string _idleSituation;
        [SerializeField, FormerlySerializedAs("abyssMessage"), TextArea(1, 3)] private string _abyssMessage;
        [Tooltip("이 사람이 들어와 앉은 뒤 하는 첫마디 (없으면 생략)")]
        [SerializeField, FormerlySerializedAs("entryLine"), SceneText(3)] private string _entryLine;

        [Header("결말")]
        [SerializeField, FormerlySerializedAs("endings")] private List<EndingDef> _endings = new List<EndingDef>();

        [Header("이어지는 상담")]
        [Tooltip("엔딩이 끝나면 호출 없이 바로 이어서 시작할 상담. 같은 사람(FieldNPC)의 다른 상담 케이스를 둔다. 비우면 엔딩 뒤 대사로 끝난다")]
        [SerializeField] private ClientCase _continueCase;
        [Tooltip("이어지는 상담으로 넘어가는 엔딩 id")]
        [SerializeField] private string _continueEnding = EndingScript.TRUTH;

        public int Order => _order;
        public string PersonName => _personName;
        public string Pronoun => _pronoun;
        public FieldNPC Npc => _npc;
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
        public ClientEmotion StartEmotion => _startEmotion;
        public string IntroMessage => EndingData?.Text(EndingScript.Intro) ?? _introMessage;
        public string IdleSituation => EndingData?.Text(EndingScript.Idle) ?? _idleSituation;
        public string AbyssMessage => EndingData?.Text(EndingScript.Abyss) ?? _abyssMessage;
        /// <summary>처음 마주 앉자마자 손님이 먼저 하는 말. 회차 CSV의 @greet이며 없으면 null이다.</summary>
        public string GreetLines => EndingData?.Text(EndingScript.Greet);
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
    }
}
