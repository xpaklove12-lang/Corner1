using System;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

using static EyeMaze.FoundationExit;

namespace EyeMaze
{
    /// <summary>신원이 확인된 동료의 기억과 현장 기록을 대조해 세 항목을 함께 판정하는 사망 경위서.</summary>
    internal sealed class StairReport
    {
        internal const int BUTTON_COUNT = 8;
        private const int EMPTY = -1;
        private const int FIELD_COUNT = 3;
        private const int HELP = 6;
        private const int SUBMIT = 7;
        private const float EDGE = 18f;
        private const float GAP = 8f;
        private static readonly Color32 _navy = new(16, 57, 126, 255);
        private static readonly int[] _detailLooks = { 1, 2, 2 };
        private static readonly string[] _incidentFields = { "lastAction", "trigger", "death" };
        private static readonly string[] _stairFields = { "isolation", "firstDay", "death" };
        private static readonly string[][] _stairOptions =
        {
            new[] { "seal", "repeat", "return" },
            new[] { "day14", "day25", "day15" },
            new[] { "hunger", "thirst", "injury" }
        };
        private readonly CaseDay _day;
        private readonly string[] _fields;
        private readonly string[][] _options;
        private readonly string[] _answers;
        private readonly CaseDay.Shot[] _photos;
        private readonly TMP_Text _title;
        private readonly TMP_Text _body;
        private readonly Button[] _buttons;
        private readonly TMP_Text[] _labels;
        private readonly FoundationJournalView _view;
        private readonly (Vector2 size, Vector2 position, Color face, Color ink)[] _original;
        private readonly Vector2 _bodyMin;
        private readonly Vector2 _bodyMax;
        private readonly string[] _chosen = new string[FIELD_COUNT];
        private int _photo;
        private int _editing = EMPTY;
        private int _conflict = EMPTY;
        private bool _help;

        internal bool Complete { get; private set; }

        /// <summary>day의 사진을 기록 창 title, body와 view에 연결하고 buttons와 labels의 원래 배치를 보관한다.</summary>
        internal StairReport(CaseDay day, TMP_Text title, TMP_Text body, Button[] buttons, TMP_Text[] labels, FoundationJournalView view)
        {
            _day = day;
            _photos = day.Frames[0].Photos;
            _fields = day.Number == "F-04" ? _stairFields : _incidentFields;
            _options = day.Number == "F-04" ? _stairOptions : new[]
            {
                new[] { day.Number + "ActionA", day.Number + "ActionB", day.Number + "ActionC" },
                new[] { day.Number + "TriggerA", day.Number + "TriggerB", day.Number + "TriggerC" },
                new[] { "arrest", "drowning", "compression" }
            };
            _answers = day.Number switch
            {
                "F-01" => new[] { "F-01ActionB", "F-01TriggerC", "arrest" },
                "F-02" => new[] { "F-02ActionC", "F-02TriggerA", "drowning" },
                "F-03" => new[] { "F-03ActionA", "F-03TriggerB", "compression" },
                _ => new[] { "repeat", "day15", "hunger" }
            };
            _title = title;
            _body = body;
            _buttons = buttons;
            _labels = labels;
            _view = view;
            _bodyMin = body.rectTransform.offsetMin;
            _bodyMax = body.rectTransform.offsetMax;
            _original = new (Vector2, Vector2, Color, Color)[BUTTON_COUNT];
            for (int i = 0; i < BUTTON_COUNT; i++)
            {
                RectTransform rect = (RectTransform)buttons[i].transform;
                _original[i] = (rect.sizeDelta, rect.anchoredPosition, buttons[i].targetGraphic.color, labels[i].color);
            }
        }

        /// <summary>누른 단추 slot에 따라 증거 사진을 넘기거나 경위서 항목을 수정하고 제출할 때만 세 답을 대조한다.</summary>
        internal void Pick(int slot)
        {
            if (slot < FIELD_COUNT)
            {
                _photo = slot;
                GameSound.Play(SoundCue.PhotoTurn);
                return;
            }
            if (slot == HELP)
            {
                if (_editing != EMPTY) _editing = EMPTY;
                else _help = !_help;
                return;
            }
            if (slot == SUBMIT)
            {
                for (int i = 0; i < FIELD_COUNT; i++)
                {
                    if (_chosen[i] == _answers[i]) continue;
                    _conflict = _photo = i;
                    _help = false;
                    GameSound.Play(SoundCue.LookupFail);
                    return;
                }
                Complete = true;
                GameSound.Play(SoundCue.LookupDone);
                return;
            }

            int index = slot - FIELD_COUNT;
            if (_editing == EMPTY)
            {
                _editing = index;
                _help = false;
            }
            else
            {
                _chosen[_editing] = _options[_editing][index];
                if (_conflict == _editing) _conflict = EMPTY;
                _editing = EMPTY;
            }
            GameSound.Play(SoundCue.DeskClick);
        }

