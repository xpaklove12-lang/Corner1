using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>받은 눈 사진을 일차별로 나누고 선택 위치와 사진별 조사 이력을 표시한다.</summary>
    [Serializable]
    internal sealed class PhotoAnalysisList
    {
        [Serializable]
        private sealed class Item
        {
            [SerializeField] private Button _button;
            [SerializeField] private RawImage _thumbnail;
            [SerializeField] private TMP_Text _label;
            [SerializeField] private TMP_Text _eye;
            [SerializeField] private Image _mark;
            private int _index;

            /// <summary>선택 시 현재 칸의 사진 번호를 select에 전달한다.</summary>
            internal void Bind(Action<int> select) => _button.onClick.AddListener(() => select(_index));

            /// <summary>사진 index의 그림과 조사 상태를 표시하고 선택한 칸을 강조한다.</summary>
            internal void Show(int index, CaseDay.Shot shot, string name, string state, bool found, bool selected, Sprite dot, Sprite check)
            {
                _index = index;
                _button.gameObject.SetActive(true);
                shot.Print(_thumbnail);
                _button.image.color = selected ? new Color32(16, 57, 126, 255) : new Color32(254, 253, 248, 255);
                _label.color = new Color32(68, 78, 93, 255);
                if (found) state = $"<color=#187441>{state}</color>";
                _eye.gameObject.SetActive(name.Length > 0);
                _eye.text = $"<mark=#10397EFF> {name} </mark>";
                _label.text = state.Length == 0 ? "" : $"<space=18>{state}";
                _mark.gameObject.SetActive(state.Length > 0);
                _mark.sprite = found ? check : dot;
                _mark.color = found ? Color.white : new Color32(132, 142, 154, 255);
            }

            /// <summary>받지 않은 사진의 칸을 숨긴다.</summary>
            internal void Hide() => _button.gameObject.SetActive(false);

            /// <summary>스크롤 목록 안의 버튼 위치를 반환한다.</summary>
            internal RectTransform Rect => (RectTransform)_button.transform;
        }

        [Serializable]
        private sealed class Group
        {
            [SerializeField] private RectTransform _root;
            [SerializeField] private TMP_Text _title;
            [SerializeField] private Item[] _items;

            internal Item[] Items => _items;
            internal RectTransform Rect => _root;

            /// <summary>받은 사진 수 count만큼 칸을 보이고 첫 줄에만 일차 title을 적는다.</summary>
            internal void Show(int count, string title)
            {
                _root.gameObject.SetActive(count > 0);
                _title.text = title;
                for (int i = count; i < _items.Length; i++) _items[i].Hide();
                _title.gameObject.SetActive(title.Length > 0);
                float height = _items[0].Rect.offsetMax.y + (title.Length > 0 ? _title.rectTransform.rect.height : 0f);
                _root.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            }
        }

        [Header("일차별 사진")]
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private Group[] _groups;
        [SerializeField] private Sprite _dot;
        [SerializeField] private Sprite _check;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private LocalizedString _textTitle;
        [SerializeField] private LocalizedString _textDay;
        [SerializeField] private LocalizedString _textEye;
        [SerializeField] private LocalizedString _textChecked;
        [SerializeField] private LocalizedString _textFound;
        private readonly List<int> _visible = new List<int>();
        private readonly List<Group> _rows = new List<Group>();

        internal int Count => _visible.Count;

        /// <summary>각 사진을 누르면 select가 해당 사진 번호를 받게 한다.</summary>
        internal void Bind(Action<int> select)
        {
            foreach (Group group in _groups)
                foreach (Item item in group.Items) item.Bind(select);
        }

        /// <summary>현재 사진 index에서 step만큼 움직여 받은 사진 안에서 순환한 번호를 반환한다.</summary>
        internal int Move(int index, int step)
        {
            int current = _visible.IndexOf(index);
            if (current < 0) return _visible[step < 0 ? Count - 1 : 0];
            return _visible[(current + step + Count) % Count];
        }

        /// <summary>사진 목록 photos에서 받은 사진을 모으고 reader의 단서와 selected 선택 표시를 갱신한다.</summary>
        internal void Refresh(IReadOnlyList<EyePhotoCatalog.Entry> photos, EvidenceReader reader, int selected)
        {
            _visible.Clear();
            _title.text = _textTitle.GetLocalizedString();
            _rows.Clear();
            int day = 0;
            int row = -1;
            int column = 0;
            string title = "";
            for (int photo = 0; photo < photos.Count; photo++)
            {
                EyePhotoCatalog.Entry entry = photos[photo];
                if (!reader.HasReceived(entry)) continue;
                if (row < 0 || entry.DayNumber != day || column == _groups[row].Items.Length)
                {
                    if (row >= 0) _groups[row].Show(column, title);
                    title = entry.DayNumber == day ? "" : string.Format(_textDay.GetLocalizedString(), entry.DayNumber);
                    day = entry.DayNumber;
                    row++;
                    column = 0;
                }
                Group group = _groups[row];
                _visible.Add(photo);
                _rows.Add(group);
                bool found = entry.Shot == entry.Day.CrowShot && reader.HasClue(entry.Day);
                string state = found ? _textFound.GetLocalizedString() : CaseCalendar.WasChecked(entry.Day, entry.Number) ? _textChecked.GetLocalizedString() : "";
                string name = entry.MultipleEyes ? string.Format(_textEye.GetLocalizedString(), entry.Eye) : "";
                group.Items[column++].Show(photo, entry.Shot, name, state, found, photo == selected, _dot, _check);
            }
            if (row >= 0) _groups[row].Show(column, title);
            for (int i = row + 1; i < _groups.Length; i++) _groups[i].Show(0, "");
        }

        /// <summary>처음 열었을 때 마지막으로 받은 눈이 보이도록 목록을 내린다.</summary>
        internal void ShowLatest()
        {
            Canvas.ForceUpdateCanvases();
            _scroll.verticalNormalizedPosition = 0f;
        }

        /// <summary>앞뒤로 넘긴 사진 index가 목록 밖이면 해당 줄이 보일 만큼만 스크롤한다.</summary>
        internal void Reveal(int index)
        {
            Canvas.ForceUpdateCanvases();
            RectTransform item = _rows[_visible.IndexOf(index)].Rect;
            RectTransform viewport = _scroll.viewport;
            Bounds bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(viewport, item);
            float shift = Mathf.Max(0, viewport.rect.yMin - bounds.min.y) + Mathf.Min(0, viewport.rect.yMax - bounds.max.y);
            _scroll.StopMovement();
            _scroll.content.anchoredPosition += Vector2.up * shift;
        }
    }
}
