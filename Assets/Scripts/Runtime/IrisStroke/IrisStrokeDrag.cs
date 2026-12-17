using System;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 누른 채 움직이는 마우스를 따라 선 끝을 길 위로 옮긴다. 마우스가 길에서 조금 벗어나거나 모서리를 안쪽으로 돌아도 가장 가까운 길을 따라가고, 온 길로 되돌아가면 선을 지운다.
    /// 마우스가 길에서 멀어지면 선은 그 자리에 멈춰 있다가, 다시 가까이 오면 이어진다.
    /// </summary>
    [Serializable]
    public class IrisStrokeDrag
    {
        private const int NONE = -1;
        // 마우스가 한 프레임에 지나간 길을 이 간격으로 나눠 따라가, 빨리 움직여도 갈림길을 건너뛰지 않게 한다.
        private const float POINTER_STEP = 0.08f;
        private const int MAX_POINTER_STEPS = 200;
        // 한 걸음에서 지날 수 있는 갈림길 수
        private const int MAX_LINKS = 8;
        // 두 길의 거리 차이가 이보다 작으면 같은 거리로 본다
        private const float SAME_DISTANCE = 1e-4f;
        // 짧은 길에서는 갈림길에 붙는 거리를 길 길이의 이 비율까지로 줄인다
        private const float MAX_SNAP_RATIO = 0.4f;

        [Tooltip("마우스가 길에서 이만큼 떨어져도 선이 따라온다")]
        [SerializeField, Min(0.05f)] private float _followDistance = 0.5f;
        [Tooltip("온 길로 되돌아가며 지울 때 마우스가 길에서 떨어져도 되는 거리. 작을수록 실수로 덜 지워진다")]
        [SerializeField, Min(0.05f)] private float _eraseDistance = 0.35f;
        [Tooltip("마우스가 갈림길에 이만큼 가까워지면 선이 갈림길에 붙는다")]
        [SerializeField, Min(0.01f)] private float _snapDistance = 0.2f;
        [Tooltip("모서리를 안쪽으로 돌 때, 다음 길이 지금 길보다 이만큼 더 가까우면 꺾은 것으로 본다")]
        [SerializeField, Min(0f)] private float _cornerMargin = 0.05f;

        private IrisStrokeBoard _board;
        private IrisStrokeView _view;
        private Vector2 _pointer;

        /// <summary>마우스로 긋는 중인지</summary>
        public bool IsActive { get; private set; }
        /// <summary>선 끝이 향하는 갈림길. 갈림길에 멈춰 있으면 -1이다</summary>
        public int Target { get; private set; } = NONE;
        /// <summary>Target으로 가는 길을 간 정도 (0~1)</summary>
        public float Progress { get; private set; }
        /// <summary>점을 덜 모은 채 마우스가 입구 길의 절반을 넘어 동공에 들어가려 하는지. 마우스가 입구에서 물러날 때까지 켜져 있다</summary>
        public bool IsPushing { get; private set; }

        /// <summary>
        /// 마우스로 긋기 시작한다.
        /// 판 board, 그림 view, 홍채 중심 기준 마우스 자리 pointer를 사용하며, 긋는 상태를 처음으로 바꾼다.
        /// </summary>
        public void Begin(IrisStrokeBoard board, IrisStrokeView view, Vector2 pointer)
        {
            _board = board;
            _view = view;
            _pointer = pointer;
            IsActive = true;
            Clear();
            Follow(pointer);
        }

        /// <summary>
        /// 마우스가 지나간 길을 따라 선을 잇거나 지운다.
        /// 홍채 중심 기준 마우스 자리 pointer를 사용하며, 판의 선과 Target, Progress, _pointer, IsPushing을 바꾼다.
        /// </summary>
        public void Move(Vector2 pointer)
        {
            int steps = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(_pointer, pointer) / POINTER_STEP), 1, MAX_POINTER_STEPS);
            Vector2 from = _pointer;
            for (int i = 1; i <= steps && !_board.IsSolved; i++) Follow(Vector2.Lerp(from, pointer, i / (float)steps));
            _pointer = pointer;
            IsPushing = PushesPupil(pointer);
        }

        /// <summary>
        /// 긋기를 끝낸다. 다음 갈림길까지 반을 넘겼으면 마저 잇고, 아니면 앞 갈림길로 물린다.
        /// Target과 Progress를 사용하며, 판의 선과 긋는 상태를 바꾼다.
        /// </summary>
        public void End()
        {
            if (IsActive && Target != NONE && Progress >= 0.5f) _board.Extend(Target);
            Cancel();
        }

        /// <summary>
        /// 갈림길 사이에 걸친 선을 버리고 긋기를 바로 멈춘다.
        /// 입력값은 없으며, 긋는 상태를 비운다.
        /// </summary>
        public void Cancel()
        {
            IsActive = false;
            IsPushing = false;
            Clear();
        }

        /// <summary>
        /// 선 끝이 닫힌 동공의 입구 앞에 있고 마우스가 동공 쪽으로 들어왔는지 확인한다.
        /// 마우스 자리 pointer와 판의 선을 사용하며, 들어가려 하면 true를 반환한다.
        /// </summary>
        private bool PushesPupil(Vector2 pointer)
        {
            if (_board.IsPupilOpen || !_board.CanReachPupil) return false;
            float t = _view.NearestOnLink(_board.Head, _board.Pupil, _view.OutsidePupil(pointer), out float distance);
            return t > 0.5f && distance < _followDistance;
        }

        /// <summary>
        /// 선 끝을 마우스에서 가장 가까운 길 위로 옮긴다. 갈림길을 지나면 이어서 다음 길을 본다.
        /// 마우스 자리 pointer와 거리 설정을 사용하며, 판의 선과 Target, Progress를 바꾼다.
        /// </summary>
        private void Follow(Vector2 pointer)
        {
            pointer = _view.OutsidePupil(pointer);
            for (int i = 0; i < MAX_LINKS && !_board.IsSolved; i++)
            {
                int head = _board.Head;
                float headDistance = Vector2.Distance(pointer, _view.SpotPosition(head));
                int best = NONE;
                float bestT = 0f;
                float bestDistance = headDistance;
                foreach (int next in _board.Links(head))
                {
                    if (!_board.CanEnter(next)) continue;
                    float t = _view.NearestOnLink(head, next, pointer, out float distance);
                    if (distance >= bestDistance - SAME_DISTANCE) continue;
                    best = next;
                    bestT = t;
                    bestDistance = distance;
                }

                bool isBack = false;
                if (_board.Path.Count > 1)
                {
                    int previous = _board.Path[_board.Path.Count - 2];
                    _view.NearestOnLink(head, previous, pointer, out float distance);
                    if (distance < bestDistance - SAME_DISTANCE)
                    {
                        best = previous;
                        bestDistance = distance;
                        isBack = true;
                    }
                }

                int corner = FindCorner(head, pointer, out float cornerDistance);
                if (corner != NONE && cornerDistance < Mathf.Min(bestDistance - _cornerMargin, _followDistance))
                {
                    Enter(corner);
                    continue;
                }
                // 마우스가 길에서 멀면 선을 그대로 둔다.
                if (bestDistance > (isBack ? _eraseDistance : _followDistance)) return;
                if (best == NONE)
                {
                    Clear();
                    return;
                }

                Vector2 end = _view.LinkPosition(head, best, 1f);
                float snap = Mathf.Min(_snapDistance, MAX_SNAP_RATIO * Vector2.Distance(_view.LinkPosition(head, best, 0f), end));
                if (isBack)
                {
                    Clear();
                    if (headDistance <= snap) return;
                    _board.CutTo(best);
                    continue;
                }
                if (bestT < 1f && Vector2.Distance(pointer, end) > snap)
                {
                    Target = best;
                    Progress = bestT;
                    return;
                }
                Enter(best);
            }
        }

        /// <summary>
        /// 한 갈림길 너머의 길 가운데 마우스에서 가장 가까운 것을 찾는다. 마우스가 갈림길까지 가지 않고 모서리를 안쪽으로 돌 때 쓴다.
        /// 선 끝 head와 마우스 자리 pointer를 사용하며, 그 길로 가려면 먼저 지날 갈림길(없으면 -1)을 반환하고 거리를 distance에 담는다. 선은 바꾸지 않는다.
        /// </summary>
        private int FindCorner(int head, Vector2 pointer, out float distance)
        {
            int corner = NONE;
            distance = float.MaxValue;
            foreach (int next in _board.Links(head))
            {
                if (next == _board.Pupil || !_board.CanEnter(next)) continue;
                // 지난 점과 자리도 규칙에 들어가므로 실제로 그어 보고 되돌린다.
                _board.Extend(next);
                foreach (int beyond in _board.Links(next))
                {
                    if (!_board.CanEnter(beyond)) continue;
                    float t = _view.NearestOnLink(next, beyond, pointer, out float away);
                    if (t <= 0f || away >= distance) continue;
                    corner = next;
                    distance = away;
                }
                _board.CutTo(head);
            }
            return corner;
        }

        /// <summary>
        /// 선을 갈림길까지 잇는다.
        /// index를 사용하며, 판의 선과 Target, Progress를 바꾼다.
        /// </summary>
        private void Enter(int index)
        {
            _board.Extend(index);
            Clear();
        }

        /// <summary>
        /// 선 끝을 마지막 갈림길에 둔다.
        /// 입력값은 없으며, Target과 Progress를 비운다.
        /// </summary>
        private void Clear()
        {
            Target = NONE;
            Progress = 0f;
        }
    }
}
