using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.Localization.Tables;

using UnityEditor;
using UnityEditor.Localization;

namespace EyeMaze
{
    /// <summary>사건별 일시 초안과 Game 표의 서식을 합쳐 편집기 미리보기를 만든다.</summary>
    [Serializable]
    internal sealed class DialogueCaseTimes
    {
        internal static readonly string[] StageNames = { "사건 시작", "첫 판독", "파견", "시신 발견", "검안 정보 수신" };

        [Serializable]
        private sealed class Edit
        {
            [SerializeField] private CaseDay _day;
            [SerializeField] private long _original;
            [SerializeField] private long _ticks;
            [SerializeField] private CaseSchedule _originalSchedule;
            [SerializeField] private CaseSchedule _schedule;
            [SerializeField] private CaseClockNode[] _originalNodes;
            [SerializeField] private CaseClockNode[] _nodes;

            internal CaseDay Day => _day;
            internal DateTime Original => new DateTime(_original);
            internal DateTime Value => new DateTime(_ticks);
            internal CaseSchedule Schedule => _schedule;
            internal IReadOnlyList<CaseClockNode> Nodes => _nodes ?? _day.ClockNodes;
            internal bool Conflict => _day.StartTime != Original || !_day.Schedule.Equals(_originalSchedule) ||
                (_originalNodes != null && !_originalNodes.SequenceEqual(_day.ClockNodes));

            /// <summary>사건 day의 원본을 old에서 이어받고 새 일시 value, 단계별 schedule과 대사 노드 nodes를 보관한다.</summary>
            internal Edit(CaseDay day, DateTime value, CaseSchedule schedule, Edit old, IReadOnlyList<CaseClockNode> nodes)
            {
                _day = day;
                _original = old?._original ?? day.StartTime.Ticks;
                _originalSchedule = old?._originalSchedule ?? day.Schedule;
                _ticks = value.Ticks;
                _schedule = schedule;
                _originalNodes = old?._originalNodes ?? day.ClockNodes.ToArray();
                _nodes = nodes.ToArray();
            }
        }

        [SerializeField] private List<Edit> _edits = new List<Edit>();
        private Vector2 _scroll;
        private readonly Dictionary<long, CaseDay> _owners = new Dictionary<long, CaseDay>();

        internal int Count => _edits.Count;

        /// <summary>사건 목록 days에서 각 문구를 참조하는 사건을 모으고 여러 사건이 함께 쓰는 문구는 공용으로 표시한다.</summary>
        internal void ReadOwners(CaseDay[] days)
        {
            _owners.Clear();
            foreach (CaseDay day in days)
            {
                using var asset = new SerializedObject(day);
                using var property = asset.GetIterator();
                while (property.Next(true))
                {
                    if (property.name != "m_KeyId" || property.longValue == 0) continue;
                    long id = property.longValue;
                    _owners[id] = _owners.TryGetValue(id, out CaseDay owner) && owner != day ? null : day;
                }
            }
        }

        /// <summary>문구 id가 한 사건에 속하면 그 사건을, 공용 문구이면 미리보기에서 선택한 selected를 반환한다.</summary>
        internal CaseDay Owner(long id, CaseDay selected) =>
            _owners.TryGetValue(id, out CaseDay owner) && owner != null ? owner : selected;

        /// <summary>사건 day의 대사 지점 cue 또는 기본 단계 stage의 시각을 초안 우선으로 반환한다.</summary>
        internal DateTime Value(CaseDay day, CaseStage stage = CaseStage.Start, string cue = null)
        {
            Edit edit = _edits.Find(e => e.Day == day);
            DateTime start = edit?.Value ?? day.StartTime;
            if (cue != null)
                foreach (CaseClockNode node in edit?.Nodes ?? day.ClockNodes)
                    if (node.Point == cue) return node.At(start);
            return (edit?.Schedule ?? day.Schedule).At(start, stage);
        }

        /// <summary>사건 day의 도표에 표시할 추가 시각 목록을 초안 우선으로 반환한다.</summary>
        internal IReadOnlyList<CaseClockNode> Nodes(CaseDay day) => _edits.Find(e => e.Day == day)?.Nodes ?? day.ClockNodes;

