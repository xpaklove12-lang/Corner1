using System.Linq;

using UnityEngine;
using UnityEngine.Localization;

using Mode = EyeMaze.EyeMazeDirector.Mode;

namespace EyeMaze
{
    /// <summary>
    /// 눈 미로 들여다보기를 맡는다. 들여다보기 시작과 끝, 미로 스테이지, 미로 다시 만들기, 상처 단계, 숨은 벽, 잠긴 문 막힘, 깜빡임 시간이다.
    /// 눈과 미로가 없는 씬에서는 미로 스테이지에 들어가지 않는다.
    /// </summary>
    public class MazeExplorer
    {
        private static readonly LocalizedString GazeOffText = new LocalizedString(LocText.UI, "msg.gaze_off");
        // 들여다보기를 시작할 때. {name}은 손님 이름
        private static readonly LocalizedString GazeOnText = new LocalizedString(LocText.UI, "msg.gaze_on");
        private static readonly LocalizedString RespawnText = new LocalizedString(LocText.UI, "msg.respawn");

        /// <summary>잠긴 문에 막힌 것을 기다리는 줄에 넣을 때 쓰는 내부 표시. 꺼낼 때 gate나 gate_wait로 바뀐다</summary>
        public const string PENDING_APPROACH = "approach:";

        private readonly EncounterContext _ctx;
        // 지난 프레임에 의심이 풀려 있었는지. 풀리는 순간 숨은 벽을 번쩍이는 데 쓴다.
        private bool _doubtWasCleared;
        // 테스트용으로 정한 상처 단계. 음수면 주운 파편 수를 따른다.
        private int _stageOverride = -1;
        // 잠긴 문에 마지막으로 막힌 뒤 지난 시간
        private float _gateIdleT;

        /// <summary>
        /// 미로를 다룰 묶음을 받아 만든다.
        /// ctx를 사용하며, 다룰 대상을 정한다.
        /// </summary>
        public MazeExplorer(EncounterContext ctx) => _ctx = ctx;

        private EncounterState S => _ctx.State;
        private IrisMaze Maze => _ctx.Maze;
        private GazeCursor Cursor => _ctx.Cursor;

        /// <summary>시선이 있는 층</summary>
        public MazeLayer CursorLayer => Maze != null && Cursor != null ? Maze.GetLayer(Maze.LayerOfRing(Cursor.Ring)) : null;

        /// <summary>
        /// 눈을 들여다보기 시작하거나 시선을 거둔다. 심연과 엔딩 중에는 거둘 수 없다.
        /// 지금 모드를 사용하며, 모드와 시선 표시, 문구를 바꾼다.
        /// </summary>
        public void ToggleGaze()
        {
            if (S.Mode == Mode.Ending) return;
            if (S.Mode == Mode.Gaze && S.InAbyss) { S.Message = _ctx.Client.AbyssText; return; }
            if (S.Mode == Mode.Gaze) { ExitGaze(LocText.Get(GazeOffText)); return; }
            if (!_ctx.Judge.CanGaze) return;
            EnterGaze();
            S.Message = LocText.Get(GazeOnText, ("name", LocText.Name(_ctx.Client.Name)));
        }

        /// <summary>
        /// 눈을 들여다보는 모드로 바꾸고 시선을 보인다.
        /// 입력값은 없으며, 모드, 걸음 상태, 시선 표시를 바꾼다.
        /// </summary>
        private void EnterGaze()
        {
            S.Mode = Mode.Gaze;
            if (_ctx.Movement != null) _ctx.Movement.ResetSteps();
            if (Cursor != null) { Cursor.Visible = true; Cursor.Stretch = Vector2.zero; }
        }

        /// <summary>
        /// 시작 대화를 마치고 미로 스테이지를 시작한다. 이 뒤로는 대화가 미로 안의 계기로만 나온다.
        /// 눈과 미로가 없는 씬이면 아무것도 하지 않는다. 입력값은 없으며, 미로 스테이지 여부와 모드, 시선 표시를 바꾼다.
        /// </summary>
        public void StartMazeStage()
        {
            if (!_ctx.Judge.HasMaze)
            {
                Debug.LogWarning("[만남] 이 씬에는 눈과 미로가 없어 미로 스테이지를 시작하지 않는다.", _ctx.Setup.Owner);
                return;
            }
            S.MazeStage = true;
            EnterGaze();
            // 미로에 들어서면 미로 음악과 그 밑의 심장 소리를 깐다.
            GameSound.StartLoop(SoundLoop.MazeMusic);
            GameSound.StartLoop(SoundLoop.MazeHeartbeat);
        }

