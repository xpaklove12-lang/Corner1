using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization.Tables;

using UnityEditor;
using UnityEditor.Localization;

namespace EyeMaze
{
    /// <summary>사건 자료의 문구 참조와 현재 게임 코드의 진행 순서를 편집기에 제공한다.</summary>
    internal sealed class DialogueFlow
    {
        private const string PREFABS = "Assets/Prefabs/UI/Investigation/";
        private const string CHAT = "CaseMessenger.";
        private const string HANDOVER = "CaseHandover.";
        private const string REPORT = "DispatchReport.";

        internal sealed class Row
        {
            internal int Parent { get; }
            internal int Link { get; set; } = -1;
            internal string Title { get; }
            internal string Method { get; }
            internal long Id { get; }
            internal bool UsesCaseTime { get; }
            internal CaseStage Stage { get; }
            internal bool IsTime { get; }
            internal string Cue { get; }
            internal string PreviousCue { get; set; }
            internal bool Branch => Method == null && !IsTime;

            /// <summary>부모 행과 문구 정보, 진행 단계 stage와 시간 노드 여부 isTime을 도표 행에 저장한다.</summary>
            internal Row(int parent, string title, string method, long id, bool usesCaseTime = false, CaseStage stage = CaseStage.Start, bool isTime = false, string cue = null)
            {
                Parent = parent;
                Title = title;
                Method = method;
                Id = id;
                UsesCaseTime = usesCaseTime;
                Stage = stage;
                IsTime = isTime;
                Cue = cue;
            }
        }

        private int _parent = -1;
        private CaseStage _stage;
        private readonly List<Row> _rows = new List<Row>();
        private readonly SharedTableData _shared;
        private readonly SerializedObject _day;
        private readonly SerializedObject _chat;
        private readonly SerializedObject _report;
        private readonly SerializedObject _handover;
        private readonly IReadOnlyList<CaseClockNode> _nodes;

        internal IReadOnlyList<Row> Rows => _rows;

        /// <summary>선택한 일차와 화면 번호에 맞춰 실제 프리팹과 사건의 문구를 읽어 흐름을 만든다.</summary>
        internal DialogueFlow(StringTableCollection game, CaseDay day, int page, IReadOnlyList<CaseClockNode> nodes = null)
        {
            _nodes = nodes ?? day.ClockNodes;
            _shared = game.SharedData;
            _day = new SerializedObject(day);
            var messenger = AssetDatabase.LoadAssetAtPath<GameObject>(PREFABS + "메신저창.prefab");
            var report = AssetDatabase.LoadAssetAtPath<GameObject>(PREFABS + "출동 보고.prefab");
            _chat = new SerializedObject(messenger.GetComponentInChildren<CaseMessenger>(true));
            _handover = new SerializedObject(messenger.GetComponentInChildren<CaseHandover>(true));
            _report = new SerializedObject(report.GetComponentInChildren<DispatchReport>(true));
            if (page == 0) Handover();
            if (page == 1) Attachments();
            if (page == 2) Dispatch();
            foreach (Row row in _rows)
            {
                if (row.Parent < 0 || row.IsTime) continue;
                Row parent = _rows[row.Parent];
                if (parent.Stage != row.Stage) continue;
                row.PreviousCue = HasNode(parent.Cue) ? parent.Cue : parent.PreviousCue;
            }
        }

        /// <summary>대사 지점 cue에 이 사건의 별도 시각이 연결돼 있는지 반환한다.</summary>
        private bool HasNode(string cue) => cue != null && _nodes.Any(node => node.Point == cue);

        /// <summary>달력의 일차 배열을 읽어 플레이 순서대로 사건 목록을 반환한다.</summary>
        internal static CaseDay[] Days()
        {
            var calendar = AssetDatabase.LoadAssetAtPath<CaseCalendar>("Assets/Data/CaseCalendar.asset");
            var days = new SerializedObject(calendar).FindProperty("_days");
            return Enumerable.Range(0, days.arraySize).Select(i => (CaseDay)days.GetArrayElementAtIndex(i).objectReferenceValue).ToArray();
        }

        /// <summary>조건 제목을 지정한 부모 행의 분기 또는 직전 행의 후속 단계로 추가한다.</summary>
        private void Branch(string title, int? parent = null)
        {
            _rows.Add(new Row(parent ?? _parent, title, null, 0, stage: _stage));
            _parent = _rows.Count - 1;
        }

