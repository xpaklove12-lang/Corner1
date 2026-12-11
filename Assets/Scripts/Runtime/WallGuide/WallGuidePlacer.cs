using System.Collections.Generic;

using UnityEngine;
using UnityEngine.InputSystem;

namespace EyeMaze
{
    /// <summary>
    /// 마우스로 시선이 걸을 길을 그린다. 그린 길 위의 칸을 누르면 그 뒤를 지우고 거기서부터 이어 그리고, 누른 채 끌면 이웃 칸으로 한 칸씩 잇는다.
    /// 바로 앞 칸으로 되돌아가면 한 칸 지우고, 오른쪽 버튼은 출발 자리만 남기고 모두 지운다. 실이 없거나 문이 잠겼으면 잇지 않고 까닭을 알린다.
    /// </summary>
    public class WallGuidePlacer : MonoBehaviour
    {
        /// <summary>한 프레임 동안 그리기에서 일어난 일</summary>
        public enum Result { None, Changed, NoThread, DoorLocked }

        [Header("연결")]
        [SerializeField] private IrisMaze _maze;
        [SerializeField] private Camera _camera;

        private readonly List<int> _plan = new List<int>();
        private bool _drawing;
        // 같은 칸에서 거절 까닭을 거듭 알리지 않도록 마지막으로 거절한 칸을 기억한다.
        private int _refusedCell = -1;

        /// <summary>출발 자리부터 그린 칸 목록</summary>
        public IReadOnlyList<int> Plan => _plan;
        /// <summary>그린 길이 바뀔 때마다 늘어나는 번호</summary>
        public int Version { get; private set; }

        /// <summary>
        /// 그린 길을 지우고 출발 자리만 남긴다. start를 사용하며, 그린 길과 그리는 중인지, Version을 바꾼다.
        /// </summary>
        public void ResetPlan(int start)
        {
            _plan.Clear();
            _plan.Add(start);
            _drawing = false;
            _refusedCell = -1;
            Version++;
        }

        /// <summary>
        /// 그리던 것을 멈춘다. 입력값은 없으며, 그리는 중인지를 끈다.
        /// </summary>
        public void Cancel() => _drawing = false;

        /// <summary>
        /// 마우스 입력으로 길을 고친다. board로 이을 수 있는지 보고, view로 마우스가 가리키는 칸을 찾는다.
        /// board, view, 마우스 상태를 사용하며, 그린 길과 Version을 바꾸고 이 프레임에 일어난 일을 반환한다.
        /// </summary>
        public Result Tick(WallGuideBoard board, WallGuideBoardView view)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return Result.None;
            if (mouse.rightButton.wasPressedThisFrame && _plan.Count > 1)
            {
                ResetPlan(_plan[0]);
                GameSound.Play(SoundCue.FingerTap, 0.3f);
                return Result.Changed;
            }
            if (!mouse.leftButton.isPressed)
            {
                _drawing = false;
                _refusedCell = -1;
                return Result.None;
            }
            if (!TryPointerLocal(out Vector3 local) || !view.CellAt(local, out int cell)) return Result.None;
            if (mouse.leftButton.wasPressedThisFrame) return Grab(cell);
            if (!_drawing || cell == _plan[_plan.Count - 1]) return Result.None;
            // 바로 앞 칸으로 되돌아가면 마지막 칸을 지운다.
            if (_plan.Count > 1 && cell == _plan[_plan.Count - 2])
            {
                _plan.RemoveAt(_plan.Count - 1);
                return Changed(0.15f);
            }
            WallGuideBoard.Refusal refusal = board.CanExtend(_plan, cell);
            if (refusal == WallGuideBoard.Refusal.None)
            {
                _plan.Add(cell);
                return Changed(0.25f);
            }
            if (cell == _refusedCell) return Result.None;
            _refusedCell = cell;
            if (refusal == WallGuideBoard.Refusal.NoThread) return Result.NoThread;
            return refusal == WallGuideBoard.Refusal.DoorLocked ? Result.DoorLocked : Result.None;
        }

        /// <summary>
        /// 그린 길 위의 칸을 눌렀을 때 그 뒤를 지우고 거기서부터 이어 그리기 시작한다. 길 밖의 칸을 누르면 아무 일도 하지 않는다.
        /// cell을 사용하며, 그린 길과 그리는 중인지를 바꾸고 이 프레임에 일어난 일을 반환한다.
        /// </summary>
        private Result Grab(int cell)
        {
            int index = _plan.IndexOf(cell);
            if (index < 0) return Result.None;
            _drawing = true;
            if (index == _plan.Count - 1) return Result.None;
            _plan.RemoveRange(index + 1, _plan.Count - index - 1);
            return Changed(0.2f);
        }

        /// <summary>
        /// 길이 바뀐 것을 알리고 손끝 소리를 낸다. volume을 사용하며, Version과 거절한 칸을 바꾸고 Result.Changed를 반환한다.
        /// </summary>
        private Result Changed(float volume)
        {
            Version++;
            _refusedCell = -1;
            GameSound.Play(SoundCue.FingerTap, volume);
            return Result.Changed;
        }

        /// <summary>
        /// 마우스가 가리키는 자리를 미로 기준 좌표로 바꾼다. 마우스 위치, _camera, _maze를 사용하며, 바꾸었으면 true를 반환하고 local에 좌표를 넣는다.
        /// </summary>
        private bool TryPointerLocal(out Vector3 local)
        {
            local = Vector3.zero;
            Vector2 frame = CameraAspectFit.ScreenToFrame01(Mouse.current.position.ReadValue());
            Ray ray = _camera.ViewportPointToRay(frame);
            var plane = new Plane(_maze.transform.forward, _maze.transform.position);
            if (!plane.Raycast(ray, out float distance)) return false;
            local = _maze.transform.InverseTransformPoint(ray.GetPoint(distance));
            local.z = 0f;
            return true;
        }
    }
}
