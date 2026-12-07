using System.Collections.Generic;

using UnityEngine;

using Mode = EyeMaze.EyeMazeDirector.Mode;

namespace EyeMaze
{
    /// <summary>
    /// 기억 파편 줍기를 맡는다. 시선이 닿은 파편 줍기, 층 맞추기 퍼즐, 줍고 난 뒤 처리(조사 글, 파편 계기, 뒤에 나타나는 파편), 파편 요약이다.
    /// </summary>
    public class FragmentPickup
    {
        /// <summary>파편을 주웠을 때의 계기. 뒤에 파편 플래그가 붙는다</summary>
        public const string TRIGGER_PICKUP = "pickup:";

        private readonly EncounterContext _ctx;
        // 시선이 칸을 벗어날 때까지 줍지 않는 새로 나타난 파편
        private readonly List<MemoryFragment> _pickupWait = new List<MemoryFragment>();
        // 읽는 중인 새 파편
        private MemoryFragment _pickedFragment;
        // 층 맞추기 퍼즐을 열어 둔 파편, 다 맞춘 퍼즐 안에서 파편 글을 읽는 중인지
        private MemoryFragment _puzzleFragment;
        private bool _puzzleReading;
        // 파편을 주워 글이 다 끝나면 길을 바꿔야 하는지
        private bool _mazeChangePending;

        /// <summary>
        /// 파편을 다룰 묶음을 받아 만든다.
        /// ctx를 사용하며, 다룰 대상을 정한다.
        /// </summary>
        public FragmentPickup(EncounterContext ctx) => _ctx = ctx;

        private EncounterState S => _ctx.State;
        private GazeCursor Cursor => _ctx.Cursor;

        /// <summary>지금 케이스의 파편만 (다른 손님의 파편 묶음은 꺼져 있음)</summary>
        public MemoryFragment[] All => _ctx.Maze != null ? _ctx.Maze.GetComponentsInChildren<MemoryFragment>(false) : new MemoryFragment[0];

        /// <summary>파편의 층 맞추기 퍼즐이 열려 있는지</summary>
        public bool IsPuzzleOpen => _puzzleFragment != null;

        /// <summary>다 맞춘 퍼즐 안에서 파편 글을 읽는 중인지</summary>
        public bool PuzzleReading => _puzzleReading;

        /// <summary>
        /// 시선이 움직인 뒤 시선이 있는 칸의 파편을 줍는다. 퍼즐이 붙은 온전한 구슬 파편은 퍼즐을 열고, Play 모드에서는 주운 뒤 처리를 바로 한다.
        /// 시선 위치와 파편들을 사용하며, 파편의 수집 상태와 ApplyPickup이 바꾸는 상태를 바꾼다.
        /// </summary>
        public void CheckFragment()
        {
            if (S.Mode != Mode.Gaze || Cursor == null) return;
            Vector3 pos = Cursor.LocalPos;
            IrisMaze maze = _ctx.Maze;
            // 시선이 벗어난 칸의 새 파편은 다시 주울 수 있게 한다
            if (_pickupWait.Count > 0) ReleasePickupWait();
            foreach (MemoryFragment f in All)
            {
                if (f.Collected || f.Ring != Cursor.Ring || f.WorldSector != Cursor.Sector) continue;
                // 동공으로 파고드는 동안 지나가는 다음 깊이의 파편은 줍지 않는다.
                if (!maze.InDepth(f.Ring)) continue;
                if (Vector3.Distance(pos, maze.CellLocal(f.Ring, f.WorldSector)) > maze.RingWidth * 0.55f) continue;
                // 새로 나타난 파편은 시선이 그 칸을 벗어났다 다시 들어올 때 줍는다
                if (_pickupWait.Contains(f)) continue;
                // 층 맞추기 퍼즐이 붙은 파편은 퍼즐을 풀어야 줍는다. 조각은 힘이 약해 퍼즐 없이 줍고, 온전한 구슬만 퍼즐을 연다.
                if (Application.isPlaying && f.Puzzle != null && !f.Puzzle.IsSolved && _ctx.Inventory.CluePortion(f.Flag) >= 1f)
                {
                    OpenPuzzle(f);
                    return;
                }
                // 다 읽은 뒤 새로 이야기를 꺼낼 수 있게 된 문을 알 수 있게 줍기 전의 상태를 기억한다.
                if (Application.isPlaying)
                {
                    _ctx.Gates.CaptureReadyGates();
                    _pickedFragment = f;
                }
                f.Collected = true;
                if (Application.isPlaying) ApplyPickup(f);
            }
        }

        /// <summary>
        /// 파편 글을 다 읽었을 때 미로를 다시 만들고 주운 파편의 계기를 넘긴다. 입력이 읽기를 끝내면 부른다.
        /// 입력값은 없으며, 읽기 상태, 미로의 벽, 기다리는 계기를 바꾼다.
        /// </summary>
        public void FinishReading()
        {
            S.Reading = false;
            _ctx.Explorer.RespawnMaze();
            FinishFragmentRead();
        }