        /// <summary>사건 day의 대사 지점 cue에 시각 value를 추가하거나 수정한다. 값이 없으면 해당 연결만 제거한다.</summary>
        internal void SetNode(CaseDay day, string cue, DateTime? value)
        {
            var nodes = Nodes(day).ToList();
            int index = nodes.FindIndex(node => node.Point == cue);
            if (!value.HasValue) nodes.RemoveAt(index);
            else if (index < 0) nodes.Add(new CaseClockNode(cue, Value(day), value.Value));
            else nodes[index] = new CaseClockNode(cue, Value(day), value.Value);
            Set(day, Value(day), _edits.Find(e => e.Day == day)?.Schedule ?? day.Schedule, nodes);
        }

        /// <summary>사건 day의 단계 stage를 일시 value로 바꾸며 시작일 변경 시 나머지 단계와의 일수 차이를 유지한다.</summary>
        private void SetClock(CaseDay day, CaseStage stage, DateTime value)
        {
            CaseSchedule schedule = _edits.Find(e => e.Day == day)?.Schedule ?? day.Schedule;
            DateTime start = Value(day);
            if (stage == CaseStage.Start) start = value;
            else schedule.Set(stage, start, value);
            Set(day, start, schedule);
        }

        /// <summary>사건 day에서 단계 stage 또는 지점 cue의 날짜 차이와 시분이 저장값과 다른지 반환한다.</summary>
        internal bool ClockChanged(CaseDay day, CaseStage stage, string cue = null)
        {
            if (stage == CaseStage.Start && cue == null) return Value(day) != day.StartTime;
            if (cue == null) return Value(day, stage) != day.Schedule.At(Value(day), stage);
            var node = new CaseClockNode(cue, Value(day), Value(day, stage, cue));
            return !day.ClockNodes.Contains(node);
        }

        /// <summary>일시 value의 연월일을 입력받아 해당 월의 마지막 날을 넘지 않는 날짜를 반환한다.</summary>
        private static DateTime DateFields(DateTime value)
        {
            int year = Part(value.Year, "년", 1, 9999);
            int month = Part(value.Month, "월", 1, 12);
            int date = Part(value.Day, "일", 1, DateTime.DaysInMonth(year, month));
            return new DateTime(year, month, date);
        }

        /// <summary>사건 day의 단계 stage 또는 지점 cue의 일시를 입력받고 좁은 창에서는 split으로 날짜와 시간을 나눠 표시한다.</summary>
        private void DrawClockFields(CaseDay day, CaseStage stage, string cue = null, bool split = false)
        {
            DateTime value = Value(day, stage, cue);
            DateTime date;
            using (new EditorGUILayout.HorizontalScope())
                date = DateFields(value);
            if (!split) GUILayout.Space(10);
            DateTime next;
            using (new EditorGUILayout.HorizontalScope())
            {
                int hour = Part(value.Hour, "시", 0, 23);
                int minute = Part(value.Minute, "분", 0, 59);
                next = date.AddHours(hour).AddMinutes(minute);
            }
            if (next == value) return;
            if (cue == null) SetClock(day, stage, next);
            else SetNode(day, cue, next);
        }

