using System.Text.RegularExpressions;

using UnityEngine;
using UnityEngine.EventSystems;

using TMPro;

namespace EyeMaze
{
    /// <summary>곡면 모니터에서 문서를 선택하고 복사하거나 수첩을 편집한다.</summary>
    public sealed class CrtDocumentField : TMP_InputField
    {
        private readonly Event _key = new Event();

        /// <summary>본문 body에 서식 허용 여부 formatted를 적용하고 선택과 스크롤을 처음으로 돌린다.</summary>
        internal void ShowText(string body, bool formatted = true)
        {
            richText = formatted;
            SetTextWithoutNotify(body);
            caretPosition = 0;
            textComponent.rectTransform.anchoredPosition = Vector2.zero;
            verticalScrollbar.value = 0f;
            ForceLabelUpdate();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();
            KeepInside();
        }

        /// <summary>본문과 표시 영역의 높이로 스크롤 가능 범위를 구해 막대 표시와 글의 위치를 맞춘다.</summary>
        private void KeepInside()
        {
            float room = Mathf.Max(0f, textComponent.preferredHeight - textViewport.rect.height);
            bool canScroll = room > 0.01f;
            if (verticalScrollbar.gameObject.activeSelf != canScroll)
                verticalScrollbar.gameObject.SetActive(canScroll);

            Vector2 position = textComponent.rectTransform.anchoredPosition;
            float inside = canScroll ? Mathf.Clamp(position.y, 0f, room) : 0f;
            if (Mathf.Approximately(position.y, inside)) return;
            textComponent.rectTransform.anchoredPosition = new Vector2(position.x, inside);
            verticalScrollbar.SetValueWithoutNotify(canScroll ? inside / room : 0f);
        }

        /// <summary>선택된 문서의 키 이벤트를 읽고 복사는 서식 없이 처리하며 이동과 선택은 입력란의 기본 동작에 맡긴다.</summary>
        public override void OnUpdateSelected(BaseEventData eventData)
        {
            if (!readOnly)
            {
                base.OnUpdateSelected(eventData);
                return;
            }
            if (!isFocused) return;
            while (Event.PopEvent(_key))
            {
                if (_key.rawType == EventType.ExecuteCommand && _key.commandName == "SelectAll")
                    SelectAll();
                else if (_key.rawType == EventType.ExecuteCommand && _key.commandName == "Copy")
                    CopySelection();
                else if (_key.rawType == EventType.KeyDown)
                {
                    if ((_key.control || _key.command) && (_key.keyCode == KeyCode.C || _key.keyCode == KeyCode.X))
                        CopySelection();
                    else if (KeyPressed(_key) == EditState.Finish)
                    {
                        DeactivateInputField();
                        break;
                    }
                }
                else continue;
                UpdateLabel();
                eventData.Use();
            }
        }

        /// <summary>현재 선택 구간에서 글자 크기와 색상, 열 위치 태그를 제거한 원문만 클립보드에 넣는다.</summary>
        private void CopySelection()
        {
            int start = Mathf.Min(selectionStringAnchorPosition, selectionStringFocusPosition);
            int end = Mathf.Max(selectionStringAnchorPosition, selectionStringFocusPosition);
            if (start == end) return;
            GUIUtility.systemCopyBuffer = Regex.Replace(text.Substring(start, end - start), @"</?(?:size|color|b|pos|line-height)(?:=[^>]+)?>", "");
        }

        /// <summary>포인터 data를 단말 유리의 픽셀로 바꿔 선택 시작 글자를 정한다.</summary>
        public override void OnPointerDown(PointerEventData data)
        {
            Vector2 original = data.position;
            data.position = data.pointerPressRaycast.screenPosition;
            base.OnPointerDown(data);
            data.position = original;
        }

        /// <summary>드래그 중인 data를 단말 좌표로 변환해 선택 끝을 갱신한다.</summary>
        public override void OnDrag(PointerEventData data)
        {
            if (!CrtRaycaster.DragPoint(data, out Vector2 pixel)) return;
            Vector2 original = data.position;
            data.position = pixel;
            base.OnDrag(data);
            data.position = original;
        }
    }
}
