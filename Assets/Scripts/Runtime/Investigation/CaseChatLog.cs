using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>인계와 내부망 대화의 발신자 표시, 스크롤 위치와 읽지 않은 메시지를 관리한다.</summary>
    public sealed class CaseChatLog : MonoBehaviour
    {
        [Header("대화 기록")]
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private Button _older;
        [SerializeField] private Button _latest;
        [SerializeField] private TMP_Text _label;
        private int _unread;
        private int _characters;
        private int _incoming;
        private float _startedAt;
        private float _duration;

        private float Bottom => Mathf.Max(0f, _scroll.content.rect.height - _scroll.viewport.rect.height);
        private bool AtEnd => _scroll.content.anchoredPosition.y >= Bottom - 1f;

        void Awake()
        {
            _scroll.onValueChanged.AddListener(_ => RefreshButtons());
            _latest.onClick.AddListener(Latest);
        }

        void Update()
        {
            if (_duration <= 0f) return;
            float progress = Mathf.Clamp01((Time.unscaledTime - _startedAt) / _duration);
            _text.maxVisibleCharacters = _characters - _incoming + Mathf.CeilToInt(_incoming * progress);
            if (progress >= 1f) _duration = 0f;
        }

        /// <summary>현재 대화의 글자 표시 시간을 종료하고 스크롤 위치를 유지한 채 남은 글자를 모두 보인다.</summary>
        internal void FinishTyping()
        {
            _duration = 0f;
            _text.maxVisibleCharacters = int.MaxValue;
        }

        /// <summary>상대 이름 sender와 수신한 line을 왼쪽에 배치하고 이름을 파란색으로 표시한 문장을 반환한다.</summary>
        internal static string Incoming(string sender, string line) =>
            $"<align=left><color=#143F9B><mark=#DCEAFF90> {sender} </mark></color>   {line}</align>";

        /// <summary>답장 line의 입력 문자를 그대로 보존하고 초록색 발신자가 붙은 대화 한 줄을 반환한다.</summary>
        internal static string Outgoing(string line) =>
            $"<align=right><color=#00573E>{line.Replace("<", "<\u200B")}   <mark=#BDEAD59F> {Strings.Get("case.me")} </mark></color></align>";

        /// <summary>대화 lines와 첨부 높이 footer에 맞춰 스크롤을 갱신한다. 새로 수신한 끝의 incoming 글자만 duration 동안 표시한다.</summary>
        internal void Show(List<Func<string>> lines, bool reset = false, float footer = 0f, int incoming = 0, float duration = 0f)
        {
            bool follow = reset || AtEnd;
            FinishTyping();
            Render(lines, footer);
            if (duration > 0f && incoming > 0 && isActiveAndEnabled)
            {
                _text.ForceMeshUpdate();
                _characters = _text.textInfo.characterCount;
                _incoming = Mathf.Min(incoming, _characters);
                _text.maxVisibleCharacters = _characters - _incoming;
                _startedAt = Time.unscaledTime;
                _duration = duration;
            }
            if (follow) Latest();
            else
            {
                _unread++;
                RefreshButtons();
            }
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
            _text.text = string.Join("\n", lines.Select(render => render()).Where(line => line.Length > 0));
            float height = Mathf.Ceil(_text.preferredHeight) + footer;
            _scroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        }

        /// <summary>보이는 대화 높이만큼 위로 이동해 이전 내용을 보여 준다.</summary>
        internal void Previous() => MoveTo(_scroll.content.anchoredPosition.y - _scroll.viewport.rect.height);

        /// <summary>마지막 메시지로 이동하고 새 메시지 표시를 지운다.</summary>
        internal void Latest() => MoveTo(Bottom);

        /// <summary>본문 위쪽에서부터의 거리 y를 스크롤 범위에 맞추고 이동 단추를 갱신한다.</summary>
        private void MoveTo(float y)
        {
            _scroll.StopMovement();
            _scroll.content.anchoredPosition = new Vector2(0f, Mathf.Clamp(y, 0f, Bottom));
            RefreshButtons();
        }

        /// <summary>본문 위치에 맞춰 이전과 최신 이동을 표시하고 끝까지 읽으면 새 메시지 수를 지운다.</summary>
        private void RefreshButtons()
        {
            _older.gameObject.SetActive(Bottom > 1f && _scroll.content.anchoredPosition.y > 1f);
            if (AtEnd) _unread = 0;
            _latest.gameObject.SetActive(!AtEnd);
            _label.text = _unread > 0 ? string.Format(Strings.Get("case.unreadChat"), _unread) : Strings.Get("case.latest");
        }

        /// <summary>화면 좌표 point와 카메라 camera로 출동 보고 중에도 조작할 대화 영역인지 반환한다.</summary>
        internal bool Contains(Vector2 point, Camera camera) =>
            RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_scroll.transform, point, camera) ||
            (_older.isActiveAndEnabled && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_older.transform, point, camera)) ||
            (_latest.isActiveAndEnabled && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)_latest.transform, point, camera));
    }
}