        /// <summary>
        /// 시작 대화 없이 지금 상담의 미로 스테이지를 바로 시작한다. 앞 씬에서 눈으로 파고들어 넘어왔을 때 쓴다.
        /// 입력값은 없으며, 대화 칸 문구를 비우고 미로 스테이지 여부와 모드, 시선 표시를 바꾼다.
        /// </summary>
        public void StartMazeNow()
        {
            S.Message = "";
            _ctx.Messages.Unread = false;
            StartMazeStage();
        }

        /// <summary>
        /// 미로 스테이지의 대화를 마치고 그 자리에서 미로를 다시 움직인다. 문을 계속 밀고 있어도 같은 문의 대화가 바로 다시 나오지 않게 한다.
        /// 입력값은 없으며, 모드와 속도, 잠긴 문에서 떨어져 있던 시간을 바꾼다.
        /// </summary>
        public void ResumeMaze()
        {
            S.Mode = Mode.Gaze;
            _ctx.Halt();
            _gateIdleT = 0f;
        }

        /// <summary>
        /// 다음 깊이로 파고든다. 파고드는 장면이 있으면 그 장면을 시작하고, 없는 씬이면 깊이를 바로 올려 시선을 새 깊이의 가장 바깥 칸에 두고 깜빡임 시간을 처음부터 센다.
        /// 동공에 닿았을 때와 깊이 문 앞 대화가 끝났을 때 부른다. 미로의 깊이와 시선의 칸을 사용하며, 파고드는 장면이나 미로의 깊이, 시선 위치, 깜빡임 시간을 바꾼다.
        /// </summary>
        public void DiveDeeper()
        {
            if (Maze == null || !Maze.HasDeeperDepth) return;
            if (_ctx.Dive != null) { _ctx.Dive.Begin(); return; }
            int sector = Cursor != null ? Cursor.Sector : 0;
            Maze.Depth = Maze.Depth + 1;
            if (Cursor != null) Cursor.SnapTo(Maze.DepthFirstRing, sector);
            if (_ctx.Blink != null) _ctx.Blink.RestartInterval();
        }

        /// <summary>
        /// 시선을 거두고 대화로 돌아온다.
        /// why(보여줄 문구)를 사용하며, 모드와 시선 표시, 읽기 상태, 밀려남을 바꾼다.
        /// </summary>
        public void ExitGaze(string why)
        {
            S.Reading = false;
            S.Mode = Mode.Talk;
            if (_ctx.Movement != null) _ctx.Movement.ResetSteps();
            if (Cursor != null) { Cursor.Visible = false; Cursor.Stretch = Vector2.zero; }
            S.Message = why;
            _ctx.StopBump();
        }

        /// <summary>
        /// 손님의 층 문 플래그와 홍채 무늬, 마지막 층 구조 씨앗을 미로에 알리고, generate가 켜져 있으면 그 손님의 시드로 미로를 새로 만든다.
        /// 문 플래그가 하나도 없는 손님은 미로에 들어가지 않는 대화만 하는 상담으로 보고 미로를 건드리지 않는다.
        /// c(손님)와 generate를 사용하며, 미로의 문 플래그 목록과 벽을 바꾼다.
        /// </summary>
        public void RebuildMaze(ClientCase c, bool generate)
        {
            if (c.GateFlags.Length == 0) return;
            Maze.SetGateFlags(c.GateFlags);
            // 손님의 홍채 무늬 장과, 그 장을 나눠 막을 단계 수(파편 수)를 미로에 알린다.
            Maze.SetPatternSheets(c.IrisPattern);
            Maze.ComplexityStages = c.Fragments().Count;
            Maze.SetLayerSeedPool(Maze.LayerCount - 1, c.LastLayerSeeds, c.LastLayerCells(Maze), c.AbyssGateAfterIndex);
            if (generate) Maze.Generate(c.MazeSeed);
        }

