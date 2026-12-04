using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>기록 목록을 그리는 데 쓰는 UI와 배치 값 묶음. HologramUI의 Inspector 값을 담아 넘긴다.</summary>
    public struct HologramRecordLayout
    {
        public RectTransform ListContent;
        public Vector2 ListContentBase;
        public HologramRecordBlock[] Blocks;
        public GameObject EmptyText;
        public GameObject FadeTop;
        public GameObject ScrollTrack;
        public RectTransform ScrollHandle;
        public float ListTop;
        public Vector2 ListView;
        public float WheelStep;
        public float TitleToBody;
        public float LinePitch;
        public float LineInk;
        public float BlockGap;
        public Color BlockTitleColor;
        public Color BlockBodyColor;
        public Color BlockStatusColor;
        public Color BlockTitleDim;
        public Color BlockBodyDim;
        public Color BlockStatusDim;
        public RectTransform EditBox;
        public Text EditTitle;
        public RectTransform EditMaterialRow;
        public Text EditMaterial;
        public RectTransform EditBodyRow;
        public Text EditBody;
        public RectTransform Cursor;
        public Text CharCount;
        public float EditPadding;
        public float EditBottom;
        public float EditMinHeight;
        public float EditBaseHeight;
        public float CursorGap;
        public int CharLimit;
    }

    /// <summary>
    /// 상담 기록 목록과 쓰는 칸을 그린다. 다 쓴 칸을 쌓고, 넘치면 목록을 올리며, 휠로 올려 본 양을 기억한다.
    /// </summary>
    public class HologramRecordBoard
    {
        // 구슬 제목 앞에 붙이는 글.
        private const string CLUE_MARK = "· ";

        private readonly RectTransform _listContent;
        private readonly Vector2 _listContentBase;
        private readonly HologramRecordBlock[] _blocks;
        private readonly GameObject _emptyText;
        private readonly GameObject _fadeTop;
        private readonly GameObject _scrollTrack;
        private readonly RectTransform _scrollHandle;
        private readonly float _listTop;
        private readonly Vector2 _listView;
        private readonly float _wheelStep;
        private readonly float _titleToBody;
        private readonly float _linePitch;
        private readonly float _lineInk;
        private readonly float _blockGap;
        private readonly Color _blockTitleColor;
        private readonly Color _blockBodyColor;
        private readonly Color _blockStatusColor;
        private readonly Color _blockTitleDim;
        private readonly Color _blockBodyDim;
        private readonly Color _blockStatusDim;
        private readonly RectTransform _editBox;
        private readonly Text _editTitle;
        private readonly RectTransform _editMaterialRow;
        private readonly Text _editMaterial;
        private readonly RectTransform _editBodyRow;
        private readonly Text _editBody;
        private readonly RectTransform _cursor;
        private readonly Text _charCount;
        private readonly float _editPadding;
        private readonly float _editBottom;
        private readonly float _editMinHeight;
        private readonly float _editBaseHeight;
        private readonly float _cursorGap;
        private readonly int _charLimit;
        private readonly List<string> _clues = new List<string>();
        private readonly TextGenerator _measure = new TextGenerator();

        private float _viewScroll;

        /// <summary>
        /// 기록 목록의 UI와 배치 값을 받아 만든다.
        /// layout을 사용하며, 같은 값을 필드에 담는다.
        /// </summary>
        public HologramRecordBoard(HologramRecordLayout layout)
        {
            _listContent = layout.ListContent;
            _listContentBase = layout.ListContentBase;
            _blocks = layout.Blocks;
            _emptyText = layout.EmptyText;
            _fadeTop = layout.FadeTop;
            _scrollTrack = layout.ScrollTrack;
            _scrollHandle = layout.ScrollHandle;
            _listTop = layout.ListTop;
            _listView = layout.ListView;
            _wheelStep = layout.WheelStep;
            _titleToBody = layout.TitleToBody;
            _linePitch = layout.LinePitch;
            _lineInk = layout.LineInk;
            _blockGap = layout.BlockGap;
            _blockTitleColor = layout.BlockTitleColor;
            _blockBodyColor = layout.BlockBodyColor;
            _blockStatusColor = layout.BlockStatusColor;
            _blockTitleDim = layout.BlockTitleDim;
            _blockBodyDim = layout.BlockBodyDim;
            _blockStatusDim = layout.BlockStatusDim;
            _editBox = layout.EditBox;
            _editTitle = layout.EditTitle;
            _editMaterialRow = layout.EditMaterialRow;
            _editMaterial = layout.EditMaterial;
            _editBodyRow = layout.EditBodyRow;
            _editBody = layout.EditBody;
            _cursor = layout.Cursor;
            _charCount = layout.CharCount;
            _editPadding = layout.EditPadding;
            _editBottom = layout.EditBottom;
            _editMinHeight = layout.EditMinHeight;
            _editBaseHeight = layout.EditBaseHeight;
            _cursorGap = layout.CursorGap;
            _charLimit = layout.CharLimit;
        }

        /// <summary>
        /// 올려 본 양을 맨 아래로 되돌린다.
        /// 입력값은 없으며, _viewScroll을 바꾼다.
        /// </summary>
        public void ResetScroll() => _viewScroll = 0f;

        /// <summary>
        /// 휠 입력 방향으로 한 칸 올리거나 내린다. 끝 값은 목록을 그릴 때 내용 높이로 막는다.
        /// wheel과 _wheelStep을 사용하며, _viewScroll을 바꾼다.
        /// </summary>
        public void Scroll(float wheel)
        {
            if (wheel != 0f) _viewScroll = Mathf.Max(0f, _viewScroll + Mathf.Sign(wheel) * _wheelStep);
        }

        /// <summary>
        /// 상담 칸 하나에서 생긴 구슬 제목을 생긴 순서대로 모은다.
        /// profile, slot, Flags, HologramRecords의 구슬 순서를 사용하며, _clues를 "· 제목" 글로 채운다.
        /// </summary>
        private void CollectClues(HologramProfile profile, int slot)
        {
            _clues.Clear();
            string[] ids = profile.SlotClues(slot);
            var on = new List<string>();
            foreach (string id in ids)
                if (Flags.IsOn(id)) on.Add(id);
            // 켜진 것을 본 순서대로 놓고, 같은 순간에 켜진 것은 적어 둔 목록 순서를 따른다.
            on.Sort((a, b) =>
            {
                int byRank = HologramRecords.ClueRank(a).CompareTo(HologramRecords.ClueRank(b));
                return byRank != 0 ? byRank : Array.IndexOf(ids, a).CompareTo(Array.IndexOf(ids, b));
            });
            foreach (string id in on) _clues.Add(CLUE_MARK + (Flags.TitleOf(id) ?? id));
        }

        /// <summary>
        /// 기록 목록을 그린다. 다 쓴 칸을 위에서부터 쌓고, 쓰는 동안이면 그 아래에 쓰는 칸을, 아니면 구슬이 생긴 진행 중인 칸을 놓는다. 넘치면 맨 아래 칸이 보이게 목록을 올리고, 휠로 올려 본 양만큼 덜 올린다.
        /// p, done(다 쓴 칸 수), writing, zoomed(확대 중인지), _viewScroll을 사용하며, 상담 칸, 쓰는 칸, 빈 기록 안내, 스크롤 표시와 _viewScroll의 범위를 바꾼다.
        /// </summary>
        public void Draw(HologramProfile p, int done, bool writing, bool zoomed)
        {
            float y = _listTop;
            float lastBottom = _listTop;
            int used = 0;
            for (int i = 0; i < done && used < _blocks.Length; i++)
            {
                HologramRecordBlock block = _blocks[used++];
                lastBottom = PlaceBlock(block, y, i, Strings.Get("holo.slot_done"), p.SlotText(i), writing);
                y = lastBottom + _blockGap;
            }

            CollectClues(p, done);
            // 내용 아래 끝은 마지막 칸 글의 아래 끝이다. 다음 칸 앞 간격은 넣지 않는다.
            float contentBottom = lastBottom;
            if (writing)
            {
                float top = done > 0 ? y - _editPadding : _listTop;
                float height = DrawEditBox(p, done, top);
                contentBottom = top + height;
            }
            else if (_clues.Count > 0 && used < _blocks.Length)
            {
                HologramRecordBlock block = _blocks[used++];
                contentBottom = PlaceBlock(block, y, done, Strings.Get("holo.in_progress"), string.Join("\n", _clues), false);
            }
            // 구분선은 뒤에 상담 칸이 이어질 때만 보인다. 쓰는 칸 위는 칸 면이 경계가 된다.
            for (int i = 0; i < used; i++) HologramView.SetActive(_blocks[i].Divider.gameObject, i < used - 1);
            HologramView.SetActive(_editBox.gameObject, writing);
            HologramView.SetActive(_emptyText, !writing && used == 0);
            for (int i = used; i < _blocks.Length; i++) HologramView.SetActive(_blocks[i].Root.gameObject, false);

            // 넘치면 맨 아래(최근 칸)를 기본으로 보인다. 쓰는 동안은 늘 맨 아래이고, 확대해 볼 때만 휠로 올려 본다.
            float maxScroll = Mathf.Max(0f, contentBottom - (writing ? _editBottom : _listView.y));
            if (writing || !zoomed) _viewScroll = 0f;
            _viewScroll = Mathf.Min(_viewScroll, maxScroll);
            float scroll = maxScroll - _viewScroll;
            _listContent.anchoredPosition = _listContentBase + new Vector2(0f, scroll);
            HologramView.SetActive(_fadeTop, scroll > 0f);
            HologramView.SetActive(_scrollTrack, maxScroll > 0f);
            if (maxScroll > 0f)
            {
                // 손잡이 길이는 보이는 높이와 내용 높이의 비로, 자리는 올려 본 양의 비로 정한다.
                float view = _listView.y - _listView.x;
                float handle = Mathf.Round(view * view / (view + maxScroll));
                float handleTop = Mathf.Round((view - handle) * scroll / maxScroll);
                _scrollHandle.sizeDelta = new Vector2(_scrollHandle.sizeDelta.x, handle);
                _scrollHandle.anchoredPosition = new Vector2(_scrollHandle.anchoredPosition.x, -handleTop);
            }
        }

        /// <summary>
        /// 상담 칸 하나를 머리말 잉크 위 끝 y에 놓고 글을 채운다.
        /// block, inkTop, slot(몇 번째 상담, 0부터), status, body, dim(쓰는 동안 흐리게)을 사용하며, 칸의 자리, 글, 색을 바꾸고 본문 마지막 줄 잉크 아래 끝 y를 반환한다.
        /// </summary>
        private float PlaceBlock(HologramRecordBlock block, float inkTop, int slot, string status, string body, bool dim)
        {
            HologramView.SetActive(block.Root.gameObject, true);
            block.Root.anchoredPosition = new Vector2(block.Root.anchoredPosition.x, -inkTop);
            block.BodyRow.anchoredPosition = new Vector2(block.BodyRow.anchoredPosition.x, -_titleToBody);
            block.Title.text = Strings.Get("holo.slot_title", ("n", slot + 1));
            block.Status.text = status;
            block.Body.text = body;
            block.Title.color = dim ? _blockTitleDim : _blockTitleColor;
            block.Status.color = dim ? _blockStatusDim : _blockStatusColor;
            block.Body.color = dim ? _blockBodyDim : _blockBodyColor;
            int lines = Mathf.Max(1, LineCount(block.Body, body));
            float bottom = inkTop + _titleToBody + _linePitch * (lines - 1) + _lineInk;
            block.Divider.anchoredPosition = new Vector2(block.Divider.anchoredPosition.x, -(bottom - inkTop + _blockGap * 0.5f));
            return bottom;
        }

        /// <summary>
        /// 쓰는 칸을 top에 놓고 머리말, 흐린 구슬 줄, 써진 글, 깜빡이는 쓰는 자리, 글자 수를 채운다.
        /// p, slot(쓰는 상담 칸), top, _clues, 쓴 글자 수를 사용하며, 쓰는 칸의 자리, 크기, 글을 바꾸고 칸 높이를 반환한다.
        /// </summary>
        private float DrawEditBox(HologramProfile p, int slot, float top)
        {
            string full = HologramRecordText.Full(p);
            int start = HologramRecordText.SlotStart(p, slot);
            int written = Mathf.Clamp(HologramRecords.Written(p) - start, 0, Mathf.Max(0, full.Length - start));
            string typed = full.Substring(start, written).TrimEnd(HologramRecordText.SLOT_BREAK);

            _editTitle.text = Strings.Get("holo.slot_title", ("n", slot + 1));
            _editMaterial.text = string.Join("\n", _clues);
            HologramView.SetActive(_editMaterialRow.gameObject, _clues.Count > 0);
            float firstLine = _editPadding + _titleToBody;
            _editMaterialRow.anchoredPosition = new Vector2(_editMaterialRow.anchoredPosition.x, -firstLine);
            float bodyTop = firstLine + _linePitch * _clues.Count;
            _editBodyRow.anchoredPosition = new Vector2(_editBodyRow.anchoredPosition.x, -bodyTop);
            _editBody.text = typed;

            // 글자 수는 쓰기와 같은 단위로 띄어쓰기와 줄바꿈을 빼고 센다. 키 한 번에 HologramUI의 _charsPerPress만큼 오르고, 요약 끝에서는 남은 글자만큼만 오른다.
            int typedChars = 0;
            foreach (char c in typed)
                if (c != '\n' && c != ' ') typedChars++;
            _charCount.text = Strings.Get("holo.char_count", ("written", typedChars), ("limit", _charLimit));

            Vector2 caret = CaretOf(_editBody, typed, out int typedLines);
            _cursor.anchoredPosition = new Vector2(_editBodyRow.anchoredPosition.x + caret.x, -(bodyTop + caret.y));
            bool blinkOn = Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.5f;
            HologramView.SetActive(_cursor.gameObject, blinkOn);

            float height = slot > 0
                ? Mathf.Max(_editMinHeight, _editBaseHeight + _linePitch * (_clues.Count + typedLines))
                : _editBottom - top;
            _editBox.anchoredPosition = new Vector2(_editBox.anchoredPosition.x, -top);
            _editBox.sizeDelta = new Vector2(_editBox.sizeDelta.x, height);
            return height;
        }

        /// <summary>
        /// 써진 글 끝의 쓰는 자리를 구한다. 글을 그 Text 설정으로 줄을 나눠 보고 마지막 글자 오른쪽에 둔다.
        /// text(글 상자), typed(써진 글), _linePitch, _cursorGap을 사용하며, 첫 줄 잉크 위 끝 기준 자리(오른쪽 +, 아래 +)와 줄 수를 반환한다.
        /// </summary>
        private Vector2 CaretOf(Text text, string typed, out int lines)
        {
            lines = 1;
            if (typed.Length == 0) return Vector2.zero;
            TextGenerationSettings settings = text.GetGenerationSettings(new Vector2(text.rectTransform.rect.width, 0f));
            _measure.Populate(typed, settings);
            IList<UILineInfo> lineInfos = _measure.lines;
            IList<UICharInfo> chars = _measure.characters;
            lines = Mathf.Max(1, lineInfos.Count);
            int last = typed.Length - 1;
            if (typed[last] == '\n') return new Vector2(0f, _linePitch * (lines - 1));
            int line = 0;
            for (int i = 0; i < lineInfos.Count; i++)
                if (lineInfos[i].startCharIdx <= last) line = i;
            float scale = Mathf.Max(0.0001f, settings.scaleFactor);
            float x = last < chars.Count ? (chars[last].cursorPos.x + chars[last].charWidth) / scale : 0f;
            return new Vector2(text.rectTransform.anchoredPosition.x + x + _cursorGap, _linePitch * line);
        }

        /// <summary>
        /// 글이 Text의 폭에서 몇 줄이 되는지 센다.
        /// text(글 상자)와 value를 사용하며, 줄 수를 반환한다.
        /// </summary>
        private int LineCount(Text text, string value)
        {
            if (string.IsNullOrEmpty(value)) return 1;
            _measure.Populate(value, text.GetGenerationSettings(new Vector2(text.rectTransform.rect.width, 0f)));
            return _measure.lineCount;
        }
    }
}
