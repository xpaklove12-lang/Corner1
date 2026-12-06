using System;
using System.Collections.Generic;
using System.Text;

using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>기록 목록을 그리는 데 쓰는 UI와 배치 값 묶음. MonitorUI의 Inspector 값을 담아 넘긴다.</summary>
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
        // 쓰는 칸 상태 글과 줄 넘김 쓰는 자리 미끄러짐 시간 추가
        public Text EditStatus;
        public RectTransform EditMaterialRow;
        public Text EditMaterial;
        public RectTransform EditBodyRow;
        public Text EditBody;
        public RectTransform Cursor;
        // 엔터를 기다리는 동안 쓰는 자리 대신 보이는 엔터 표시 추가
        public RectTransform ReturnMark;
        public RectTransform ReturnFoot;
        public float ReturnGap;
        public Text CharCount;
        public float EditPadding;
        public float EditBottom;
        public float EditMinHeight;
        public float EditBaseHeight;
        public float CursorGap;
        public int CharLimit;
        public float LineSlideSeconds;
    }

    /// <summary>
    /// 상담 기록 목록과 쓰는 칸을 그린다. 다 쓴 칸을 쌓고, 넘치면 목록을 올리며, 휠로 올려 본 양을 기억한다.
    /// </summary>
    public class HologramRecordBoard
    {
        // 구슬 제목 앞에 붙이는 글.
        private const string CLUE_MARK = "· ";

        private static readonly LocalizedString SlotDoneText = new LocalizedString(LocText.UI, "holo.slot_done");
        private static readonly LocalizedString InProgressText = new LocalizedString(LocText.UI, "holo.in_progress");
        // 칸 제목. {n}은 칸 번호
        private static readonly LocalizedString SlotTitleText = new LocalizedString(LocText.UI, "holo.slot_title");
        // 글자 수. {written}은 쓴 글자 수, {limit}은 한도
        private static readonly LocalizedString CharCountText = new LocalizedString(LocText.UI, "holo.char_count");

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
        private readonly Text _editStatus;
        private readonly RectTransform _editMaterialRow;
        private readonly Text _editMaterial;
        private readonly RectTransform _editBodyRow;
        private readonly Text _editBody;
        private readonly RectTransform _cursor;
        private readonly RectTransform _returnMark;
        private readonly RectTransform _returnFoot;
        private readonly float _returnGap;
        private readonly Text _charCount;
        private readonly float _editPadding;
        private readonly float _editBottom;
        private readonly float _editMinHeight;
        private readonly float _editBaseHeight;
        private readonly float _cursorGap;
        private readonly int _charLimit;
        private readonly float _lineSlideSeconds;
        private readonly List<string> _clues = new List<string>();
        private readonly TextGenerator _measure = new TextGenerator();
        private readonly StringBuilder _wrapped = new StringBuilder();
        // 낱말 단위 줄 나눔 자리를 매 프레임 다시 재지 않게 글 상자마다 담아 두는 칸 추가
        private readonly Dictionary<Text, WordBreaks> _breakCache = new Dictionary<Text, WordBreaks>();

        private float _viewScroll;
        // 줄이 바뀔 때 쓰는 자리를 미끄러뜨리려고 보이는 자리와 미끄러짐 상태를 둔다.
        private bool _caretPlaced;
        private int _caretLine;
        private Vector2 _caretShown;
        private Vector2 _slideFrom;
        private float _slideTime = -1f;
        private float _blinkClock;
        private int _typedLength = -1;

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
            _editStatus = layout.EditStatus;
            _editMaterialRow = layout.EditMaterialRow;
            _editMaterial = layout.EditMaterial;
            _editBodyRow = layout.EditBodyRow;
            _editBody = layout.EditBody;
            _cursor = layout.Cursor;
            _returnMark = layout.ReturnMark;
            _returnFoot = layout.ReturnFoot;
            _returnGap = layout.ReturnGap;
            _charCount = layout.CharCount;
            _editPadding = layout.EditPadding;
            _editBottom = layout.EditBottom;
            _editMinHeight = layout.EditMinHeight;
            _editBaseHeight = layout.EditBaseHeight;
            _cursorGap = layout.CursorGap;
            _charLimit = layout.CharLimit;
            _lineSlideSeconds = layout.LineSlideSeconds;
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
        /// p, done(다 쓴 칸 수), writing, zoomed(확대 중인지), editStatus(쓰는 칸 상태 글), awaitingReturn(엔터를 기다리는지), saving(저장 중인지), dt(지난 프레임부터 흐른 시간), _viewScroll을 사용하며, 상담 칸, 쓰는 칸, 빈 기록 안내, 스크롤 표시와 _viewScroll의 범위를 바꾼다.
        /// </summary>
        public void Draw(HologramProfile p, int done, bool writing, bool zoomed, string editStatus, bool awaitingReturn, bool saving, float dt)
        {
            // 쓰는 칸이 다시 열리면 쓰는 자리를 미끄러짐 없이 놓도록 지운다.
            if (!writing) _caretPlaced = false;
            // 깜빡임과 미끄러짐은 모니터 화면이 넘겨준 시간으로 센다.
            _blinkClock += dt;
            float y = _listTop;
            float lastBottom = _listTop;
            int used = 0;
            for (int i = 0; i < done && used < _blocks.Length; i++)
            {
                HologramRecordBlock block = _blocks[used++];
                lastBottom = PlaceBlock(block, y, i, LocText.Get(SlotDoneText), p.SlotText(i), writing);
                y = lastBottom + _blockGap;
            }

            CollectClues(p, done);
            // 내용 아래 끝은 마지막 칸 글의 아래 끝이다. 다음 칸 앞 간격은 넣지 않는다.
            float contentBottom = lastBottom;
            if (writing)
            {
                float top = done > 0 ? y - _editPadding : _listTop;
                float height = DrawEditBox(p, done, top, editStatus, awaitingReturn, saving, dt);
                contentBottom = top + height;
            }
            else if (_clues.Count > 0 && used < _blocks.Length)
            {
                HologramRecordBlock block = _blocks[used++];
                contentBottom = PlaceBlock(block, y, done, LocText.Get(InProgressText), string.Join("\n", _clues), false);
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
            block.Title.text = LocText.Get(SlotTitleText, ("n", slot + 1));
            block.Status.text = status;
            // 쓴 뒤의 칸 글도 쓰는 동안과 같은 자리에서 낱말 단위로 줄을 나누도록 추가
            body = WrapLikeWhole(block.Body, body, body.Length);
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
        /// 쓰는 칸을 top에 놓고 머리말, 상태 글, 흐린 구슬 줄, 써진 글, 깜빡이는 쓰는 자리, 글자 수를 채운다.
        /// p, slot(쓰는 상담 칸), top, status(상태 글), awaitingReturn(엔터를 기다리는지), saving(저장 중인지), dt(흐른 시간), _clues, 쓴 글자 수를 사용하며, 쓰는 칸의 자리, 크기, 글을 바꾸고 칸 높이를 반환한다.
        /// </summary>
        private float DrawEditBox(HologramProfile p, int slot, float top, string status, bool awaitingReturn, bool saving, float dt)
        {
            string full = HologramRecordText.Full(p);
            int start = HologramRecordText.SlotStart(p, slot);
            int written = Mathf.Clamp(HologramRecords.Written(p) - start, 0, Mathf.Max(0, full.Length - start));
            string typed = full.Substring(start, written).TrimEnd(HologramRecordText.SLOT_BREAK);

            _editTitle.text = LocText.Get(SlotTitleText, ("n", slot + 1));
            if (_editStatus.text != status) _editStatus.text = status;
            _editMaterial.text = string.Join("\n", _clues);
            HologramView.SetActive(_editMaterialRow.gameObject, _clues.Count > 0);
            float firstLine = _editPadding + _titleToBody;
            _editMaterialRow.anchoredPosition = new Vector2(_editMaterialRow.anchoredPosition.x, -firstLine);
            float bodyTop = firstLine + _linePitch * _clues.Count;
            _editBodyRow.anchoredPosition = new Vector2(_editBodyRow.anchoredPosition.x, -bodyTop);
            // 쓰는 도중 낱말이 아랫줄로 튀지 않게 칸 전체 글과 같은 자리에서 줄을 나눠 보인다.
            string shown = WrapLikeWhole(_editBody, p.SlotText(slot), typed.Length);
            _editBody.text = shown;
            // 누를 때마다 깜빡임을 처음부터 다시 세어, 누른 직후에는 쓰는 자리가 켜져 있게 한다.
            if (typed.Length != _typedLength)
            {
                _typedLength = typed.Length;
                _blinkClock = 0f;
            }

            // 글자 수는 쓰기와 같은 단위로 띄어쓰기와 줄바꿈을 빼고 센다. 키 한 번에 MonitorUI의 _charsPerPress만큼 오르고, 요약 끝에서는 남은 글자만큼만 오른다.
            int typedChars = 0;
            foreach (char c in typed)
                if (c != '\n' && c != ' ') typedChars++;
            _charCount.text = LocText.Get(CharCountText, ("written", typedChars), ("limit", _charLimit));

            Vector2 caret = CaretOf(_editBody, shown, out int typedLines);
            Vector2 target = new Vector2(_editBodyRow.anchoredPosition.x + caret.x, -(bodyTop + caret.y));
            bool sliding = PlaceCaret(target, Mathf.RoundToInt(caret.y / Mathf.Max(1f, _linePitch)), dt);
            // 줄을 넘겨 미끄러지는 동안은 쓰는 자리가 보이게 둔다.
            // 저장 중에는 엔터를 이미 눌렀으므로 쓰는 자리도 엔터 표시도 숨긴다.
            bool blinkOn = !saving && (sliding || Mathf.Repeat(_blinkClock, 0.8f) < 0.5f);
            // 엔터를 기다리는 동안은 쓰는 자리 대신 좌우가 뒤집힌 ㄴ 모양 표시가 여백과 받침 폭만큼 비켜 서서 같은 박자로 깜빡인다.
            // 표시는 글자보다 작으므로 바닥을 쓰는 자리 바닥에 맞춘다.
            bool showReturn = awaitingReturn && !sliding;
            HologramView.SetActive(_cursor.gameObject, blinkOn && !showReturn);
            HologramView.SetActive(_returnMark.gameObject, blinkOn && showReturn);
            if (showReturn)
                _returnMark.anchoredPosition = _caretShown + new Vector2(_returnGap + _returnFoot.rect.width, -(_cursor.rect.height - _returnMark.rect.height));

            float height = slot > 0
                ? Mathf.Max(_editMinHeight, _editBaseHeight + _linePitch * (_clues.Count + typedLines))
                : _editBottom - top;
            _editBox.anchoredPosition = new Vector2(_editBox.anchoredPosition.x, -top);
            _editBox.sizeDelta = new Vector2(_editBox.sizeDelta.x, height);
            return height;
        }

        /// <summary>
        /// 쓰는 자리 표시를 목표 자리에 놓는다. 줄이 아래로 바뀌었으면 아랫줄로 바로 내려간 뒤 정한 시간 동안 이전 가로 자리에서 미끄러져 오고, 같은 줄 안에서는 바로 옮긴다.
        /// target(목표 자리), line(목표 줄 번호), dt(흐른 시간), _lineSlideSeconds, 지난 프레임의 자리를 사용하며, 쓰는 자리 표시의 자리와 미끄러짐 상태를 바꾸고 미끄러지는 중이면 true를 반환한다.
        /// </summary>
        private bool PlaceCaret(Vector2 target, int line, float dt)
        {
            if (_caretPlaced && line > _caretLine && _lineSlideSeconds > 0f)
            {
                _slideFrom = _caretShown;
                _slideTime = 0f;
            }
            _caretLine = line;
            _caretPlaced = true;
            if (_slideTime >= 0f)
            {
                _slideTime += dt;
                float t = Mathf.Clamp01(_slideTime / _lineSlideSeconds);
                // 윗줄 글자를 가로지르지 않도록 세로는 바로 내리고 가로로만 미끄러지며, 빨리 출발해 줄 머리에서 부드럽게 멈춘다.
                _caretShown = new Vector2(Mathf.Lerp(_slideFrom.x, target.x, 1f - (1f - t) * (1f - t)), target.y);
                if (t >= 1f) _slideTime = -1f;
            }
            else
            {
                _caretShown = target;
            }
            _cursor.anchoredPosition = _caretShown;
            return _slideTime >= 0f;
        }

        /// <summary>
        /// 써진 글을 칸 전체 글과 같은 자리에서 줄을 나눠 돌려준다. 전체 글을 칸 폭에 맞춰 낱말 단위로 나눈 자리의 띄어쓰기를 줄바꿈으로 바꾼다.
        /// text(글 상자), whole(칸 전체 글), length(써진 글자 수)를 사용하며, 줄바꿈을 넣은 글을 반환한다.
        /// </summary>
        private string WrapLikeWhole(Text text, string whole, int length)
        {
            length = Mathf.Min(length, whole.Length);
            // 글 상자가 한글을 낱말 가운데서 접지 않게 낱말 단위로 나눈 자리를 쓰도록 바꿈
            HashSet<int> breaks = WordBreaksOf(text, whole);
            _wrapped.Clear();
            for (int i = 0; i < length; i++)
                _wrapped.Append(breaks.Contains(i) ? '\n' : whole[i]);
            return _wrapped.ToString();
        }

        // 낱말 단위 줄 나눔 자리를 구하는 메서드 추가
        /// <summary>
        /// 글을 글 상자 폭에 맞춰 낱말 단위로 나눌 자리를 구한다. 띄어쓰기 자리에서만 접고, 폭보다 긴 낱말 하나는 글 상자가 저절로 접게 둔다.
        /// text(글 상자의 폭, 글꼴 설정)와 whole(나눌 글)을 사용하며, 줄바꿈으로 바꿀 띄어쓰기의 글자 번호 모음을 반환한다. 같은 글과 폭이면 _breakCache에 담아 둔 것을 돌려준다.
        /// </summary>
        private HashSet<int> WordBreaksOf(Text text, string whole)
        {
            float width = text.rectTransform.rect.width;
            if (!_breakCache.TryGetValue(text, out WordBreaks cached))
            {
                cached = new WordBreaks();
                _breakCache[text] = cached;
            }
            if (cached.Source == whole && Mathf.Approximately(cached.Width, width) && cached.FontSize == text.fontSize) return cached.At;
            cached.Source = whole;
            cached.Width = width;
            cached.FontSize = text.fontSize;
            cached.At.Clear();
            TextGenerationSettings settings = text.GetGenerationSettings(Vector2.zero);
            float scale = Mathf.Max(0.0001f, settings.scaleFactor);
            int lineStart = 0;
            int lastSpace = -1;
            for (int i = 0; i <= whole.Length; i++)
            {
                if (i < whole.Length && whole[i] != ' ' && whole[i] != '\n') continue;
                // 줄 첫 글자부터 이 낱말 끝까지가 폭을 넘으면 앞 띄어쓰기에서 접는다. 글 상자가 먼저 접지 않게 2만큼 여유를 둔다.
                if (lastSpace >= lineStart && _measure.GetPreferredWidth(whole.Substring(lineStart, i - lineStart), settings) / scale > width - 2f)
                {
                    cached.At.Add(lastSpace);
                    lineStart = lastSpace + 1;
                }
                if (i < whole.Length && whole[i] == '\n')
                {
                    lineStart = i + 1;
                    lastSpace = -1;
                }
                else lastSpace = i;
            }
            return cached.At;
        }

        // 글 상자마다 잰 낱말 단위 줄 나눔 자리를 담는 칸 추가
        /// <summary>글 상자 하나에서 잰 글, 폭, 글자 크기와 그때의 줄 나눔 자리</summary>
        private class WordBreaks
        {
            public string Source;
            public float Width;
            public int FontSize;
            public readonly HashSet<int> At = new HashSet<int>();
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
