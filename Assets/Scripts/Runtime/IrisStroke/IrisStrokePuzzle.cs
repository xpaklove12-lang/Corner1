using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>
    /// 홍채 한붓그리기의 진행과 마우스 입력. 누른 채 움직이면 선 끝이 마우스를 따라 길 위를 간다. 선 끝에서 곧게 갈 수 있는 곳을 누르면 선이 그곳까지 곧게 이어지고, 이미 지나온 갈림길을 누르면 거기까지 지운다. 어느 쪽이든 누른 채 이어서 그을 수 있다.
    /// 스테이지는 동공이 봉인된 뒤 가운데부터 나타난다. 스테이지를 풀면 동공과 미로가 깨지며 단서를 얻고, 그 뒤 다음 스테이지가 나온다. 마지막 스테이지 뒤에는 눈 안이 빈 채로 남는다. 규칙은 IrisStrokeBoard에, 그림과 화면 자리는 IrisStrokeView에 맡긴다.
    /// </summary>
    public class IrisStrokePuzzle : MonoBehaviour
    {
        [Header("연결")]
        [Tooltip("차례로 풀 스테이지")]
        [SerializeField] private IrisStrokeStage[] _stages = new IrisStrokeStage[0];
        [Tooltip("처음 나오는 스테이지 번호 (0이 첫 번째)")]
        [SerializeField, Min(0)] private int _firstStage;
        [Tooltip("길과 선을 그리는 그림")]
        [SerializeField] private IrisStrokeView _view;
        [Tooltip("푼 뒤 동공이 깨지고 단서를 얻는 장면")]
        [SerializeField] private IrisStrokeEnding _reward;
        [Tooltip("마우스 자리를 재는 카메라")]
        [SerializeField] private Camera _camera;

        [Header("조작")]
        [Tooltip("마우스가 갈림길에서 이만큼 안에 있으면 그 갈림길을 가리킨 것으로 본다")]
        [SerializeField, Min(0.05f)] private float _pickRadius = 0.5f;
        [Tooltip("선 끝에서 이만큼 안을 누르면 선 끝을 잡은 것으로 본다")]
        [SerializeField, Min(0.05f)] private float _grabRadius = 0.5f;
        [SerializeField] private IrisStrokeDrag _drag = new IrisStrokeDrag();
        [Tooltip("누른 곳까지 선이 그어지는 속도 (1초에 길 몇 개)")]
        [SerializeField, Min(1f)] private float _drawSpeed = 14f;

        private IrisStrokeBoard _board;
        private int _stageIndex;
        // 첫 스테이지를 열기 전이거나 지금 스테이지의 그림이 깨져 눈 안이 비었는지
        private bool _cleared;
        // 다음 스테이지를 위해 동공을 다시 봉인하는 중인지
        private bool _isSealing;
        // 누른 곳까지 아직 긋지 않은 갈림길과, 그 첫 갈림길로 가는 길을 간 정도(0~1)
        private readonly List<int> _pending = new List<int>();
        private float _progress;
        // 저절로 그어지는 선이 끝나면 누른 채인 마우스를 이어서 따라갈지
        private bool _dragsNext;

        /// <summary>선이 동공에 닿아 지금 스테이지가 끝났는지</summary>
        public bool IsSolved => _board != null && _board.IsSolved;
        /// <summary>차례로 푸는 스테이지 수</summary>
        public int StageCount => _stages.Length;
        /// <summary>마우스를 받지 않을지. 화면이 바뀌거나 다른 창이 열린 동안 켠다</summary>
        public bool Locked { get; set; }

        void Awake()
        {
            // 첫 스테이지도 다음 스테이지처럼 동공이 봉인된 뒤에 연다.
            _stageIndex = _firstStage - 1;
            _cleared = true;
        }

        void Update()
        {
            if (_cleared)
            {
                PrepareNext();
                return;
            }
            Mouse mouse = Mouse.current;
            if (mouse == null || Locked || _view.IsAppearing || _board.IsSolved) _drag.Cancel();
            else ReadMouse(mouse);
            Draw(Time.deltaTime);
            if (_pending.Count > 0) _view.Paint(_pending[0], _progress);
            else _view.Paint(_drag.Target >= 0 ? _drag.Target : _board.Head, _drag.Progress);
            if (_view.PupilWasHit) _reward.Flinch();

            if (!_view.IsFinished) return;
            _reward.Play(_stageIndex, _view.TakeDrawing(), _view.PupilRadius, _view.RimRadius);
            _cleared = true;
        }

        /// <summary>
        /// 씬에 정해 둔 스테이지 목록 대신 쓸 목록을 받는다. 이 오브젝트를 켜기 전에 부른다.
        /// stages를 사용하며, _stages와 _firstStage를 바꾼다.
        /// </summary>
        public void UseStages(IrisStrokeStage[] stages)
        {
            _stages = stages;
            _firstStage = 0;
        }

        /// <summary>
        /// 시작을 기다리는 장면이나 단서를 얻는 장면이 끝나면 동공을 다시 봉인하고, 봉인되면 다음 스테이지를 연다. 남은 스테이지가 없으면 빈 채로 둔다.
        /// _reward의 상태와 _stages를 사용하며, _isSealing, 동공, 스테이지를 바꾼다.
        /// </summary>
        private void PrepareNext()
        {
            if (_reward.IsPlaying || _stageIndex + 1 >= _stages.Length) return;
            if (_isSealing)
            {
                OpenStage(_stageIndex + 1);
                return;
            }
            _isSealing = true;
            _reward.Reseal();
        }

        /// <summary>
        /// 스테이지 하나를 처음부터 시작한다.
        /// index와 _stages를 사용하며, _cleared, _isSealing, _stageIndex, _board, 긋는 중인 선을 바꾸고 그림을 새로 만든다.
        /// </summary>
        private void OpenStage(int index)
        {
            _cleared = false;
            _isSealing = false;
            _stageIndex = index;
            _board = new IrisStrokeBoard(_stages[index]);
            _pending.Clear();
            _progress = 0f;
            _drag.Cancel();
            _dragsNext = false;
            _view.Build(_board);
        }

        /// <summary>
        /// 화면 좌표를 홍채 중심 기준 자리로 바꾼다.
        /// screen과 _camera, _view의 위치를 사용하며, 홍채 중심 기준 좌표를 반환한다.
        /// </summary>
        private Vector2 PointerOnIris(Vector2 screen) => _view.transform.InverseTransformPoint(_camera.ScreenToWorldPoint(screen));

        /// <summary>
        /// 왼쪽 버튼으로 선을 긋고 오른쪽 버튼으로 되돌린다. 누른 곳까지 저절로 그어지는 동안에는 다 그어진 뒤부터 마우스를 따라간다.
        /// mouse의 자리와 버튼, _grabRadius를 사용하며, _drag와 _dragsNext, _pending, _board의 선, 막힌 그림을 바꾼다.
        /// </summary>
        private void ReadMouse(Mouse mouse)
        {
            Vector2 pointer = PointerOnIris(mouse.position.ReadValue());
            if (mouse.rightButton.wasPressedThisFrame)
            {
                _drag.Cancel();
                _dragsNext = false;
                StepBack();
                return;
            }
            if (mouse.leftButton.wasPressedThisFrame)
            {
                _drag.Cancel();
                FinishDrawing();
                // 선 끝 가까이를 눌렀으면 누른 자리로 건너뛰지 않고 선 끝을 잡은 것으로 본다.
                if (Vector2.Distance(pointer, _view.SpotPosition(_board.Head)) > _grabRadius) Click(_view.SpotAt(pointer, _pickRadius));
                _dragsNext = true;
            }
            if (!mouse.leftButton.isPressed)
            {
                _drag.End();
                _dragsNext = false;
            }
            else if (_drag.IsActive)
            {
                bool wasPushing = _drag.IsPushing;
                _drag.Move(pointer);
                // 마우스를 동공에 둔 채 있어도 한 번만 막는다.
                if (_drag.IsPushing && !wasPushing) _view.Block();
            }
            else if (_dragsNext && _pending.Count == 0)
            {
                _drag.Begin(_board, _view, pointer);
                _dragsNext = false;
            }
        }

        /// <summary>
        /// 누른 갈림길로 선을 긋거나 거기까지 지운다. 점을 덜 모은 채 동공을 누르면 막는다. 멈출 수 없는 자리는 눌리지 않는다.
        /// 갈림길 번호 spot(없으면 -1)과 _board를 사용하며, 선과 _pending을 바꾼다.
        /// </summary>
        private void Click(int spot)
        {
            if (_board.IsSolved || spot < 0 || !_board.IsStop(spot)) return;
            if (_board.IsOwn(spot)) _board.CutTo(spot);
            else if (spot == _board.Pupil && _board.CanReachPupil && !_board.IsPupilOpen) _view.Block();
            else _board.FindStraight(spot, _pending);
        }

        /// <summary>
        /// 선을 바로 앞의 멈출 수 있는 자리까지 되돌린다. 시작점이거나 긋던 선이 동공에 닿으면 아무 일도 하지 않는다.
        /// _board의 선을 사용하며, 그 자리 뒤를 지운다.
        /// </summary>
        private void StepBack()
        {
            FinishDrawing();
            if (_board.IsSolved || _board.Path.Count < 2) return;
            int at = _board.Path.Count - 2;
            while (!_board.IsStop(_board.Path[at])) at--;
            _board.CutTo(_board.Path[at]);
        }

        /// <summary>
        /// 긋는 중인 선을 지난 시간만큼 잇는다. 갈림길에 닿을 때마다 판에 그은 것으로 적는다.
        /// 지난 시간 seconds와 _drawSpeed를 사용하며, _progress, _pending, _board의 선을 바꾼다.
        /// </summary>
        private void Draw(float seconds)
        {
            if (_pending.Count == 0) return;
            _progress += seconds * _drawSpeed;
            while (_progress >= 1f && _pending.Count > 0)
            {
                _board.Extend(_pending[0]);
                _pending.RemoveAt(0);
                _progress -= 1f;
            }
            if (_pending.Count == 0) _progress = 0f;
        }

        /// <summary>
        /// 긋는 중인 선을 바로 끝까지 잇는다.
        /// _pending을 사용하며, _board의 선에 모두 더하고 _pending과 _progress를 비운다.
        /// </summary>
        private void FinishDrawing()
        {
            foreach (int index in _pending) _board.Extend(index);
            _pending.Clear();
            _progress = 0f;
        }
    }
}