        /// <summary>현재 동작에서 단계별 시간 수정 노드를 옆으로 연결하고 다음 대사가 이어질 부모는 유지한다.</summary>
        private void TimeNode(string cue = null)
        {
            string title = "시간 수정  ·  " + (cue == null ? DialogueCaseTimes.StageNames[(int)_stage] : "대사");
            _rows.Add(new Row(_parent, title, null, 0, stage: _stage, isTime: true, cue: cue));
        }

        /// <summary>문구 text에서 Game 번호를 찾아 처리 메서드와 사건 시각 사용 여부를 표시 목록에 넣는다.</summary>
        private void Line(string title, string method, SerializedProperty text = null, bool usesCaseTime = true, CaseStage? stage = null, string cue = null)
        {
            long id = 0;
            if (text != null)
            {
                string table = text.FindPropertyRelative("m_TableReference.m_TableCollectionName").stringValue;
                if (table != _shared.TableCollectionName && table != "GUID:" + _shared.TableCollectionNameGuid.ToString("N"))
                    throw new InvalidOperationException(text.propertyPath + " 항목의 Game 표 연결을 확인하세요.");
                var entry = text.FindPropertyRelative("m_TableEntryReference");
                id = entry.FindPropertyRelative("m_KeyId").longValue;
                if (id == 0) id = _shared.GetId(entry.FindPropertyRelative("m_Key").stringValue);
                if (_shared.GetEntry(id) == null) throw new InvalidOperationException(text.propertyPath + " 문구가 없습니다.");
            }
            _rows.Add(new Row(_parent, title, method, id, usesCaseTime, stage ?? _stage, cue: cue));
            _parent = _rows.Count - 1;
            if (HasNode(cue)) TimeNode(cue);
        }

        /// <summary>사건 문서의 식별자와 필드 이름으로 연결된 문구 속성을 반환한다.</summary>
        private SerializedProperty Document(string id, string field)
        {
            var docs = _day.FindProperty("_documents");
            for (int i = 0; i < docs.arraySize; i++)
            {
                var doc = docs.GetArrayElementAtIndex(i);
                if (doc.FindPropertyRelative("_id").stringValue == id) return doc.FindPropertyRelative(field);
            }
            throw new InvalidOperationException(id + " 문서가 없습니다.");
        }

        /// <summary>선택한 사건의 수신과 답장 배열을 교차 배치하고 마지막 인계 이벤트를 붙인다.</summary>
        private void Handover()
        {
            var incoming = _day.FindProperty("_messages");
            var replies = _day.FindProperty("_answers");
            Line("대화 요청", HANDOVER + "Prepare", _handover.FindProperty("_textInvite"));
            TimeNode();
            for (int i = 0; i < incoming.arraySize; i++)
            {
                Line($"강연수  ·  수신 {i + 1}", HANDOVER + "ReceivePage", incoming.GetArrayElementAtIndex(i), cue: ClockCue.Message(i));
                if (i < replies.arraySize)
                    Line($"수사관  ·  답장 전송 {i + 1}", HANDOVER + "Advance", replies.GetArrayElementAtIndex(i), cue: ClockCue.Answer(i));
            }
            Line("사건 기록 갱신", HANDOVER + "ReceivePage", Document("case.profile", "_title"), false);
            Line("접수기록 본문", "CaseDesktop.OpenProfile", Document("case.profile", "_body"));
            Line("수정체 파일 수신", CHAT + "ShowLens", Document("case.brief", "_file"), false, cue: ClockCue.LENS);
            Line("수신 완료 → 장비 열기 및 동료 연락", HANDOVER + "Advance", cue: ClockCue.FINISH);
        }

        /// <summary>인계가 끝나면 각 연락처에 도착하는 문서와 수신 선택을 나누어 표시한다.</summary>
        private void Attachments()
        {
            _stage = CaseStage.FirstReading;
            Line("첫 사진 수신", "EvidenceReader.Receive");
            TimeNode();
            Line("사진 판독 후 동료 연락", CHAT + "ReceiveFirstContact");
            int arrival = _parent;
            var contacts = _chat.FindProperty("_contacts");
            for (int i = 0; i < contacts.arraySize; i++)
            {
                string id = contacts.GetArrayElementAtIndex(i).stringValue;
                if (id == "case.brief") continue;
                Branch(id == "case.field" ? "현장팀" : "감식반", arrival);
                Line(id == "case.field" ? "첫 판독 후 연락" : "두 번째 판독 후 연락", CHAT + "ReceiveFirstContact", Document(id, "_message"), cue: ClockCue.Offer(id));
                Line("첨부 파일", CHAT + "ShowOffer", Document(id, "_file"), false);
                int offer = _parent;
                Branch("받기");
                Line("수신 완료", CHAT + "CompleteTransfer", _chat.FindProperty("_textSaved"), cue: ClockCue.Saved(id));
                Line("문서 열기", "CaseDesktop.OpenNotepad", Document(id, "_body"),
                    stage: id == "case.field" ? CaseStage.Start : CaseStage.FirstReading);
                Branch("거절", offer);
                Line("거절 기록", CHAT + "Reject", _chat.FindProperty("_textRefused"), cue: ClockCue.Rejected(id));
                Line("다시 받기 → 첨부 제안으로 복귀", CHAT + "Receive", _chat.FindProperty("_textRetry"), false, cue: ClockCue.Reopen(id));
                _rows[_parent].Link = offer;
            }
        }