        /// <summary>
        /// 파편을 읽은 뒤 지금 시선이 있는 층을 뺀 나머지 층의 벽을 무작위로 새로 만든다. Play 중에는 바뀌는 모습을 파문 교차 전환으로 보여 준다.
        /// 지금 시선의 층을 사용하며, 미로의 벽과 문구, 깜빡임 컴포넌트의 벽 변화 연출을 바꾼다.
        /// </summary>
        public void RespawnMaze()
        {
            // 벽을 다시 만들지 않아도 읽은 파편 수만큼 상처 무늬를 새긴다.
            if (!_ctx.Setup.RespawnMazeAfterReading || Maze == null) { UpdateComplexityStage(); return; }
            int keep = Cursor != null ? Maze.LayerOfRing(Cursor.Ring) : -1;
            // 깜빡임이나 다른 벽 변화 연출과 겹치지 않을 때만 옛 벽을 잔상으로 남긴다.
            bool animate = _ctx.Blink != null && _ctx.Blink.CaptureRespawn(keep);
            Maze.Generate(Random.Range(1, 999999), keep);
            if (animate) _ctx.Blink.StartRespawnEffect();
            // 벽을 새로 만든 뒤에 단계를 올려야 모든 층의 새 상처가 금이 번지듯 새겨진다.
            UpdateComplexityStage();
            S.Message = LocText.Get(RespawnText);
        }

        /// <summary>
        /// 숨은 벽의 표시를 지금 의심 상태에 바로 맞춘다. 연출 없이 보이거나 숨긴다.
        /// 손님의 의심 상태를 사용하며, 미로의 HiddenWallAlpha와 _doubtWasCleared를 바꾼다.
        /// </summary>
        public void SyncHiddenWalls()
        {
            _doubtWasCleared = _ctx.Client.DoubtCleared;
            if (Maze != null) Maze.HiddenWallAlpha = _doubtWasCleared ? 1f : 0f;
        }

        /// <summary>
        /// 의심이 풀리면 숨은 벽을 번쩍이며 서서히 보이고, 다시 의심하면 서서히 숨긴다.
        /// dt와 손님의 의심 상태, 숨은 벽 표시 시간 설정을 사용하며, 미로의 숨은 벽 표시와 _doubtWasCleared를 바꾼다.
        /// </summary>
        public void TickHiddenWalls(float dt)
        {
            if (Maze == null) return;
            bool cleared = _ctx.Client.DoubtCleared;
            if (cleared && !_doubtWasCleared) Maze.FlashHiddenWalls();
            _doubtWasCleared = cleared;
            Maze.HiddenWallAlpha = Mathf.MoveTowards(Maze.HiddenWallAlpha, cleared ? 1f : 0f, dt / Mathf.Max(0.01f, _ctx.Setup.HiddenWallRevealSeconds));
        }

        /// <summary>
        /// 들여다보는 중에는 벽을 또렷하게, 대화 중에는 흐리게 보인다.
        /// 지금 모드와 대화 중 벽 투명도 설정을 사용하며, 미로의 벽 투명도를 바꾼다.
        /// </summary>
        public void ApplyWallAlpha()
        {
            if (Maze == null) return;
            float a = S.Mode == Mode.Gaze ? 1f : _ctx.Setup.TalkWallAlpha;
            if (!Mathf.Approximately(Maze.WallAlpha, a)) Maze.WallAlpha = a;
        }

        /// <summary>
        /// 지금 손님의 주운 파편 수(테스트로 정한 단계가 있으면 그 단계)를 미로의 복잡도 단계로 정한다.
        /// 파편의 수집 상태, _stageOverride, 미로의 ComplexityStages를 사용하며, 미로의 복잡도 단계와 무늬 벽을 바꾼다.
        /// </summary>
        private void UpdateComplexityStage()
        {
            if (Maze == null) return;
            int stage = _stageOverride >= 0 ? _stageOverride : _ctx.Fragments.All.Count(f => f.Collected);
            Maze.SetComplexityStage(Mathf.Min(stage, Maze.ComplexityStages));
        }

        /// <summary>
        /// 테스트용으로 상처 단계를 바로 정한다. 정한 단계는 파편을 읽어도 바뀌지 않고, 리셋하면 풀린다.
        /// stage(음수면 주운 파편 수를 다시 따른다)를 사용하며, _stageOverride와 미로의 복잡도 단계를 바꾼다.
        /// </summary>
        public void SetStageOverride(int stage)
        {
            _stageOverride = stage;
            UpdateComplexityStage();
        }