        /// <summary>사건 day의 연결 동작 source에 설정한 시각을 편집하고 언어 tables와 문구 초안 changes로 표시를 비교한다.</summary>
        internal void DrawTimeNode(CaseDay day, DialogueFlow.Row source, StringTable[] tables, DialogueChanges changes)
        {
            CaseStage stage = source.Stage;
            string cue = source.Cue;
            GUILayout.Label($"{day.Number}   ·   사건 시작일 {Value(day):yyyy-MM-dd}", EditorStyles.miniLabel);
            GUILayout.Space(10);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                DrawClockFields(day, stage, cue, true);
                var original = day.ClockNodes.FirstOrDefault(node => node.Point == cue);
                using (new EditorGUI.DisabledScope(!ClockChanged(day, stage, cue) || (cue != null && original.Point == null)))
                {
                    if (GUILayout.Button("일시 되돌리기", EditorStyles.miniButton))
                    {
                        GUIUtility.keyboardControl = 0;
                        if (cue != null) SetNode(day, cue, original.At(Value(day)));
                        else if (stage == CaseStage.Start) SetClock(day, stage, day.StartTime);
                        else SetClock(day, stage, day.Schedule.At(Value(day), stage));
                    }
                }
            }
            DateTime value = Value(day, stage, cue);
            if (cue != null)
            {
                DateTime before = Value(day, stage, source.PreviousCue);
                EditorGUILayout.LabelField("갈래의 이전 일시", before.ToString("yyyy-MM-dd HH:mm"));
                if (value < before) EditorGUILayout.HelpBox("갈래의 이전 시각보다 이릅니다.", MessageType.Warning);
            }
            else if (stage > CaseStage.Start)
            {
                DateTime before = Value(day, stage - 1);
                EditorGUILayout.LabelField("이전  ·  " + StageNames[(int)stage - 1], before.ToString("yyyy-MM-dd HH:mm"));
                if (value < before) EditorGUILayout.HelpBox("앞 단계보다 이른 시각입니다.", MessageType.Warning);
            }
            if (stage < CaseStage.AutopsyReceived)
            {
                DateTime after = Value(day, stage + 1);
                EditorGUILayout.LabelField("다음  ·  " + StageNames[(int)stage + 1], after.ToString("yyyy-MM-dd HH:mm"));
                if (value > after) EditorGUILayout.HelpBox("다음 단계보다 늦은 시각입니다.", MessageType.Warning);
            }
            GUILayout.Space(10);
            GUILayout.Label("언어별 표시", EditorStyles.boldLabel);
            foreach (StringTable table in tables)
            {
                CaseTime preview = Preview(day, table, changes, stage, cue);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Label(table.LocaleIdentifier.Code.ToUpperInvariant(), GUILayout.Width(34));
                    GUILayout.Label(preview.Date + "   " + preview.Clock);
                }
            }
            EditorGUILayout.HelpBox(cue == null && stage == CaseStage.Start ? "시작일을 옮기면 다른 시간 노드의 날짜도 같은 일수만큼 이동합니다." :
                cue == null ? "같은 사건과 단계를 쓰는 대사에 함께 반영됩니다. 전체 저장(Ctrl+S)으로 시간표를 저장하세요." :
                "연결한 동작을 실행할 때부터 적용됩니다. 이미 지난 시각은 건너뜁니다. 전체 저장(Ctrl+S)으로 저장하세요.", MessageType.Info);
        }

        /// <summary>사건 day의 새 시작 일시 value와 시간표 schedule을 저장하고 기존 값과 같으면 초안을 제거한다.</summary>
        private void Set(CaseDay day, DateTime value, CaseSchedule schedule, IReadOnlyList<CaseClockNode> nodes = null)
        {
            Edit old = _edits.Find(e => e.Day == day);
            nodes ??= old?.Nodes ?? day.ClockNodes;
            _edits.Remove(old);
            if (value != day.StartTime || !schedule.Equals(day.Schedule) || !nodes.SequenceEqual(day.ClockNodes))
                _edits.Add(new Edit(day, value, schedule, old, nodes));
        }

        /// <summary>저장 전 외부 변경과 game의 대사 갈래별 시각 순서를 살펴보고 첫 오류를 반환한다.</summary>
        internal string Validate(DialogueTables game)
        {
            foreach (Edit edit in _edits)
            {
                if (!edit.Day) return "편집 중인 사건이 삭제됐습니다. 사건 시간 초안을 되돌려 주세요.";
                if (edit.Conflict)
                    return edit.Day.name + "의 일시가 외부에서 바뀌었습니다. 사건 시간에서 되돌린 후 다시 입력해 주세요.";
                for (CaseStage stage = CaseStage.FirstReading; stage <= CaseStage.AutopsyReceived; stage++)
                    if (Value(edit.Day, stage) < Value(edit.Day, stage - 1))
                        return edit.Day.Number + "의 " + StageNames[(int)stage] + " 시각이 앞 단계보다 이릅니다.";
                if (edit.Nodes.Count == 0) continue;
                for (int page = 0; page < 3; page++)
                {
                    var rows = new DialogueFlow(game, edit.Day, page, edit.Nodes).Rows;
                    foreach (var clock in rows)
                    {
                        if (!clock.IsTime || clock.Cue == null) continue;
                        var source = rows[clock.Parent];
                        DateTime value = Value(edit.Day, source.Stage, source.Cue);
                        if (value < Value(edit.Day, source.Stage, source.PreviousCue) ||
                            (source.Stage < CaseStage.AutopsyReceived && value > Value(edit.Day, source.Stage + 1)))
                            return $"{edit.Day.Number}의 ‘{source.Title}’ 시간 노드를 이전 시각과 다음 단계 사이로 조정하세요.";
                    }
                }
            }
            return null;
        }

        /// <summary>각 초안의 연월일과 시분을 사건 에셋에 기록하고 저장된 초안을 비운다.</summary>
        internal void Save()
        {
            foreach (Edit edit in _edits)
            {
                using var asset = new SerializedObject(edit.Day);
                DateTime value = edit.Value;
                asset.FindProperty("_year").intValue = value.Year;
                asset.FindProperty("_month").intValue = value.Month;
                asset.FindProperty("_day").intValue = value.Day;
                asset.FindProperty("_hour").intValue = value.Hour;
                asset.FindProperty("_minute").intValue = value.Minute;
                asset.FindProperty("_schedule").boxedValue = edit.Schedule;
                var nodes = asset.FindProperty("_clockNodes");
                nodes.arraySize = edit.Nodes.Count;
                for (int i = 0; i < nodes.arraySize; i++)
                    nodes.GetArrayElementAtIndex(i).boxedValue = edit.Nodes[i];
                asset.ApplyModifiedProperties();
                AssetDatabase.SaveAssetIfDirty(edit.Day);
            }
            Clear();
        }

        /// <summary>사건 에셋을 그대로 두고 모든 일시 초안을 비운다.</summary>
        internal void Clear() => _edits.Clear();

        /// <summary>사건 day와 언어 table에 연결된 두 서식의 초안 changes를 사용해 미리보기 일시를 반환한다.</summary>
        internal CaseTime Preview(CaseDay day, StringTable table, DialogueChanges changes, CaseStage stage = CaseStage.Start, string cue = null)
        {
            long date = LocalizationEditorSettings.GetStringTableCollection(day.Date.TableReference).SharedData.GetEntryFromReference(day.Date.TableEntryReference).Id;
            long clock = LocalizationEditorSettings.GetStringTableCollection(day.ClockFormat.TableReference).SharedData.GetEntryFromReference(day.ClockFormat.TableEntryReference).Id;
            return new CaseTime(Value(day, stage, cue), table.LocaleIdentifier.Code, changes.Text(table, date), changes.Text(table, clock));
        }

        /// <summary>사건 days의 시각과 언어 tables의 서식을 편집하고 drawAddedClocks로 대사 노드를 표시한 뒤 선택한 사건 번호를 반환한다.</summary>
        internal int Draw(CaseDay[] days, int selected, StringTable[] tables, DialogueChanges changes, Action<CaseDay> drawAddedClocks)
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            GUILayout.Space(8);
            GUILayout.Label("사건별 시작 일시", EditorStyles.boldLabel);
            GUILayout.Label("시작일을 옮기면 다른 노드의 날짜도 함께 이동합니다. 전체 저장으로 시간표와 문구를 함께 저장합니다.");
            GUILayout.Space(6);
            for (int i = 0; i < days.Length; i++)
            {
                CaseDay day = days[i];
                using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                {
                    if (GUILayout.Toggle(i == selected, day.Number + "   ·   " + day.name, EditorStyles.miniButton, GUILayout.Width(205)))
                        selected = i;
                    DateTime value = Value(day);
                    DrawClockFields(day, CaseStage.Start);
                    if (Value(day) != value) selected = i;
                    GUILayout.FlexibleSpace();
                    if (_edits.Exists(e => e.Day == day))
                    {
                        GUILayout.Label("시간표 수정 중", EditorStyles.miniLabel);
                        if (GUILayout.Button("되돌리기", EditorStyles.miniButton)) Set(day, day.StartTime, day.Schedule, day.ClockNodes);
                    }
                    if (GUILayout.Button("에셋", EditorStyles.miniButton, GUILayout.Width(42))) EditorGUIUtility.PingObject(day);
                }
            }
            GUILayout.Space(14);
            CaseDay current = days[selected];
            DrawSchedule(current, tables, changes);
            drawAddedClocks(current);
            GUILayout.Space(10);
            GUILayout.Label(current.Number + "   ·   언어별 미리보기", EditorStyles.boldLabel);
            GUILayout.Label("날짜와 시각 서식은 같은 Game 항목을 쓰는 사건에 함께 적용됩니다.");
            long dateId = LocalizationEditorSettings.GetStringTableCollection(current.Date.TableReference).SharedData.GetEntryFromReference(current.Date.TableEntryReference).Id;
            long clockId = LocalizationEditorSettings.GetStringTableCollection(current.ClockFormat.TableReference).SharedData.GetEntryFromReference(current.ClockFormat.TableEntryReference).Id;
            foreach (StringTable table in tables)
            {
                using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                {
                    GUILayout.Label(table.LocaleIdentifier.Code.ToUpperInvariant(), EditorStyles.boldLabel, GUILayout.Width(40));
                    FormatField(table, changes, dateId, false);
                    FormatField(table, changes, clockId, true);
                    CaseTime preview = Preview(current, table, changes);
                    GUILayout.Space(12);
                    GUILayout.Label(preview.Date + "  " + preview.Clock, EditorStyles.boldLabel);
                }
            }
            EditorGUILayout.HelpBox("날짜는 yyyy년 M월 d일 또는 MMM d, yyyy, 시각은 tt h:mm 또는 HH:mm처럼 입력하세요. 대사에서 [date]와 [time]이 해당 언어의 값으로 바뀝니다.", MessageType.Info);
            EditorGUILayout.EndScrollView();
            return selected;
        }

        /// <summary>사건 day의 단계별 시각을 입력받아 초안에 반영하고 언어 tables와 서식 changes에 따른 시각을 비교한다.</summary>
        private void DrawSchedule(CaseDay day, StringTable[] tables, DialogueChanges changes)
        {
            GUILayout.Label(day.Number + "   ·   수사 진행 일시", EditorStyles.boldLabel);
            GUILayout.Label("자정을 넘기면 다음 날짜를 입력하세요. 시계를 유지하려면 앞 단계와 같은 날짜와 시간을 입력하세요.", EditorStyles.miniLabel);
            for (CaseStage stage = CaseStage.FirstReading; stage <= CaseStage.AutopsyReceived; stage++)
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        GUILayout.Label(StageNames[(int)stage], EditorStyles.boldLabel, GUILayout.Width(115));
                        DrawClockFields(day, stage);
                        if (Value(day, stage) < Value(day, stage - 1)) GUILayout.Label("앞 단계보다 이릅니다.");
                        GUILayout.FlexibleSpace();
                    }
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        foreach (StringTable table in tables)
                        {
                            CaseTime preview = Preview(day, table, changes, stage);
                            GUILayout.Label($"{table.LocaleIdentifier.Code.ToUpperInvariant()}   {preview.Date}   {preview.Clock}", EditorStyles.miniLabel);
                        }
                    }
                }
            }
        }

        /// <summary>숫자 value와 단위 label을 표시하고 입력을 마치면 min과 max 사이의 값으로 제한해 반환한다.</summary>
        private static int Part(int value, string label, int min, int max)
        {
            int next = EditorGUILayout.IntField(value, GUILayout.Width(max > 100 ? 54 : 34));
            GUILayout.Label(label, GUILayout.Width(17));
            return Mathf.Clamp(next, min, max);
        }

        /// <summary>언어 table의 날짜 또는 시각 서식 id를 편집하고 변경값을 changes에 기록한다.</summary>
        private static void FormatField(StringTable table, DialogueChanges changes, long id, bool clock)
        {
            string text = changes.Text(table, id);
            GUILayout.Label(clock ? "시각" : "날짜", GUILayout.Width(32));
            string next = EditorGUILayout.TextField(text, GUILayout.Width(135));
            if (next != text) changes.Set(table, id, next);
            using (new EditorGUI.DisabledScope(!changes.Changed(id, table)))
                if (GUILayout.Button("복원", EditorStyles.miniButton, GUILayout.Width(40))) changes.Revert(table, id);
            GUILayout.Label(CaseTime.IsValid(next, clock) ? "" : "오류", GUILayout.Width(32));
        }
    }
}