        /// <summary>출동 보고 프리팹의 문구 필드와 실행 메서드를 직전 행 아래에 추가한다.</summary>
        private void Operation(string title, string method, string field, string cue = null) =>
            Line(title, REPORT + method, _report.FindProperty("_textOperation" + field), cue: cue);

        /// <summary>출동 확인과 번복, 수색 결과 및 일차별 추가 증거 조건을 실행 순서로 표시한다.</summary>
        private void Dispatch()
        {
            _stage = CaseStage.FirstReading;
            Operation("후보 구역 보고  ·  재보고 시 대기로 직행", "Begin", "Report", ClockCue.REPORT);
            int start = _parent;
            Branch("첫 보고");
            Operation("강연수  ·  구역 확인", "Begin", "Check", ClockCue.CHECK);
            int check = _parent;
            Operation("수사관  ·  동의", "Advance", "Agree", ClockCue.AGREE);
            Operation("현장팀 대기  ·  출동 여부 확인", "AskDeploy", "Standby", ClockCue.STANDBY);
            int standby = _parent;
            _rows[start].Link = standby;
            Branch("재검토");
            _rows[check].Link = _parent;
            Operation("지도 복귀 → 재보고  ·  기회 유지", "Reconsider", "Reconsider", ClockCue.RECONSIDER);
            _rows[_parent].Link = start;
            _stage = CaseStage.Dispatch;
            Branch("출동 지시", standby);
            Operation("수사관  ·  명령 전송", "Advance", "Order");
            TimeNode();
            Line("현장팀 대화방  ·  지시", CHAT + "Dispatch", _chat.FindProperty("_textOrder"), cue: ClockCue.ORDER);
            Line("현장팀 대화방  ·  응답", CHAT + "Dispatch", _chat.FindProperty("_textAcknowledge"), cue: ClockCue.ACKNOWLEDGE);
            Operation("전송 완료  ·  수신 후 수색", "Advance", "Sent", ClockCue.SENT);
            Line("수색 판정 → 발견 또는 헛걸음 연출", REPORT + "Search", cue: ClockCue.SEARCH);
            int result = _parent;
            _stage = CaseStage.Discovery;
            Branch("시신 발견");
            TimeNode();
            Operation("발견 보고", "Conclude", "Found", ClockCue.FOUND);
            Operation("검안서 요청", "Advance", "Autopsy", ClockCue.AUTOPSY);
            Line("감식반  ·  검안서와 외표 소견서 도착", CHAT + "OfferAutopsy", Document("case.autopsy", "_message"), cue: ClockCue.Offer("case.autopsy"));
            _stage = CaseStage.AutopsyReceived;
            Line("검안서와 외표 소견서 수신 완료", CHAT + "CompleteTransfer", _chat.FindProperty("_textSaved"));
            TimeNode();
            Line("검안서 열기", "CaseDesktop.OpenNotepad", Document("case.autopsy", "_body"), stage: CaseStage.Discovery);
            Line("외표 소견서 열기", "CaseDesktop.OpenNotepad", Document("case.external", "_body"));
            if (_day.FindProperty("_belongings").arraySize > 0)
            {
                Branch("검안서 열람 후 대기 시간 경과  ·  신원 미확정");
                Line("소지품 연락 예약", CHAT + "TickBelongings");
                Line("감식반  ·  소지품 도착", CHAT + "OfferBelongings", Document("case.belongings", "_message"), cue: ClockCue.Offer("case.belongings"));
            }
            _stage = CaseStage.Dispatch;
            Branch("헛걸음  ·  기회 남음", result);
            Operation("미발견 보고", "Conclude", "Empty", ClockCue.EMPTY);
            Operation("사진 재검토 → 후보 재선택", "ReturnToPhotos", "Retry", ClockCue.RETRY);
            Branch("헛걸음  ·  기회 소진", result);
            Operation("수사 종료 → 게임오버", "Conclude", "Removed", ClockCue.REMOVED);
        }
    }
}
