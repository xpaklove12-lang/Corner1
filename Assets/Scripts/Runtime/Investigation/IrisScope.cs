using System.Text.RegularExpressions;

using UnityEngine;
using UnityEngine.EventSystems;

using TMPro;

namespace EyeMaze
{
    /// <summary>전체 화면 렌즈에 현재 퍼즐을 확대해 표시하고 원형 고리의 마우스 입력을 전달한다.</summary>
    public sealed class IrisScope : MonoBehaviour, IPointerDownHandler, IDragHandler, IEndDragHandler, IScrollHandler
    {
        [Header("관측 화면")]
        [SerializeField] private EvidencePuzzle _puzzle;
        [SerializeField] private IrisOverlay _overlay;
        [SerializeField] private TMP_Text _stage;
        [SerializeField] private TMP_Text _ring;
        [SerializeField] private TMP_Text _hint;
        private string _lastHint;
        private int _shownRing;
        private bool _picked;
        private float _angle;

        /// <summary>진행 중인 dial을 전체 화면에 표시하고 단계와 입력 상태를 동기화한다.</summary>
        internal void Open(IrisDial dial)
        {
            _picked = false;
            _shownRing = 0;
            gameObject.SetActive(true);
            Refresh(dial);
        }

        /// <summary>현재 dial의 고리 배치와 선택한 고리 번호를 전체 화면에 반영한다.</summary>
        internal void Refresh(IrisDial dial)
        {
            if (!gameObject.activeSelf) return;
            _overlay.Show(dial);
            if (_shownRing == _puzzle.Ring) return;
            _shownRing = _puzzle.Ring;
            _stage.text = string.Format(Strings.Get("case.victim"), _puzzle.Plate, _puzzle.PlateCount);
            _ring.text = $"RING  {_shownRing:00}";
        }

        void LateUpdate()
        {
            if (_lastHint == _puzzle.Hint) return;
            _lastHint = _puzzle.Hint;
            _hint.text = Regex.Replace(_lastHint, @"[^\s<>]*[가-힣][^\s<>]*", "<nobr>$0</nobr>");
        }

        /// <summary>포인터 data를 짧은 화면 변에 맞춘 광학창의 반지름 단위 좌표로 변환한다.</summary>
        private Vector2 LocalPoint(PointerEventData data)
        {
            RectTransform board = (RectTransform)_overlay.transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(board, data.position, data.pressEventCamera, out Vector2 point);
            return point * (2f / Mathf.Min(board.rect.width, board.rect.height));
        }

        /// <summary>누른 지점 data에 해당하는 고리를 선택하고 기준 각도를 기록한다.</summary>
        public void OnPointerDown(PointerEventData data)
        {
            Vector2 p = LocalPoint(data);
            _picked = _puzzle.Pick(p.magnitude);
            _angle = Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg;
        }

        /// <summary>드래그 좌표 data에서 회전량을 구해 반영한 칸만큼 기준 각도를 갱신한다.</summary>
        public void OnDrag(PointerEventData data)
        {
            if (!_picked) return;
            Vector2 p = LocalPoint(data);
            float current = Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg;
            _angle += _puzzle.Drag(Mathf.DeltaAngle(_angle, current));
        }

        /// <summary>포인터 data의 드래그 종료를 전달해 고리 조작을 마친다.</summary>
        public void OnEndDrag(PointerEventData data)
        {
            _picked = false;
            _puzzle.EndDrag();
        }

        /// <summary>휠 입력 data의 방향에 따라 선택한 고리를 한 칸 회전한다.</summary>
        public void OnScroll(PointerEventData data) => _puzzle.Turn(data.scrollDelta.y < 0 ? -1 : 1);
    }
}
