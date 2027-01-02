using System.Collections.Generic;

using UnityEngine;
using UnityEngine.EventSystems;

namespace EyeMaze
{
    /// <summary>바탕 화면의 아이콘을 끌어 빈 칸으로 옮긴다.</summary>
    public sealed class DesktopIcon : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        // 날이 바뀌어 씬을 다시 불러도 옮겨 둔 자리를 지키도록 아이콘 이름마다 칸을 기억한다.
        private static readonly Dictionary<string, Vector2> _kept = new Dictionary<string, Vector2>();

        [Header("바탕 화면과 칸")]
        [SerializeField] private RectTransform _desktop;
        [SerializeField] private RectTransform _taskbar;
        [Tooltip("왼쪽 위 첫 칸의 가운데. 바탕 화면의 왼쪽 위 모서리에서 잰다")]
        [SerializeField] private Vector2 _firstCell = new Vector2(47f, -34.5f);
        [Tooltip("칸과 칸 사이의 가로세로 간격")]
        [SerializeField] private Vector2 _cellSize = new Vector2(92f, 63f);
        private RectTransform _rect;
        private Vector2 _home;
        private Vector2 _offset;
        private Vector2 _area;
        private bool _dragging;

        void Awake()
        {
            _rect = (RectTransform)transform;
            _home = _kept.TryGetValue(name, out Vector2 kept) ? kept : _rect.anchoredPosition;
            _rect.anchoredPosition = _home;
        }

        void Start()
        {
            // 처음 나온 날에 옮겨 둔 다른 아이콘이 자리를 차지했으면 비켜 간다.
            if (!_kept.ContainsKey(name) && IsTaken(_home)) MoveToFree(_home);
        }

        void LateUpdate()
        {
            if (_dragging || _area == _desktop.rect.size) return;
            _area = _desktop.rect.size;
            BringInside();
        }

        void OnDisable()
        {
            // 끄는 도중 책상으로 나가면 놓은 것으로 치지 않고 원래 칸에 둔다.
            _dragging = false;
            _rect.anchoredPosition = _home;
        }

        void OnDestroy()
        {
            _kept[name] = _home;
        }

        /// <summary>새 게임을 시작하거나 에디터에서 재생할 때 기억한 아이콘 자리를 지운다.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetForNewGame() => _kept.Clear();

        /// <summary>누른 위치 data와 아이콘 사이의 거리를 저장한다. 놓을 때 프로그램이 열리지 않게 클릭을 취소한다.</summary>
        public void OnBeginDrag(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left) return;
            data.eligibleForClick = false;
            CrtPointer.BeginDrag(data);
            _dragging = true;
            _offset = _rect.anchoredPosition - PointOf(data.pointerPressRaycast.screenPosition, data);
            foreach (DesktopIcon icon in _desktop.GetComponentsInChildren<DesktopIcon>())
                if (icon.transform.GetSiblingIndex() > transform.GetSiblingIndex())
                    transform.SetSiblingIndex(icon.transform.GetSiblingIndex());
            OnDrag(data);
        }

        /// <summary>포인터 data를 따라 아이콘을 옮기고 화면 가장자리와 작업 표시줄에서 멈춘다.</summary>
        public void OnDrag(PointerEventData data)
        {
            if (!_dragging) return;
            if (!CrtRaycaster.DragPoint(data, out Vector2 pixel)) return;
            Vector2 point = PointOf(pixel, data) + _offset;
            Vector2 half = _rect.rect.size * 0.5f;
            _rect.anchoredPosition = new Vector2(
                Mathf.Clamp(point.x, half.x, _desktop.rect.width - half.x),
                Mathf.Clamp(point.y, _taskbar.rect.height - _desktop.rect.height + half.y, -half.y));
        }

        /// <summary>놓은 자리에서 가장 가까운 칸에 맞춘다. 그 칸에 다른 아이콘이 있으면 원래 칸으로 돌아간다.</summary>
        public void OnEndDrag(PointerEventData data)
        {
            if (!_dragging) return;
            _dragging = false;
            Vector2 cell = NearestCell(_rect.anchoredPosition);
            if (!IsTaken(cell)) _home = cell;
            _rect.anchoredPosition = _home;
        }

        /// <summary>화면 좌표 screen을 바탕 화면의 왼쪽 위 모서리에서 잰 좌표로 바꾼다. 카메라는 data의 것을 쓴다.</summary>
        private Vector2 PointOf(Vector2 screen, PointerEventData data)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_desktop, screen, data.pressEventCamera, out Vector2 point);
            return point - new Vector2(_desktop.rect.xMin, _desktop.rect.yMax);
        }

        /// <summary>자리 point에서 가장 가깝고 바탕 화면 안에 온전히 들어가는 칸의 가운데를 반환한다.</summary>
        private Vector2 NearestCell(Vector2 point)
        {
            Vector2 half = _rect.rect.size * 0.5f;
            int lastColumn = Mathf.FloorToInt((_desktop.rect.width - half.x - _firstCell.x) / _cellSize.x);
            int lastRow = Mathf.FloorToInt((_desktop.rect.height - _taskbar.rect.height - half.y + _firstCell.y) / _cellSize.y);
            int column = Mathf.Clamp(Mathf.RoundToInt((point.x - _firstCell.x) / _cellSize.x), 0, lastColumn);
            int row = Mathf.Clamp(Mathf.RoundToInt((_firstCell.y - point.y) / _cellSize.y), 0, lastRow);
            return new Vector2(_firstCell.x + column * _cellSize.x, _firstCell.y - row * _cellSize.y);
        }

        /// <summary>화면 비율이 바뀌어 아이콘의 칸이 바탕 화면을 벗어나면 가장 가까운 안쪽의 빈 칸으로 옮긴다.</summary>
        private void BringInside()
        {
            Vector2 cell = NearestCell(_home);
            if (Vector2.Distance(cell, _home) < 1f) return;
            MoveToFree(cell);
        }

        /// <summary>칸 cell부터 빈 칸을 찾아 아이콘을 옮기고 그 자리를 _home에 저장한다.</summary>
        private void MoveToFree(Vector2 cell)
        {
            // 위로 올라가며 빈 칸을 찾고, 그 열이 다 찼으면 왼쪽 열의 맨 아래부터 찾는다.
            float step = -_cellSize.x;
            bool fromBottom = false;
            while (IsTaken(cell))
            {
                cell.y += _cellSize.y;
                if (cell.y <= _firstCell.y + 1f) continue;
                // 첫 열까지 맨 아래부터 다 찼으면 오른쪽 열로 넘어가 같은 칸을 되풀이하지 않는다.
                if (fromBottom && cell.x < _firstCell.x + 1f) step = _cellSize.x;
                fromBottom = true;
                cell = NearestCell(new Vector2(cell.x + step, -_desktop.rect.height));
            }
            _home = cell;
            _rect.anchoredPosition = _home;
        }

        /// <summary>칸 cell에 이 아이콘이 아닌 다른 아이콘이 있으면 참을 반환한다.</summary>
        private bool IsTaken(Vector2 cell)
        {
            foreach (DesktopIcon icon in _desktop.GetComponentsInChildren<DesktopIcon>())
                if (icon != this && Vector2.Distance(icon._home, cell) < _cellSize.y * 0.5f) return true;
            return false;
        }
    }
}
