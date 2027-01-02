using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>인계와 내부망 대화의 발신자 표시와 스크롤 위치를 관리한다.</summary>
    public sealed class CaseChatLog : MonoBehaviour, IPointerClickHandler
    {
        private const int NO_FILE = -1;
        private const string STAMP_LINK = "time";
        private const string PHOTO_LINK = "photo";
        private const string CARD_GAP = "\n\u200B\n\u200B\n";
        private const string GROUPED_CARD_GAP = "\n\u200B\n<line-height=10>\u200B\n</line-height>";

        [Header("대화 기록")]
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private TMP_Text _text;
        [Header("대화 안의 첨부 카드")]
        [SerializeField] private ChatCardLayer[] _cardLayers = Array.Empty<ChatCardLayer>();
        [SerializeField] private RectTransform _openArea;
        [SerializeField, Min(1f)] private float _cardHeight = 60f;
        [SerializeField, Min(0f)] private float _nameInset = 60f;
        [Header("대화 안의 사진")]
        [Tooltip("내가 보낸 소지품 사진. 소지품 순서대로 하나씩 쓰고, 같은 사진은 여러 번 보내도 한 그림이 되풀이해 그린다")]
        [SerializeField] private ChatCardLayer[] _photoLayers = Array.Empty<ChatCardLayer>();
        [SerializeField, Min(1f), Tooltip("사진이 차지하는 줄의 높이. 사진보다 커야 위아래 글과 떨어진다")] private float _photoSpace = 130f;
        [Header("이어서 보낸 내 글")]
        [SerializeField, Min(1f), Tooltip("내가 이어서 보낸 글이나 사진 사이에 넣는 빈 줄의 글자 크기")] private float _replyGap = 12f;
        // 대화 위에 적는 시각의 모양을 정하는 설정 추가
        [Header("대화 시각")]
        [SerializeField] private ChatCardLayer _stampLine;
        [SerializeField, Range(.5f, 1f), Tooltip("대화 글자에 대한 시각 글자의 크기")] private float _stampScale = .9f;
        [SerializeField] private Color _stampColor = new Color(.36f, .36f, .4f, 1f);
        [SerializeField, Min(1f), Tooltip("시각 줄의 위와 아래에 넣는 빈 줄의 글자 크기")] private float _stampGap = 3f;
        private readonly List<Vector2> _stamps = new();
        private readonly List<Vector2> _rows = new();
        private readonly List<int> _files = new List<int>();
        private List<Func<string>> _lines;
        private string _lastSender;
        private int _bodySuffixLength;
        private int _characters;
        private int _incoming;
        private float _startedAt;
        private float _duration;
        private float _footer;
        private Vector2 _size;
        private Vector2 _drawnSize;
        private bool _wasAtEnd;
        private float _placedAt = float.NegativeInfinity;
        private int _topCharacter;

        private float Bottom => Mathf.Max(0f, _scroll.content.rect.height - _scroll.viewport.rect.height);
        private bool AtEnd => _scroll.content.anchoredPosition.y >= Bottom - 1f;

        /// <summary>대화에서 누른 첨부 카드의 파일 번호를 알린다.</summary>
        internal event Action<int> FileClicked;

        /// <summary>왼쪽 단추로 끌지 않고 누른 자리에 첨부 카드가 있으면 그 번호를 알린다.</summary>
        public void OnPointerClick(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left || data.dragging || !CrtRaycaster.DragPoint(data, out Vector2 pixel)) return;
            int file = FileAt(pixel, data.pressEventCamera);
            if (file != NO_FILE) FileClicked?.Invoke(file);
        }

        void Update()
        {
            if (_duration <= 0f) return;
            float progress = Mathf.Clamp01((Time.unscaledTime - _startedAt) / _duration);
            _text.maxVisibleCharacters = _characters - _incoming + Mathf.CeilToInt(_incoming * progress);
            if (progress >= 1f) _duration = 0f;
        }

        void LateUpdate()
        {
            // 창 크기가 바뀌면 줄 수가 달라지므로 대화 높이를 다시 잰다.
            Vector2 size = _scroll.viewport.rect.size;
            // 닫혀 있는 동안 다른 크기로 쓴 글은 창이 닫기 전 크기로 열려도 다시 나눈다.
            if (size != _size || size != _drawnSize) Refit(size);
            // 창을 키워 끝까지 보이게 된 것은 끝을 읽는 것으로 치지 않는다.
            else if (Mathf.Abs(_scroll.content.anchoredPosition.y - _placedAt) > 1f) Remember();
        }

        /// <summary>대화 칸의 새 크기 size에 맞춰 본문 높이를 고치고 읽던 줄 또는 마지막 줄을 그대로 보인다.</summary>
        private void Refit(Vector2 size)
        {
            _size = _drawnSize = size;
            if (_lines != null) Render(_lines, _footer);
            else FitHeight();
            _text.ForceMeshUpdate();
            if (_wasAtEnd || _text.textInfo.characterCount == 0) Latest();
            else MoveTo(TopOf(_text.textInfo.characterInfo[Mathf.Min(_topCharacter, _text.textInfo.characterCount - 1)].lineNumber));
            _placedAt = _scroll.content.anchoredPosition.y;
        }

        /// <summary>답장 또는 보고 영역에 bottom만큼 여백을 두고 남은 공간에 맞춰 대화와 스크롤 위치를 갱신한다.</summary>
        internal void FitArea(float bottom)
        {
            RectTransform area = (RectTransform)_scroll.transform;
            if (!Mathf.Approximately(area.offsetMin.y, bottom))
                area.offsetMin = new Vector2(area.offsetMin.x, bottom);
            Vector2 size = _scroll.viewport.rect.size;
            if (size != _size || size != _drawnSize) Refit(size);
        }

        /// <summary>창 크기가 바뀌어도 되찾을 수 있게 지금 맨 위에 보이는 글자와 끝을 읽는 중인지를 기억한다.</summary>
        private void Remember()
        {
            if (_text.havePropertiesChanged) _text.ForceMeshUpdate();
            _placedAt = _scroll.content.anchoredPosition.y;
            _wasAtEnd = AtEnd;
            _topCharacter = CharacterAt(_placedAt);
        }

        /// <summary>본문 위쪽에서 거리 y에 걸쳐 있는 줄의 첫 글자 번호를 반환한다.</summary>
        private int CharacterAt(float y)
        {
            int line = 0;
            while (line + 1 < _text.textInfo.lineCount && TopOf(line + 1) <= y + 1f) line++;
            return _text.textInfo.lineInfo[line].firstCharacterIndex;
        }

        /// <summary>본문 위쪽에서 번호 line의 줄 윗선까지의 거리를 반환한다.</summary>
        private float TopOf(int line) => _text.rectTransform.rect.yMax - _text.textInfo.lineInfo[line].ascender;

        /// <summary>현재 대화의 글자 표시 시간을 종료하고 스크롤 위치를 유지한 채 남은 글자를 모두 보인다.</summary>
        internal void FinishTyping()
        {
            _duration = 0f;
            _text.maxVisibleCharacters = int.MaxValue;
        }

        /// <summary>수신 본문 body 위에 시각 clock과 묶음의 첫 발신자 sender를 붙인 글을 반환하고 타이핑할 본문 범위를 기록한다.</summary>
        internal string Incoming(string sender, string body, string clock)
        {
            _bodySuffixLength = 0;
            if (body == null) return "";
            string heading = clock != null || sender != _lastSender
                ? $"<color=#082D78>{sender}</color>\n" : "";
            _lastSender = sender;
            _bodySuffixLength = body.Length + "</align>".Length;
            string shown = $"<align=left>{heading}{body}</align>";
            return clock == null ? shown : Stamped(shown, clock);
        }

        // 시각 줄을 대화 위에 넣는 메서드 추가
        /// <summary>대화 한 줄 line의 위에 주고받은 시각 clock만 적은 줄을 더해 반환한다. 시각 오른쪽의 선은 PlaceCards가 이 줄에 맞춰 놓는다.</summary>
        internal string Stamped(string line, string clock)
        {
            string gap = $"<size={Mathf.Max(1, Mathf.RoundToInt(_stampGap))}>\u200B</size>\n";
            int size = Mathf.RoundToInt(_text.fontSize * _stampScale);
            return $"{gap}<align=left> <link=\"{STAMP_LINK}\"><size={size}><color=#{ColorUtility.ToHtmlStringRGB(_stampColor)}>{clock}</color></size></link></align>\n{gap}{line}";
        }

        /// <summary>답장 line의 입력 문자를 보존하고 이름 없이 오른쪽에 표시할 대화 한 줄을 반환한다.</summary>
        internal string Outgoing(string line)
        {
            _lastSender = null;
            return $"<align=right><b><color=#006064>{line.Replace("<", "<\u200B")}</color></b></align>";
        }

        /// <summary>이어서 보낸 내 글 line의 위에 _replyGap 크기의 빈 줄을 더해 반환한다.</summary>
        internal string Spaced(string line) => $"<size={Mathf.RoundToInt(_replyGap)}>\u200B</size>\n{line}";

        /// <summary>파일 번호 file, 이름 name과 열기 문구 open을 받아 카드 한 장의 본문과 위아래 여백을 반환한다.</summary>
        internal string FileCard(int file, string name, string open)
        {
            _lastSender = null;
            float width = _text.rectTransform.rect.width;
            float button = width + (_scroll.content.rect.width - width) * 0.5f + _openArea.anchoredPosition.x;
            int left = Mathf.RoundToInt(button - _text.GetPreferredValues(open, Mathf.Infinity, Mathf.Infinity).x * 0.5f);
            float available = button - _openArea.rect.width * .5f - _nameInset - 8f;
            string separator = _text.GetPreferredValues(name, Mathf.Infinity, Mathf.Infinity).x > available ? "\n" : "";
            return $"\u200B\n<link=\"{file}\"><indent={Mathf.RoundToInt(_nameInset)}><color=#081D38>{name}</color></indent>{separator}<nobr><pos={left}>{open}</nobr></link>\n\u200B";
        }

        /// <summary>번호 index의 사진 자리에 picture를 넣고, 그 사진을 오른쪽에 보일 만큼 비운 대화 한 줄을 반환한다.</summary>
        internal string Photo(int index, Texture picture)
        {
            _lastSender = null;
            _photoLayers[index].GetComponent<RawImage>().texture = picture;
            int size = Mathf.RoundToInt(_photoSpace * _text.font.faceInfo.pointSize / _text.font.faceInfo.lineHeight);
            return $"<align=right><link=\"{PHOTO_LINK}{index}\"><size={size}>\u00A0</size></link></align>";
        }

        /// <summary>모니터 좌표 pixel과 카메라 camera로 누를 수 있는 첨부 카드인지 반환한다.</summary>
        internal bool OnFile(Vector2 pixel, Camera camera) => FileAt(pixel, camera) != NO_FILE;

        /// <summary>모니터 좌표 pixel을 camera로 본문 위치로 바꾸고 카드 안이면 파일 번호를 반환한다.</summary>
        private int FileAt(Vector2 pixel, Camera camera)
        {
            RectTransform body = _text.rectTransform;
            if (!RectTransformUtility.RectangleContainsScreenPoint(_scroll.viewport, pixel, camera) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(body, pixel, camera, out Vector2 local) ||
                !body.rect.Contains(local)) return NO_FILE;
            float y = body.rect.yMax - local.y;
            for (int i = 0; i < _rows.Count; i++)
                if (y >= _rows[i].x - _cardHeight * .5f && y <= _rows[i].y + _cardHeight * .5f) return _files[i];
            return NO_FILE;
        }

        /// <summary>현재 본문의 링크별 실제 줄 위치를 읽어 첨부 그림과 클릭 영역, 시각 옆의 선을 같은 위치에 맞춘다.</summary>
        private void PlaceCards()
        {
            _rows.Clear();
            _files.Clear();
            _stamps.Clear();
            List<Vector2>[] photos = Array.ConvertAll(_photoLayers, _ => new List<Vector2>());
            if (_cardLayers.Length == 0) return;
            _text.ForceMeshUpdate(true);
            TMP_TextInfo info = _text.textInfo;
            for (int i = 0; info.characterCount > 0 && i < info.linkCount; i++)
            {
                TMP_LinkInfo link = info.linkInfo[i];
                if (link.linkTextLength == 0) continue;
                TMP_CharacterInfo first = info.characterInfo[link.linkTextfirstCharacterIndex];
                TMP_CharacterInfo last = info.characterInfo[link.linkTextfirstCharacterIndex + link.linkTextLength - 1];
                float top = _text.rectTransform.rect.yMax;
                Vector2 row = new Vector2(top - (first.ascender + first.descender) * .5f, top - (last.ascender + last.descender) * .5f);
                string id = link.GetLinkID();
                if (id == STAMP_LINK) _stamps.Add(row);
                if (id.StartsWith(PHOTO_LINK)) photos[int.Parse(id.Substring(PHOTO_LINK.Length))].Add(row);
                if (!int.TryParse(id, out int file)) continue;
                _rows.Add(row);
                _files.Add(file);
            }
            _stampLine.Place(_stamps);
            foreach (ChatCardLayer layer in _cardLayers) layer.Place(_rows);
            for (int i = 0; i < photos.Length; i++) _photoLayers[i].Place(photos[i]);
        }

        /// <summary>대화 lines와 첨부 높이 footer에 맞춰 스크롤을 갱신하고 reset이면 끝으로 이동한다. 마지막 수신 본문만 duration 동안 표시한다.</summary>
        internal void Show(List<Func<string>> lines, bool reset = false, float footer = 0f, float duration = 0f)
        {
            bool follow = reset || AtEnd;
            FinishTyping();
            Render(lines, footer);
            if (duration > 0f && _bodySuffixLength > 0 && isActiveAndEnabled)
            {
                _text.ForceMeshUpdate();
                _characters = _text.textInfo.characterCount;
                // 번역과 서식 태그를 적용한 뒤 실제로 보일 본문 글자만 센다.
                int start = _text.text.Length - _bodySuffixLength;
                _incoming = 0;
                while (_incoming < _characters && _text.textInfo.characterInfo[_characters - _incoming - 1].index >= start)
                    _incoming++;
                _text.maxVisibleCharacters = _characters - _incoming;
                _startedAt = Time.unscaledTime;
                _duration = duration;
            }
            if (follow) Latest();
            _wasAtEnd = follow;
        }

        /// <summary>기록 lines를 현재 언어로 다시 그려 새 수신 없이 읽던 위치를 유지한다.</summary>
        internal void RefreshLanguage(List<Func<string>> lines)
        {
            float position = Bottom <= 0f || AtEnd ? 1f : Mathf.Clamp01(_scroll.content.anchoredPosition.y / Bottom);
            FinishTyping();
            Render(lines, 0f);
            MoveTo(position * Bottom);
        }

        /// <summary>각 메시지 lines를 현재 언어로 표시하고 하단 여백 footer를 포함해 높이를 맞춘다.</summary>
        private void Render(List<Func<string>> lines, float footer)
        {
            _lines = lines;
            _drawnSize = _scroll.viewport.rect.size;
            _lastSender = null;
            _bodySuffixLength = 0;
            // 두 첨부가 이어질 때만 카드 사이의 두 번째 빈 줄을 낮춘다.
            _text.text = string.Join("\n", lines.Select(render => render()).Where(line => line.Length > 0))
                .Replace(CARD_GAP, GROUPED_CARD_GAP);
            _footer = footer;
            PlaceCards();
            FitHeight();
            // 글이 바뀌면 읽던 글자의 번호도 다시 찾는다.
            _placedAt = float.NegativeInfinity;
        }

        /// <summary>대화 글과 마지막 첨부 카드의 아랫변 중 더 긴 쪽에 하단 여백을 더해 스크롤 높이를 정한다.</summary>
        private void FitHeight()
        {
            float height = _text.GetPreferredValues(_text.text, _text.rectTransform.rect.width, Mathf.Infinity).y;
            if (_rows.Count > 0)
                height = Mathf.Max(height, _rows[^1].y + _cardHeight * .5f + _text.margin.w);
            _scroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Ceil(height) + _footer);
        }

        /// <summary>보이는 대화 높이만큼 위로 이동해 이전 내용을 보여 준다.</summary>
        internal void Previous() => MoveTo(_scroll.content.anchoredPosition.y - _scroll.viewport.rect.height);

        /// <summary>마지막 메시지로 이동한다.</summary>
        internal void Latest() => MoveTo(Bottom);

        /// <summary>본문 위쪽에서부터의 거리 y를 스크롤 범위에 맞춰 이동한다.</summary>
        private void MoveTo(float y)
        {
            _scroll.StopMovement();
            _scroll.content.anchoredPosition = new Vector2(0f, Mathf.Clamp(y, 0f, Bottom));
        }

        /// <summary>화면 좌표 point와 카메라 camera로 출동 보고 중에도 조작할 대화 영역인지 반환한다.</summary>
        internal bool Contains(Vector2 point, Camera camera) =>
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_scroll.transform, point, camera);
    }
}
