using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Localization.Tables;

using UnityEditor;

namespace EyeMaze
{
    /// <summary>사건별 일시 초안과 Game 표의 서식을 합쳐 편집기 미리보기를 만든다.</summary>
    [Serializable]
    internal sealed class DialogueCaseTimes
    {
        [Serializable]
        private sealed class Edit
        {
            [SerializeField] private CaseDay _day;
            [SerializeField] private long _original;
            [SerializeField] private long _ticks;

            internal CaseDay Day => _day;
            internal DateTime Original => new DateTime(_original);
            internal DateTime Value => new DateTime(_ticks);

            /// <summary>사건 day의 최초 시각 original과 입력한 value를 보관해 저장 전 변경을 비교한다.</summary>
            internal Edit(CaseDay day, DateTime value, DateTime original)
            {
                _day = day;
                _original = original.Ticks;
                _ticks = value.Ticks;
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

        /// <summary>사건 day의 편집 중인 시각이 있으면 그 값, 없으면 저장 시각을 반환한다.</summary>
        internal DateTime Value(CaseDay day) => _edits.Find(e => e.Day == day)?.Value ?? day.StartTime;

        /// <summary>사건 day의 새 일시 value를 초안에 넣고 저장값으로 돌아왔으면 초안을 제거한다.</summary>
        private void Set(CaseDay day, DateTime value)
        {
            Edit old = _edits.Find(e => e.Day == day);
            _edits.Remove(old);
            if (value != day.StartTime) _edits.Add(new Edit(day, value, old?.Original ?? day.StartTime));
        }

        /// <summary>저장 전 삭제되거나 다른 곳에서 일시가 바뀐 사건이 있으면 오류를 반환한다.</summary>
        internal string Validate()
        {
            foreach (Edit edit in _edits)
            {
                if (!edit.Day) return "편집 중인 사건이 삭제됐습니다. 사건 시간 초안을 되돌려 주세요.";
                if (edit.Day.StartTime != edit.Original)
                    return edit.Day.name + "의 일시가 외부에서 바뀌었습니다. 사건 시간에서 되돌린 후 다시 입력해 주세요.";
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
                asset.ApplyModifiedProperties();
                AssetDatabase.SaveAssetIfDirty(edit.Day);
            }
            Clear();
        }

        /// <summary>사건 에셋을 그대로 두고 모든 일시 초안을 비운다.</summary>
        internal void Clear() => _edits.Clear();

        /// <summary>사건 day와 언어 table에 연결된 두 서식의 초안 changes를 사용해 미리보기 일시를 반환한다.</summary>
        internal CaseTime Preview(CaseDay day, StringTable table, DialogueChanges changes)
        {
            long date = table.SharedData.GetEntryFromReference(day.Date.TableEntryReference).Id;
            long clock = table.SharedData.GetEntryFromReference(day.ClockFormat.TableEntryReference).Id;
            return new CaseTime(Value(day), table.LocaleIdentifier.Code, changes.Text(table, date), changes.Text(table, clock));
        }

        /// <summary>사건 목록 days와 언어 tables로 일시 및 서식 초안을 편집하고 미리보기에 쓸 사건 번호를 반환한다.</summary>
        internal int Draw(CaseDay[] days, int selected, StringTable[] tables, DialogueChanges changes)
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            GUILayout.Space(8);
            GUILayout.Label("사건별 고정 일시", EditorStyles.boldLabel);
            GUILayout.Label("시각은 24시간제로 입력합니다. 플레이 중에는 흐르지 않습니다. 전체 저장으로 사건과 문구를 함께 저장합니다.");
            GUILayout.Space(6);
            for (int i = 0; i < days.Length; i++)
            {
                CaseDay day = days[i];
                using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
                {
                    if (GUILayout.Toggle(i == selected, day.Number + "   ·   " + day.name, EditorStyles.miniButton, GUILayout.Width(205)))
                        selected = i;
                    DateTime value = Value(day);
                    int year = Part(value.Year, "년", 1, 9999);
                    int month = Part(value.Month, "월", 1, 12);
                    int date = Part(value.Day, "일", 1, DateTime.DaysInMonth(year, month));
                    GUILayout.Space(10);
                    int hour = Part(value.Hour, "시", 0, 23);
                    int minute = Part(value.Minute, "분", 0, 59);
                    var next = new DateTime(year, month, date, hour, minute, 0);
                    if (next != value)
                    {
                        Set(day, next);
                        selected = i;
                    }
                    GUILayout.FlexibleSpace();
                    if (next != day.StartTime)
                    {
                        GUILayout.Label(day.StartTime.ToString("yyyy-MM-dd HH:mm") + " 에서 변경", EditorStyles.miniLabel);
                        if (GUILayout.Button("되돌리기", EditorStyles.miniButton)) Set(day, day.StartTime);
                    }
                    if (GUILayout.Button("에셋", EditorStyles.miniButton, GUILayout.Width(42))) EditorGUIUtility.PingObject(day);
                }
            }
            GUILayout.Space(14);
            CaseDay current = days[selected];
            GUILayout.Label(current.Number + "   ·   언어별 미리보기", EditorStyles.boldLabel);
            GUILayout.Label("날짜와 시각 서식은 같은 Game 항목을 쓰는 사건에 함께 적용됩니다.");
            long dateId = tables[0].SharedData.GetEntryFromReference(current.Date.TableEntryReference).Id;
            long clockId = tables[0].SharedData.GetEntryFromReference(current.ClockFormat.TableEntryReference).Id;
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