        /// <summary>현재 사진과 조사 기록, 세 항목의 작성 상태를 용지 너비와 높이에 맞춰 표시한다.</summary>
        internal void Draw()
        {
            _title.text = _day.Number == "F-04" ? Text("reportTitle")
                : Text("incidentReport") + "    /    " + _day.Identity.SiteName.GetLocalizedString();
            RectTransform paper = (RectTransform)_body.rectTransform.parent;
            RectTransform window = (RectTransform)_buttons[0].transform.parent;
            float width = paper.rect.width - EDGE * 2f;
            float height = paper.rect.height - EDGE * 2f;
            float photoWidth = Mathf.Min(width * .48f, (height - 312f) * 16f / 9f);
            float photoHeight = photoWidth * 9f / 16f;
            CaseDay.Shot shot = _photos[_photo];
            int look = _detailLooks[_photo];
            _view.ShowEvidence(shot, _help && look < shot.Looks.Length ? shot.Looks[look] : null, photoWidth, photoHeight);
            _body.rectTransform.offsetMin = new Vector2(EDGE + photoWidth + 20f, paper.rect.height - EDGE - photoHeight - 62f);
            _body.rectTransform.offsetMax = new Vector2(-EDGE, -EDGE);
            int count = Array.FindAll(_chosen, value => value != null).Length;
            _body.text = Detail(count);

            Vector3 corner = window.InverseTransformPoint(paper.TransformPoint(paper.rect.xMin + EDGE, paper.rect.yMax - EDGE, 0f));
            float left = corner.x - window.rect.xMin;
            float top = window.rect.yMax - corner.y;
            float tabWidth = (photoWidth - 2f * GAP) / 3f;
            float tabTop = top + photoHeight + GAP;
            float rowTop = tabTop + 76f;
            float bottom = top + height - 53f;
            float rowHeight = (bottom - rowTop - 4f * GAP) / 3f;
            for (int i = 0; i < FIELD_COUNT; i++)
            {
                ButtonAt(i, left + i * (tabWidth + GAP), tabTop, tabWidth, 47f,
                    Text((_day.Number == "F-04" ? "evidence" : "memoryTab") + i), _photo == i);
                bool editing = _editing != EMPTY;
                string value = editing ? _options[_editing][i] : _chosen[i];
                string field = editing ? Text("hypothesisLabel") + "  " + (char)('A' + i) : Text(_fields[i]);
                string answer = Text(value ?? "chooseRecord");
                if (!editing)
                {
                    string color = _conflict == i ? "#A12C20" : value == null ? "#596676" : "#10397E";
                    answer = $"<color={color}>{answer}</color>";
                }
                string label = $"<pos=6%>{field}<pos=31%>{answer}";
                ButtonAt(i + FIELD_COUNT, left, rowTop + i * (rowHeight + GAP), width, rowHeight,
                    label, editing && value == _chosen[_editing]);
            }
            ButtonAt(HELP, left, bottom, width * .32f, 53f,
                Text(_editing != EMPTY ? "cancelField" : _help ? "hideClue" : "compareClue"), _help);
            bool ready = count == FIELD_COUNT && _editing == EMPTY;
            ButtonAt(SUBMIT, left + width * .32f + GAP, bottom, width * .68f - GAP, 53f,
                Text("submitReport") + $"    {count} / 3", ready, ready);
        }

        /// <summary>작성 수 count와 열어 둔 자료에 맞춰 근거, 수정 안내 또는 모순을 현재 언어로 반환한다.</summary>
        private string Detail(int count)
        {
            bool stairs = _day.Number == "F-04";
            CaseDay.Shot shot = _photos[_photo];
            string subject = stairs ? Text("reportSubject") : _day.Identity.NameOf(_day.Identity.OwnerIndex);
            string header = $"<color=#10397E><b>{_day.Number}   /   {subject}</b></color>";
            string caption = stairs ? Text("recordTitle" + _photo) : shot.ReportTitle.GetLocalizedString();
            string title = $"<size=24><b>{caption}</b></size>";
            string note = stairs ? Text((_help ? "clue" : "record") + _photo)
                : _help ? Text(_day.Number + "Evidence" + _photo) : shot.ReportBody.GetLocalizedString();
            string feedback = _editing != EMPTY ? string.Format(Text("editingField"), Text(_fields[_editing]))
                : _conflict != EMPTY ? "<color=#A12C20>" + Text((stairs ? "conflict" : "reviewConflict") + _conflict) + "</color>"
                : Text(count == FIELD_COUNT ? "readyReport" : "reportHelp");
            return header + "\n" + title + "\n" + note + "\n\n<b>" + feedback + "</b>";
        }

        /// <summary>단추 index를 지정한 위치와 크기에 맞추고 label과 선택 상태 active, 입력 가능 여부 enabled를 적용한다.</summary>
        private void ButtonAt(int index, float x, float y, float width, float height, string label, bool active, bool enabled = true)
        {
            Button button = _buttons[index];
            RectTransform rect = (RectTransform)button.transform;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            Rect parent = ((RectTransform)rect.parent).rect;
            rect.localPosition = new Vector3(parent.xMin + x + width * rect.pivot.x, parent.yMax - y - height * (1f - rect.pivot.y), 0f);
            button.targetGraphic.color = active ? _navy : _original[index].face;
            button.interactable = enabled;
            _labels[index].color = !enabled ? new Color32(99, 107, 116, 255) : active ? Color.white : _original[index].ink;
            _labels[index].text = $"[{index + 1}]   {label}";
            button.gameObject.SetActive(true);
        }

        /// <summary>경위서 전용 배치를 지우고 다음 기록이 사용할 본문과 단추의 크기, 색, 위치를 복원한다.</summary>
        internal void Close()
        {
            _view.Clear();
            _body.rectTransform.offsetMin = _bodyMin;
            _body.rectTransform.offsetMax = _bodyMax;
            for (int i = 0; i < BUTTON_COUNT; i++)
            {
                Button button = _buttons[i];
                button.gameObject.SetActive(false);
                button.interactable = true;
                button.targetGraphic.color = _original[i].face;
                _labels[i].color = _original[i].ink;
                RectTransform rect = (RectTransform)button.transform;
                rect.sizeDelta = _original[i].size;
                rect.anchoredPosition = _original[i].position;
            }
        }
    }
}
