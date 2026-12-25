using System.Text.RegularExpressions;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

using TMPro;

namespace EyeMaze
{
    /// <summary>곡면 모니터에서 읽기 전용 문서의 텍스트를 선택하고 복사한다.</summary>
    public sealed class CrtDocumentField : TMP_InputField
    {
        private const float PLATE_TOP = 88f;
        private const float PLATE_STEP = 144f;

        private readonly Event _key = new Event();
        private Sprite _paper;
        private Sprite[] _plates;
        private float _originalSpacing;
        private bool _enlarged;

        /// <summary>body와 선택한 용지 paper, 확대 도판 plates를 표시하고 선택과 스크롤을 처음으로 돌린다.</summary>
        internal void ShowText(string body, Sprite paper = null, Sprite[] plates = null)
        {
            if (_paper != null)
                textComponent.lineSpacing = _originalSpacing;
            _originalSpacing = textComponent.lineSpacing;
            _paper = paper;
            _plates = plates;
            ShowPlate(null);
            if (paper != null)
                textComponent.lineSpacing = 0f;
            richText = true;
            SetTextWithoutNotify(body);
            caretPosition = 0;
            textComponent.rectTransform.anchoredPosition = Vector2.zero;
            verticalScrollbar.value = 0f;
            ForceLabelUpdate();
        }

        /// <summary>plate가 있으면 용지 대신 확대 도판을 표시하고 비어 있으면 원래 본문과 용지로 돌아간다.</summary>
        private void ShowPlate(Sprite plate)
        {
            _enlarged = plate != null;
            ((Image)targetGraphic).overrideSprite = _enlarged ? plate : _paper;
            targetGraphic.SetVerticesDirty();
            textComponent.enabled = !_enlarged;
        }

        /// <summary>포인터 data가 가리키는 용지 왼쪽의 세 도판 중 하나를 찾아 반환한다.</summary>
        private Sprite PlateAt(PointerEventData data)
        {
            if (_plates == null || _plates.Length == 0 ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(textViewport,
                    data.pointerPressRaycast.screenPosition, data.pressEventCamera, out Vector2 point))
                return null;

            Rect rect = textViewport.rect;
            float x = point.x - rect.xMin;
            float y = rect.yMax - point.y - PLATE_TOP;
            if (x < 0f || x >= 180f || y < 0f)
                return null;
            int index = (int)(y / PLATE_STEP);
            return index < _plates.Length ? _plates[index] : null;
        }

        /// <summary>data로 누른 도판을 확대하거나 원래 용지로 돌아가며 일반 클릭은 본문에 전달한다.</summary>
        public override void OnPointerClick(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left) return;
            Sprite plate = _enlarged ? null : PlateAt(data);
            if (_enlarged || plate != null)
            {
                DeactivateInputField();
                ShowPlate(plate);
                return;
            }
            base.OnPointerClick(data);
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
            GUIUtility.systemCopyBuffer = Regex.Replace(text.Substring(start, end - start), @"</?(?:size|color|b|pos|line-height)(?:=[^>]+)?>", "");
        }

        /// <summary>포인터 data를 단말 유리의 픽셀로 바꿔 선택 시작 글자를 정한다.</summary>
        public override void OnPointerDown(PointerEventData data)
        {
            if (_enlarged || PlateAt(data) != null) return;
            Vector2 original = data.position;
            data.position = data.pointerPressRaycast.screenPosition;
            base.OnPointerDown(data);
            data.position = original;
        }

        /// <summary>드래그 중인 data를 단말 좌표로 변환해 선택 끝을 갱신한다.</summary>
        public override void OnDrag(PointerEventData data)
        {
            if (_enlarged || PlateAt(data) != null) return;
            if (!CrtRaycaster.DragPoint(data, out Vector2 pixel)) return;
            Vector2 original = data.position;
            data.position = pixel;
            base.OnDrag(data);
            data.position = original;
        }
    }
}