        /// <summary>
        /// 파편의 층 맞추기 퍼즐을 파편 자리에서 연다. 여는 동안 시선을 멈추고 감춘다.
        /// f(퍼즐이 붙은 파편)를 사용하며, _puzzleFragment, 속도, 밀려남, 시선 표시, 퍼즐 상태를 바꾼다.
        /// </summary>
        private void OpenPuzzle(MemoryFragment f)
        {
            _puzzleFragment = f;
            _ctx.Halt();
            _ctx.StopBump();
            Cursor.Visible = false;
            f.Puzzle.Open(OnPuzzleSolved, OnPuzzleClosed, f.transform.position, f.Tint);
        }

        /// <summary>
        /// 층 맞추기 퍼즐을 다 맞춘 뒤 확대된 채로 그 파편을 줍는다. 파편 글이 대화 칸에 뜨고, 다 끝나면 TickPuzzleReading이 퍼즐을 닫는다.
        /// _puzzleFragment를 사용하며, _puzzleReading, 파편 수집 상태와 ApplyPickup이 바꾸는 상태를 바꾼다.
        /// </summary>
        private void OnPuzzleSolved()
        {
            MemoryFragment f = _puzzleFragment;
            if (f == null) return;
            _ctx.Gates.CaptureReadyGates();
            _pickedFragment = f;
            f.Collected = true;
            ApplyPickup(f);
            _puzzleReading = true;
        }

        /// <summary>
        /// 다 맞춘 퍼즐 안에서 파편 글과 혼잣말을 읽는 중이면, 남은 글과 파편 계기가 없고 대화 칸이 비었을 때 퍼즐을 닫아 눈동자 안이 파편에서 빠져나오게 한다.
        /// _puzzleReading, 조사 글 차례, 기다리는 계기, 대화 칸 글, 모드를 사용하며, _puzzleReading과 퍼즐 단계를 바꾼다.
        /// </summary>
        public void TickPuzzleReading()
        {
            if (!_puzzleReading || _ctx.Messages.HasQueuedLines || !string.IsNullOrEmpty(S.Message) || S.Mode != Mode.Gaze) return;
            // 파편 글 뒤의 혼잣말(파편 계기)이 아직 나오지 않았으면 기다린다.
            if (_ctx.Triggers.HasPendingPickup) return;
            _puzzleReading = false;
            if (_puzzleFragment != null) _puzzleFragment.Puzzle.Close();
        }

        /// <summary>
        /// 주운 파편의 글, 혼잣말, 퍼즐이 모두 끝나고 미로를 걷는 상태가 되면 길을 바꾼다.
        /// _mazeChangePending과 상황 판단을 사용하며, _mazeChangePending과 RespawnMaze가 바꾸는 상태를 바꾼다.
        /// </summary>
        public void TickMazeChange()
        {
            if (!_mazeChangePending || S.Mode != Mode.Gaze || S.InAbyss || IsPuzzleOpen) return;
            if (_ctx.Triggers.HasPendingPickup || _ctx.Judge.TextHoldsMaze || _ctx.Judge.IsBlinking || _ctx.Judge.DivePlaying
                || _ctx.Keys.Pending || _ctx.Combine.IsCombining) return;
            _mazeChangePending = false;
            _ctx.Explorer.RespawnMaze();
        }

        /// <summary>
        /// 층 맞추기 퍼즐이 닫힌 뒤 처리한다. 풀었으면 이미 주운 상태라 시선만 되돌리고, 그만뒀으면 시선이 칸을 벗어났다 다시 들어올 때 다시 열리게 한다.
        /// solved와 _puzzleFragment를 사용하며, _puzzleFragment, 시선 표시, _pickupWait를 바꾼다.
        /// </summary>
        private void OnPuzzleClosed(bool solved)
        {
            MemoryFragment f = _puzzleFragment;
            _puzzleFragment = null;
            if (S.Mode == Mode.Gaze) Cursor.Visible = true;
            if (f == null || solved) return;
            _pickupWait.Add(f);
        }

        /// <summary>
        /// 새로 주운 파편의 파편 계기를 기다리는 줄에 넣는다. 이 파편으로 새로 이야기를 꺼낼 수 있게 된 문이 있으면 안내를 붙이게 한다.
        /// _pickedFragment와 줍기 전의 문 상태를 사용하며, _pickedFragment, 문 안내 표시, 기다리는 계기를 바꾼다.
        /// </summary>
        private void FinishFragmentRead()
        {
            MemoryFragment f = _pickedFragment;
            _pickedFragment = null;
            if (f == null) return;
            _ctx.Triggers.GateHintPending = _ctx.Gates.TakeNewReadyGate();
            _ctx.Triggers.Queue(TRIGGER_PICKUP + f.Flag);
        }

