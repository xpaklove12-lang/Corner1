using UnityEngine;
using UnityEngine.EventSystems;

using TMPro;

namespace EyeMaze
{
    /// <summary>곡면 모니터에서 읽기 전용 문서의 텍스트를 선택하고 복사한다.</summary>
    public sealed class CrtDocumentField : TMP_InputField
    {
        /// <summary>본문 body를 교체하고 이전 선택과 스크롤을 문서 시작점으로 돌린다.</summary>
        internal void ShowText(string body)
        {
            SetTextWithoutNotify(body);
            caretPosition = 0;
            textComponent.rectTransform.anchoredPosition = Vector2.zero;
            verticalScrollbar.value = 0f;
            ForceLabelUpdate();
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
