using System.Collections.Generic;
using System;

using UnityEngine.Localization;
using UnityEngine.Serialization;
using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 상담 한 건(손님 한 명)의 데이터. 그 사람과 대화를 시작할 때 디렉터가 이 데이터를 불러온다.
    /// 인물·회차 CSV(Data/Dialogue/인물_DayN.csv) 하나에서 상담 대화와 엔딩·문구를 읽는다.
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

        [Header("대화")]
        [Tooltip("이 사람의 Game 공통 표와 문서 이름. 상담 대화와 엔딩·문구를 함께 읽는다")]
        [SerializeField, InspectorName("대사 문서")] private GameDataTable _dialogueCsv;
        [Tooltip("시작 장면이 아닌 곳에서 '다른 이야기를 해볼까요?'로 처음 이야기로 돌아가는 선택지를 붙일지. 한 줄로 이어지는 대화는 끈다")]
        [SerializeField] private bool _returnToStartChoice = true;
        [Header("문구")]
        [SerializeField, FormerlySerializedAs("introMessage"), TextArea(2, 4)] private string _introMessage;
        [SerializeField, FormerlySerializedAs("idleSituation"), TextArea(2, 4)] private string _idleSituation;
        [Tooltip("이 사람이 들어와 앉은 뒤 하는 첫마디 (없으면 생략)")]
        [SerializeField, FormerlySerializedAs("entryLine")] private LocalizedString _entryLine = new LocalizedString();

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
        public GameDataTable DialogueCsv => _dialogueCsv;
        public bool ReturnToStartChoice => _returnToStartChoice;
        public DialogueScript Script => DialogueScript.Get(_dialogueCsv);

        /// <summary>회차 CSV의 엔딩과 문구. CSV에 없으면 아래 인스펙터 값을 쓴다.</summary>
        public EndingScript EndingData => EndingScript.Get(_dialogueCsv);
        public string IntroMessage => EndingData?.Text(EndingScript.Intro) ?? _introMessage;
        public string IdleSituation => EndingData?.Text(EndingScript.Idle) ?? _idleSituation;
        /// <summary>처음 마주 앉자마자 손님이 먼저 하는 말. 회차 CSV의 @greet이며, 없거나 건너뛰기로 했으면 null이다.</summary>
        public string GreetLines => _greetSkipped ? null : EndingData?.Text(EndingScript.Greet);
        /// <summary>손님이 나가 혼자 남았을 때 기록 전에 나오는 독백. 회차 CSV의 @alone이며 없으면 null이다.</summary>
        public string AloneLines => EndingData?.Text(EndingScript.Alone);
        public string EntryLine => (_entryLine.IsEmpty ? "" : _entryLine.GetLocalizedString());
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
        /// 이 씬에서는 손님이 먼저 하는 말을 건너뛰게 한다. 다른 씬에 다녀와 이미 들은 말을 되풀이하지 않을 때 쓴다.
        /// 입력값은 없으며, _greetSkipped를 켠다.
        /// </summary>
        public void SkipGreet() => _greetSkipped = true;

        /// <summary>
        /// 끝난 엔딩 뒤에 이어서 시작할 상담을 찾는다.
        /// endingId와 _continueCase, _continueEnding을 사용하며, 이어지는 상담 또는 (없으면) null을 반환한다.
        /// </summary>
        public ClientCase ContinueAfter(string endingId)
        {
            return _continueCase != null && _continueCase != this && endingId == _continueEnding ? _continueCase : null;
        }
    }
}