        /// <summary>
        /// 시선이 칸을 벗어난 새로 나타난 파편을 다시 주울 수 있게 한다.
        /// 시선 칸과 _pickupWait를 사용하며, _pickupWait에서 시선이 없는 칸의 파편을 뺀다.
        /// </summary>
        private void ReleasePickupWait()
        {
            _pickupWait.RemoveAll(f => f == null || f.Ring != Cursor.Ring || f.WorldSector != Cursor.Sector);
        }

        /// <summary>
        /// 파편을 주운 뒤 처리를 바로 한다. 이 파편 뒤에 나타나는 파편, 기억의 자리 표시, 조사 글, 조합 안내, 파편 계기를 처리하고 단서가 들어왔다고 알린다.
        /// f와 기억의 자리 색 설정을 사용하며, 추가 파편 표시, 파편의 기억의 자리 표시, 조사 글 차례, 기다리는 계기를 바꾼다.
        /// </summary>
        private void ApplyPickup(MemoryFragment f)
        {
            ShowFragmentsAfter(f.Flag);
            f.MarkSeen(_ctx.Setup.SeenMarkColor);
            _ctx.Messages.QueueInvestigation(f.Text);
            _ctx.Combine.QueueHint();
            FinishFragmentRead();
            _ctx.Inventory.NotifyAdded(f.Flag);
            _mazeChangePending = true;
        }

        /// <summary>
        /// _appearAfter가 flag인 지금 손님의 파편을 미로에 나타낸다. 시선이 서 있는 칸에 나타난 파편은 시선이 그 칸을 벗어날 때까지 줍지 않는다.
        /// flag와 지금 손님을 사용하며, 파편의 활성 상태와 _pickupWait를 바꾼다.
        /// </summary>
        private void ShowFragmentsAfter(string flag)
        {
            ClientCase c = _ctx.Client.ActiveCase;
            if (c == null || string.IsNullOrEmpty(flag)) return;
            foreach (MemoryFragment f in c.Fragments())
            {
                if (f.AppearAfter != flag || f.gameObject.activeSelf) continue;
                f.Appear();
                // 나타난 파편과 자리를 Console에 남겨, 미로에서 보이지 않을 때 원인을 찾을 수 있게 한다.
                Debug.Log($"[파편] '{f.Title}' 나타남 (고리 {f.Ring}, 칸 {f.WorldSector}, 켜짐 {f.gameObject.activeInHierarchy})", f);
                if (f.Ring == Cursor.Ring && f.WorldSector == Cursor.Sector) _pickupWait.Add(f);
            }
        }

        /// <summary>
        /// 만남을 다시 시작할 때 읽는 중이던 파편을 잊는다.
        /// 입력값은 없으며, _pickedFragment와 _mazeChangePending을 바꾼다.
        /// </summary>
        public void ForgetPicked()
        {
            _pickedFragment = null;
            _mazeChangePending = false;
        }

        /// <summary>
        /// 만남을 다시 시작할 때 지금 손님 파편을 모두 줍지 않은 상태로 되돌린다.
        /// 활성화된 파편들을 사용하며, 파편의 수집 상태를 바꾼다.
        /// </summary>
        public void UncollectAll()
        {
            foreach (MemoryFragment f in All) f.Collected = false;
        }

        /// <summary>
        /// 지금 손님 파편에 붙은 층 맞추기 퍼즐을 콜백 없이 닫고 처음 어긋난 상태로 되돌린다.
        /// 지금 손님과 _puzzleFragment를 사용하며, 퍼즐 상태, _puzzleFragment, 시선 표시를 바꾼다.
        /// </summary>
        public void ResetPuzzles()
        {
            _puzzleReading = false;
            if (_puzzleFragment != null)
            {
                _puzzleFragment.Puzzle.ResetState();
                _puzzleFragment = null;
                if (Cursor != null && S.Mode == Mode.Gaze) Cursor.Visible = true;
            }
            ClientCase c = _ctx.Client.ActiveCase;
            if (c == null) return;
            foreach (MemoryFragment f in c.Fragments())
                if (f.Puzzle != null) f.Puzzle.ResetState();
        }

        /// <summary>
        /// 지금 손님 파편의 회상 본 상태를 지우고, _appearAfter가 있는 파편은 줍지 않은 상태로 숨긴다. 숨기기는 Play 중에만 한다.
        /// 지금 손님을 사용하며, 파편의 회상 본 상태, 수집 상태, 활성 상태와 _pickupWait를 바꾼다.
        /// </summary>
        public void ResetFlashbackFragments()
        {
            _pickupWait.Clear();
            ClientCase c = _ctx.Client.ActiveCase;
            if (c == null) return;
            foreach (MemoryFragment f in c.Fragments())
            {
                f.ClearSeen();
                if (string.IsNullOrEmpty(f.AppearAfter)) continue;
                f.Collected = false;
                if (Application.isPlaying) f.Hide();
            }
        }
    }
}
