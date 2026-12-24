using System.Text.RegularExpressions;

using UnityEngine;
using UnityEngine.EventSystems;

using TMPro;

namespace EyeMaze
{
    /// <summary>곡면 모니터에서 읽기 전용 문서의 텍스트를 선택하고 복사한다.</summary>
    public sealed class CrtDocumentField : TMP_InputField
    {
        private readonly Event _key = new Event();

        /// <summary>본문 body를 교체하고 이전 선택과 스크롤을 문서 시작점으로 돌린다.</summary>
        internal void ShowText(string body)
        {
            richText = true;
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

        /// <summary>창 크기가 바뀌어 본문이 종이의 위나 아래로 빠져나가면 글과 스크롤 막대를 읽을 수 있는 자리로 되돌린다.</summary>
        private void KeepInside()
        {
            TMP_TextInfo info = textComponent.textInfo;
            if (info == null || info.lineCount == 0) return;
            float height = info.lineInfo[0].ascender - info.lineInfo[info.lineCount - 1].descender +
                textComponent.margin.y + textComponent.margin.w;
            float room = Mathf.Max(0f, height - textViewport.rect.height);
            Vector2 position = textComponent.rectTransform.anchoredPosition;
            float inside = Mathf.Clamp(position.y, 0f, room);
            if (Mathf.Approximately(position.y, inside)) return;
            textComponent.rectTransform.anchoredPosition = new Vector2(position.x, inside);
            verticalScrollbar.SetValueWithoutNotify(room > 0f ? inside / room : 0f);
        }

        /// <summary>선택된 문서의 키 이벤트를 읽고 복사는 서식 없이 처리하며 이동과 선택은 입력란의 기본 동작에 맡긴다.</summary>
        public override void OnUpdateSelected(BaseEventData eventData)
        {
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
            GUIUtility.systemCopyBuffer = Regex.Replace(text.Substring(start, end - start), @"</?(?:size|color|b|pos)(?:=[^>]+)?>", "");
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
