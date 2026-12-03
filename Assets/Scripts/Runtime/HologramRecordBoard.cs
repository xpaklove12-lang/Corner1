using System;
using System.Text;

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace EyeMaze
{
    /// <summary>
    /// 상담 기록 홀로그램 큰 창의 기록 판을 맡는다. 상담 칸마다 다 쓴 글로 자리를 잡고, 쓴 글자까지 보이며 막 쓴 글자는 빛 점처럼 깜빡이며 나타난다.
    /// 넘치는 칸은 끌기, 휠, ↑↓로 내리고, 쓰는 동안은 쓰는 칸을 따라간다. 칸 글과 끌어 내리는 영역은 프리팹에 저장된 UI다.
    /// </summary>
    public class HologramRecordBoard
    {
        /// <summary>여러 상담 칸의 글을 한 줄로 이을 때 칸 사이에 넣는 글자. 화면에는 나오지 않는다.</summary>
        public const char SLOT_BREAK = '\f';

        /// <summary>판을 배치하고 그릴 때 쓰는 Inspector 값</summary>
        public struct Layout
        {
            public float SlotLinePitch;
            public float SlotLineBox;
            public float SlotGap;
            public float RecordPad;
            public int EdgeFade;
            public float KeyScrollStep;
            public string CursorMark;
            public float DotSeconds;
        }

        private readonly ScrollRect _scroll;
        private readonly RectMask2D _mask;
        private readonly Text[] _slots;
        private readonly StringBuilder _sb = new StringBuilder();
        private readonly TextGenerator _measure = new TextGenerator();
        private float[] _appearTimes = new float[0];
        private HologramProfile _layoutProfile;
        private string _layoutText;
        private int[] _slotStart = new int[0];
        private float[] _slotTop = new float[0];
        private float[] _slotHeight = new float[0];
        private float _contentHeight;
        private int _writingSlot = -1;

        /// <summary>
        /// 기록 판 UI를 받아 만든다.
        /// scroll(끌어 내리는 영역), mask(영역의 가림), slots(상담 칸 글)를 사용하며, 다룰 UI를 정한다.
        /// </summary>
        public HologramRecordBoard(ScrollRect scroll, RectMask2D mask, Text[] slots)
        {
            _scroll = scroll;
            _mask = mask;
            _slots = slots;
        }

        /// <summary>
        /// 사람과 마친 상담 수만큼 열린 칸의 글을 칸 나눔 글자로 이어 가져온다.
        /// profile과 마친 상담 수를 사용하며, 이은 글을 반환한다.
        /// </summary>
        public static string FullRecord(HologramProfile profile) => profile.RecordText(HologramRecords.Consulted(profile), SLOT_BREAK);

        /// <summary>
        /// 사람의 기록을 끝까지 썼는지 확인한다.
        /// profile과 쓴 글자 수를 사용하며, 다 썼으면 true를 반환한다.
        /// </summary>
        public static bool RecordComplete(HologramProfile profile) => profile != null && HologramRecords.Written(profile) >= FullRecord(profile).Length;

        /// <summary>
        /// 글자가 띄어쓰기, 줄바꿈, 칸 나눔처럼 쓸 때 세지 않는 글자인지 본다.
        /// c를 사용하며, 세지 않는 글자면 true를 반환한다.
        /// </summary>
        public static bool IsFreeChar(char c) => c == ' ' || c == '\n' || c == SLOT_BREAK;

        /// <summary>
        /// 끌어 내린 자리를 맨 위로 되돌린다. 창을 열 때 쓴다.
        /// 입력값은 없으며, 내용 위치를 바꾼다.
        /// </summary>
        public void ScrollToTop() => _scroll.content.anchoredPosition = Vector2.zero;

        /// <summary>
        /// 새로 쓴 글자들이 지금 나타났다고 적는다.
        /// length(이은 글 길이), from, to(새로 쓴 글자 범위)를 사용하며, 글자 나타난 시각을 바꾼다.
        /// </summary>
        public void MarkAppeared(int length, int from, int to)
        {
            EnsureAppearTimes(length);
            float now = Time.unscaledTime;
            for (int i = from; i < to; i++) _appearTimes[i] = now;
        }

        /// <summary>
        /// 모든 글자를 이미 나타난 글자로 둔다. 창을 다시 열거나 사람을 바꾸면 다 쓴 글이 바로 보이게 한다.
        /// 입력값은 없으며, 글자 나타난 시각을 바꾼다.
        /// </summary>
        public void ResetAppearTimes()
        {
            for (int i = 0; i < _appearTimes.Length; i++) _appearTimes[i] = float.NegativeInfinity;
        }

        /// <summary>
        /// 기록 판의 칸을 그린다. 쓴 글자가 있는 칸과 지금 쓰는 칸만 보이고, 쓴 기록이 없으면 첫 칸 자리에 빈 기록 안내를 보인다.
        /// selected(고른 사람), writable(그 사람의 기록을 지금 쓸 수 있는지), l(배치 값)을 사용하며, 칸 글과 켜짐, 쓰는 칸을 바꾼다.
        /// </summary>
        public void Draw(HologramProfile selected, bool writable, in Layout l)
        {
            string full = selected != null ? FullRecord(selected) : "";
            int written = selected != null ? Mathf.Min(HologramRecords.Written(selected), full.Length) : 0;
            bool writing = writable && written < full.Length;
            _writingSlot = -1;
            if (written == 0 && !writing)
            {
                string empty = Strings.Get("holo.record_empty");
                if (_layoutProfile != selected || _layoutText != empty) LayoutSlots(selected, empty, l);
                for (int i = 0; i < _slots.Length; i++) SetSlot(i, i == 0, empty);
                return;
            }
            if (_layoutProfile != selected || _layoutText != full) LayoutSlots(selected, full, l);
            EnsureAppearTimes(full.Length);
            for (int i = 0; i < _slots.Length; i++)
            {
                bool exists = i < _slotStart.Length;
                int length = exists ? SlotLength(full, i) : 0;
                int local = exists ? Mathf.Clamp(written - _slotStart[i], 0, length) : 0;
                bool writingHere = writing && exists && written >= _slotStart[i] && written <= _slotStart[i] + length;
                if (writingHere) _writingSlot = i;
                bool on = exists && (local > 0 || writingHere);
                SetSlot(i, on, on ? SlotDisplay(full, _slotStart[i], local, writingHere, l) : "");
            }
        }

        /// <summary>
        /// 칸 하나를 켜거나 끄고, 켜면 자리와 글을 맞춘다.
        /// index, on, text, 칸 자리를 사용하며, 칸 글의 켜짐, 자리, 글을 바꾼다.
        /// </summary>
        private void SetSlot(int index, bool on, string text)
        {
            Text slot = _slots[index];
            if (slot.gameObject.activeSelf != on) slot.gameObject.SetActive(on);
            if (!on) return;
            Vector2 pos = slot.rectTransform.anchoredPosition;
            slot.rectTransform.anchoredPosition = new Vector2(pos.x, -_slotTop[index]);
            slot.text = text;
        }

        /// <summary>
        /// 칸마다 다 쓴 글 기준으로 줄 수를 재어 자리와 높이를 정한다. 쓰는 동안 칸이 움직이지 않게 다 쓴 글로 잰다.
        /// profile, full(칸 나눔 글자로 이은 글), l(칸 간격 값)을 사용하며, 칸 자리 표와 끌어 내릴 내용 높이를 바꾼다.
        /// </summary>
        private void LayoutSlots(HologramProfile profile, string full, in Layout l)
        {
            _layoutProfile = profile;
            _layoutText = full;
            string[] parts = full.Split(SLOT_BREAK);
            _slotStart = new int[parts.Length];
            _slotTop = new float[parts.Length];
            _slotHeight = new float[parts.Length];
            float y = l.RecordPad;
            int start = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                Text measureText = _slots[Mathf.Min(i, _slots.Length - 1)];
                int lines = Mathf.Max(1, LineCount(measureText, parts[i]));
                _slotStart[i] = start;
                _slotTop[i] = y;
                _slotHeight[i] = (lines - 1) * l.SlotLinePitch + l.SlotLineBox;
                y += _slotHeight[i] + l.SlotGap;
                start += parts[i].Length + 1;
            }
            _contentHeight = y - l.SlotGap + l.RecordPad;
            RectTransform content = _scroll.content;
            content.sizeDelta = new Vector2(content.sizeDelta.x, _contentHeight);
        }

        /// <summary>
        /// 글이 칸 너비에서 몇 줄로 나뉘는지 잰다.
        /// text(칸 글 설정)와 line을 사용하며, 줄 수를 반환한다.
        /// </summary>
        private int LineCount(Text text, string line)
        {
            TextGenerationSettings settings = text.GetGenerationSettings(new Vector2(text.rectTransform.rect.width, 0f));
            _measure.Populate(line, settings);
            return _measure.lineCount;
        }

        /// <summary>
        /// 칸 하나의 글자 수를 구한다.
        /// full과 index, 칸 시작 자리를 사용하며, 칸 나눔 글자를 뺀 그 칸의 글자 수를 반환한다.
        /// </summary>
        private int SlotLength(string full, int index)
        {
            int end = index + 1 < _slotStart.Length ? _slotStart[index + 1] - 1 : full.Length;
            return end - _slotStart[index];
        }

        /// <summary>
        /// 칸 하나에 보일 글을 만든다. 쓴 글자까지만 보이고, 막 쓴 글자는 밝기가 들쭉날쭉하게 오르다가 자리를 잡는다. 쓰는 칸이면 끝에 깜빡이는 빛 점을 붙인다.
        /// full, start, written(칸 안에서 쓴 글자 수), cursor, 글자 나타난 시각, l(빛 점 시간과 글자), 칸 글 색을 사용하며, 서식이 든 글을 반환한다.
        /// </summary>
        private string SlotDisplay(string full, int start, int written, bool cursor, in Layout l)
        {
            float now = Time.unscaledTime;
            Color baseColor = _slots[0].color;
            _sb.Clear();
            for (int i = start; i < start + written; i++)
            {
                char c = full[i];
                float age = now - _appearTimes[i];
                if (c == '\n' || age >= l.DotSeconds)
                {
                    _sb.Append(c);
                    continue;
                }
                float p = Mathf.Clamp01(age / Mathf.Max(0.01f, l.DotSeconds));
                float flicker = Mathf.Repeat(i * 0.618f + age * 23f, 1f) > 0.4f ? 1f : 0.35f;
                Color c2 = baseColor;
                c2.a *= p * flicker;
                _sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGBA(c2)).Append('>').Append(c).Append("</color>");
            }
            if (cursor && Mathf.Repeat(now, 0.8f) < 0.5f) _sb.Append(l.CursorMark);
            return _sb.ToString();
        }

        /// <summary>
        /// 기록 판을 끌어 내리는 위치를 맞춘다. 쓰는 동안은 쓰는 칸이 보이게 따라가고 끌거나 휠로 내릴 수 없다. 쓰지 않을 때는 끌기, 휠, ↑↓로 내린다. 잘리는 쪽 끝에만 글이 흐려지게 한다.
        /// kb, keysScroll(↑↓로 내릴 수 있는지), 쓰는 칸, 칸 자리, l(키 한 번 거리와 흐림 거리)을 사용하며, 끌 수 있는지, 내용 위치, 가림의 흐림 범위를 바꾼다.
        /// </summary>
        public void UpdateScroll(Keyboard kb, bool keysScroll, in Layout l)
        {
            RectTransform content = _scroll.content;
            float view = _scroll.viewport.rect.height;
            float max = Mathf.Max(0f, _contentHeight - view);
            // 쓰는 동안은 끌 수 없게 해서 판 위 클릭도 쓰기로 친다.
            _scroll.vertical = max > 0f && _writingSlot < 0;
            float y = content.anchoredPosition.y;
            if (keysScroll && kb != null)
            {
                if (kb.upArrowKey.wasPressedThisFrame) y -= l.KeyScrollStep;
                if (kb.downArrowKey.wasPressedThisFrame) y += l.KeyScrollStep;
            }
            if (_writingSlot >= 0 && _writingSlot < _slotTop.Length)
            {
                // 쓰는 칸 전체가 영역 안에 들어오게 따라간다.
                float bottom = _slotTop[_writingSlot] + _slotHeight[_writingSlot] + l.RecordPad;
                if (bottom - y > view) y = bottom - view;
                if (_slotTop[_writingSlot] - l.RecordPad < y) y = _slotTop[_writingSlot] - l.RecordPad;
            }
            y = Mathf.Clamp(y, 0f, max);
            if (!Mathf.Approximately(y, content.anchoredPosition.y)) content.anchoredPosition = new Vector2(content.anchoredPosition.x, y);

            // 잘리지 않는 쪽은 가림을 흐림 거리만큼 밖으로 넓혀 흐려지지 않게 한다.
            bool clipTop = y > 0.5f;
            bool clipBottom = y < max - 0.5f;
            _mask.softness = new Vector2Int(0, l.EdgeFade);
            _mask.padding = new Vector4(0f, clipBottom ? 0f : -l.EdgeFade, 0f, clipTop ? 0f : -l.EdgeFade);
        }

        /// <summary>
        /// 마우스가 넘쳐서 끌어 내릴 수 있는 기록 판 위에 있는지 확인한다.
        /// mouse와 끌어 내리는 영역을 사용하며, 끌 수 있는 판 위면 true를 반환한다.
        /// </summary>
        public bool OverScrolling(Mouse mouse)
        {
            if (!_scroll.vertical) return false;
            Canvas canvas = _scroll.viewport.GetComponentInParent<Canvas>();
            Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return RectTransformUtility.RectangleContainsScreenPoint(_scroll.viewport, mouse.position.ReadValue(), cam);
        }

        /// <summary>
        /// 글자 나타난 시각 표의 길이를 맞춘다. 새로 늘어난 칸은 이미 나타난 글자로 둔다.
        /// length를 사용하며, 글자 나타난 시각을 바꾼다.
        /// </summary>
        private void EnsureAppearTimes(int length)
        {
            if (_appearTimes.Length == length) return;
            int old = _appearTimes.Length;
            Array.Resize(ref _appearTimes, length);
            for (int i = old; i < length; i++) _appearTimes[i] = float.NegativeInfinity;
        }
    }
}
