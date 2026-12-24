using UnityEngine.EventSystems;
using UnityEngine.Localization;
using UnityEngine;

using TMPro;

namespace EyeMaze
{
    /// <summary>독립형 옵토그래퍼의 선택 키와 회전 다이얼을 눈 퍼즐에 연결한다.</summary>
    public sealed class OptographerControls : MonoBehaviour, IPointerClickHandler, IDragHandler, IScrollHandler, IBeginDragHandler
    {
        [Header("현지화 문구")]
        [SerializeField] private LocalizedString _textDeviceRing;
        [SerializeField] private LocalizedString _textDeviceProgress;

        [Header("퍼즐 신호")]
        [SerializeField] private EvidencePuzzle _puzzle;
        [SerializeField] private TMP_Text _ring;
        [SerializeField] private TMP_Text _progress;

        [Header("고리 선택과 회전")]
        [SerializeField] private Transform _key;
        [SerializeField] private Transform _dial;
        [SerializeField] private Vector3 _pressOffset = new Vector3(0, 0, -.12f);
        [SerializeField, Min(.01f)] private float _pressSeconds = .18f;
        [SerializeField, Min(2f)] private float _dragStep = 15f;
        private Vector3 _rest;
        private Quaternion _dialHome;
        private float _press;
        private float _drag;
        private int _lastRing = -1;
        private int _lastStage = -1;

        void OnEnable() => Loc.LanguageChanged += RefreshLabels;

        void OnDisable() => Loc.LanguageChanged -= RefreshLabels;

        /// <summary>언어가 바뀌면 표시한 고리 번호를 비워 다음 프레임에 두 문구를 갱신한다.</summary>
        private void RefreshLabels() => _lastRing = -1;

        void Awake()
        {
            _rest = _key.localPosition;
            _dialHome = _dial.localRotation;
        }

        void LateUpdate()
        {
            if (_press > 0)
            {
                _press = Mathf.Max(0, _press - Time.unscaledDeltaTime);
                _key.localPosition = _rest + _pressOffset * Mathf.Sin(Mathf.PI * _press / _pressSeconds);
            }
            if (!_puzzle.isActiveAndEnabled) return;
            _dial.localRotation = _dialHome * Quaternion.Euler(0, 0, _puzzle.DialAngle);
            if (_lastRing == _puzzle.Ring && _lastStage == _puzzle.Plate) return;
            _lastRing = _puzzle.Ring;
            _lastStage = _puzzle.Plate;
            _ring.text = _textDeviceRing.GetLocalizedString(_lastRing);
            _progress.text = _textDeviceProgress.GetLocalizedString(_lastStage, _puzzle.PlateCount);
        }

        /// <summary>선택 버튼의 눌림을 재생하고 풀고 있는 퍼즐의 다음 고리를 선택한다.</summary>
        public void SelectRing()
        {
            if (!_puzzle.isActiveAndEnabled || _puzzle.Browsing) return;
            _press = _pressSeconds;
            _puzzle.NextRing();
        }

        /// <summary>다이얼 회전 방향 direction으로 현재 퍼즐의 선택 고리를 한 칸 돌린다.</summary>
        private void Turn(int direction)
        {
            if (_puzzle.isActiveAndEnabled && !_puzzle.Browsing) _puzzle.Turn(direction);
        }

        /// <summary>다이얼의 클릭 위치 data를 읽어 왼쪽은 역방향, 오른쪽은 정방향으로 돌린다.</summary>
        public void OnPointerClick(PointerEventData data)
        {
            if (data.dragging) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)transform, data.position,
                data.pressEventCamera, out Vector2 point);
            Turn(point.x < 0 ? -1 : 1);
        }

        /// <summary>다이얼을 잡은 이벤트 data에서 새 회전을 시작하고 누적 이동을 비운다.</summary>
        public void OnBeginDrag(PointerEventData data)
        {
            data.eligibleForClick = false;
            _drag = 0;
        }

        /// <summary>포인터 이동량 data를 누적해 기준 거리마다 다이얼을 한 칸씩 돌린다.</summary>
        public void OnDrag(PointerEventData data)
        {
            _drag += data.delta.x + data.delta.y;
            if (Mathf.Abs(_drag) < _dragStep) return;
            Turn(_drag < 0 ? -1 : 1);
            _drag %= _dragStep;
        }

        /// <summary>휠 이벤트 data의 스크롤 부호로 다이얼을 돌린다.</summary>
        public void OnScroll(PointerEventData data) => Turn(data.scrollDelta.y < 0 ? -1 : 1);
    }
}