        /// <summary>
        /// 잠긴 문에 막혔을 때 문구를 띄우고 시선을 번쩍이게 한다. 이동 컴포넌트가 문에 막히면 부른다.
        /// 문에서 떨어져 있다 다시 막힐 때만 새로 닿은 것으로 보고, 문을 여는 플래그가 있는 문이면 문 앞 대화의 계기를 기다리는 줄에 넣는다.
        /// gate를 사용하며, 문구와 시선 번쩍임, 마지막으로 막힌 문, 기다리는 계기를 바꾼다.
        /// </summary>
        public void GateBlocked(MazeGate gate)
        {
            // 미로 스테이지에서는 잠긴 문에 닿아도 대화 칸을 올리지 않는다.
            if (!S.MazeStage && S.Message != gate.LockedMessage) S.Message = gate.LockedMessage;
            _ctx.Inquiry.NoteBlocked(gate);
            if (_ctx.Movement != null) _ctx.Movement.Flash(0.6f);
            if (!Application.isPlaying) return;
            bool newPush = _gateIdleT >= _ctx.Setup.GatePushGap;
            _gateIdleT = 0f;
            if (!newPush) return;
            // 새로 닿은 문이면 빨간 문은 무거운 박동, 다른 잠긴 문은 문고리 소리를 낸다.
            GameSound.Play(Maze != null && gate.Ring == Maze.Rings - 1 ? SoundCue.RedGateTouch : SoundCue.GateTouch);
            // 빨간 문(동공 입구)은 미로에서도 새로 막힐 때 잠김 글을 이동을 막지 않는 한마디로 띄움
            if (S.MazeStage && Maze != null && gate.Ring == Maze.Rings - 1)
            {
                _ctx.Messages.ShowBark(gate.LockedMessage, "");
                _ctx.Messages.MarkFreeMove();
            }
            if (string.IsNullOrEmpty(gate.RequiredFlag)) return;
            _ctx.Triggers.Queue(PENDING_APPROACH + gate.RequiredFlag);
        }

        /// <summary>
        /// 잠긴 문에서 떨어져 있던 시간을 잰다.
        /// dt를 사용하며, _gateIdleT를 바꾼다.
        /// </summary>
        public void TickGatePush(float dt) => _gateIdleT += dt;

        /// <summary>
        /// 들여다보는 동안 깜빡임 시간을 센다. 파편 글처럼 이동을 막는 글이 다 닫히면 깜빡임 시간을 처음부터 세고, 깜빡임이 시작되면 밀려남과 초점 요동을 멈춘다.
        /// dt와 상황 판단을 사용하며, 깜빡임 시간, 파편 글 표시 상태, 밀려남을 바꾼다.
        /// </summary>
        public void TickBlinkTime(float dt)
        {
            if (!_ctx.Judge.BlinkTimeRuns) return;
            bool textHolds = _ctx.Judge.TextHoldsMaze;
            EncounterMessages messages = _ctx.Messages;
            if (messages.FragmentTextShowing && !textHolds)
            {
                messages.FragmentTextShowing = false;
                if (_ctx.Blink != null) _ctx.Blink.RestartInterval();
            }
            bool blinkHeld = _ctx.Judge.BlinkHeld(textHolds);
            if (!blinkHeld && _ctx.Blink != null && _ctx.Blink.TickInterval(dt) && _ctx.Movement != null) _ctx.Movement.StopBump();
        }

        /// <summary>
        /// 만남을 다시 시작할 때 미로의 상처 단계와 찾은 칸, 숨은 벽을 처음으로 되돌린다.
        /// 입력값은 없으며, _stageOverride, 미로의 복잡도 단계와 찾은 칸, 숨은 벽 표시를 바꾼다.
        /// </summary>
        public void ResetMazeLook()
        {
            _stageOverride = -1;
            if (Maze != null) { Maze.SetComplexityStage(0); Maze.ClearDiscovered(); }
            SyncHiddenWalls();
        }

        /// <summary>
        /// 만남을 다시 시작할 때 층 회전을 풀고 시선을 출발 칸으로 옮겨 감춘다.
        /// 시작 칸 설정을 사용하며, 층 회전, 시선 위치와 표시를 바꾼다.
        /// </summary>
        public void ResetPosition()
        {
            if (Maze != null) foreach (MazeLayer l in Maze.Layers) l.Offset = 0;
            if (Cursor != null) { Cursor.SnapTo(_ctx.Setup.StartRing, _ctx.Setup.StartSector); Cursor.Visible = false; }
        }
    }
}
