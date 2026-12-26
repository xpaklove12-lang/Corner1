using System.Collections.Generic;
using System.Linq;

using UnityEngine;

using UnityEditor;

namespace EyeMaze.EditorTools
{
    /// <summary>눈의 칸에 놓는 것</summary>
    internal enum IrisPuzzlePiece { Wall, Emitter, Goal, Deflector, Lens }

    /// <summary>판에 놓인 장치 하나의 종류와 자리. 표적은 고리가 -1이고 칸은 화면 기준, 나머지는 고리 기준이다.</summary>
    internal readonly struct IrisPuzzleSpot
    {
        internal const int GOALS = -1;

        internal IrisPuzzlePiece Piece { get; }
        internal int Ring { get; }
        internal int Sector { get; }

        /// <summary>종류 piece와 고리 ring, 칸 sector로 자리를 만든다.</summary>
        internal IrisPuzzleSpot(IrisPuzzlePiece piece, int ring, int sector)
        {
            Piece = piece;
            Ring = ring;
            Sector = sector;
        }

        /// <summary>고리 ring의 칸 sector와 같은 자리인지 반환한다.</summary>
        internal bool IsAt(int ring, int sector) => Ring == ring && Sector == sector;
    }

    /// <summary>저장하기 전의 판 하나. 게임 규칙에 맞게만 고치고 모든 수정을 Undo에 남긴다.</summary>
    internal sealed class IrisPuzzleDraft : ScriptableObject
    {
        internal const int MIN_RINGS = 2;
        internal const int MAX_RINGS = 3;
        internal const string FACING = "같은 고리의 구슬과 발사점은 마주 볼 수 없습니다.";
        private const string EMPTY_PLATE =
            "{\"_layout\":{\"_sectors\":8,\"_rings\":[{},{}],\"_nodes\":[{\"_ring\":0,\"_sector\":0},{\"_ring\":1,\"_sector\":2}]},\"_goals\":[4,6]}";

        [SerializeField] private IrisBeamStage _stage = new IrisBeamStage();

        private SerializedObject _object;

        internal IrisBeamStage Stage => _stage;
        internal int Sectors => _stage.Layout.Sectors;
        internal int RingCount => _stage.Layout.RingCount;
        /// <summary>표적을 더 놓을 수 있는지. 빛 하나가 표적 하나만 켜므로 빛의 수까지 놓는다.</summary>
        internal bool HasGoalRoom => _stage.Goals.Length < MaxGoals;
        private int MaxGoals => _stage.HasPrism ? 3 : _stage.Layout.NodeCount;
        /// <summary>화살표가 빛을 보내는 쪽. 1은 시계 방향, -1은 반시계 방향이고 화살표가 없으면 1이다.</summary>
        internal int ExitSide => Find("_exitOffset").intValue < 0 ? -1 : 1;

        /// <summary>판의 모든 값을 비교와 복사에 쓰는 글로 반환한다.</summary>
        internal string ToJson() => JsonUtility.ToJson(_stage);

        /// <summary>글 json의 판으로 바꾼다. 되돌리기 기록은 남기지 않는다.</summary>
        internal void Load(string json)
        {
            JsonUtility.FromJsonOverwrite(json, _stage);
            Refresh();
        }

        /// <summary>고리 둘에 벽이 없는 새 판으로 바꾼다. 되돌리기 기록은 남기지 않는다.</summary>
        internal void LoadEmpty()
        {
            _stage = new IrisBeamStage();
            Load(EMPTY_PLATE);
        }

        /// <summary>다른 판 json의 모양을 복사하고 되돌릴 수 있게 기록한다.</summary>
        internal void CopyFrom(string json)
        {
            Undo.RecordObject(this, "눈 퍼즐 복사");
            Load(json);
        }

        /// <summary>고리별 회전 turns를 판의 시작 모양으로 정한다.</summary>
        internal void SetStart(int[] turns)
        {
            Refresh();
            for (int i = 0; i < turns.Length; i++) Ring(i).FindPropertyRelative("_startTurn").intValue = _stage.Layout.Wrap(turns[i]);
            End("시작 모양");
        }

        /// <summary>고리 ring의 칸 sector에 놓인 장치를 반환한다. 표적은 ring을 -1로 찾고, 비었으면 null이다.</summary>
        internal IrisPuzzleSpot? At(int ring, int sector)
        {
            if (ring == IrisPuzzleSpot.GOALS)
                return _stage.Goals.Contains(sector) ? new IrisPuzzleSpot(IrisPuzzlePiece.Goal, ring, sector) : (IrisPuzzleSpot?)null;
            Refresh();
            foreach (IrisPuzzlePiece piece in PiecesAt(ring, sector)) return new IrisPuzzleSpot(piece, ring, sector);
            return null;
        }

        /// <summary>종류 piece를 고리 ring의 칸 sector에 놓을 수 없는 이유를 반환한다. half는 반반 구슬인지다. 옮기는 중이면 moving이 원래 자리다. 놓을 수 있으면 null이다.</summary>
        internal string Refusal(IrisPuzzlePiece piece, bool half, int ring, int sector, IrisPuzzleSpot? moving)
        {
            if (At(ring, sector).HasValue && !(moving.HasValue && moving.Value.IsAt(ring, sector)))
                return piece == IrisPuzzlePiece.Goal ? "다른 표적이 있는 칸입니다." : "다른 장치가 있는 칸입니다.";
            if (piece == IrisPuzzlePiece.Emitter && moving.HasValue && moving.Value.Ring != ring && _stage.EmitterAt(ring) >= 0) return "발사점은 한 고리에 하나까지만 놓입니다.";
            // 바깥 고리에서 옆 칸으로 보낼 때만 눈 가운데와 이은 선에 수직으로 보인다.
            if (piece == IrisPuzzlePiece.Deflector && ring != 0) return "화살표는 가장 바깥 고리에만 놓입니다.";
            // 가장 바깥 고리는 빛이 나갈 때만 지나서 한 가지 색 구슬과 같아진다.
            if (half && ring == 0) return "반반 구슬은 가장 바깥 고리에 놓을 수 없습니다.";
            if (piece == IrisPuzzlePiece.Lens && _stage.EmitterAt(ring) >= 0 && !_stage.ShootsOutward(ring) && Opposite(_stage.Layout.Node(_stage.EmitterAt(ring)).Sector, sector)) return FACING;
            if (piece == IrisPuzzlePiece.Emitter && !WillShootOutward(ring, moving) && FacesLens(ring, sector)) return FACING;
            return null;
        }

        /// <summary>고리 ring의 칸 sector에서 눈 가운데로 쏘는 빛이 같은 고리의 구슬과 마주 보는지 반환한다. 함께 돌아 늘 맞으므로 퍼즐이 되지 않는다.</summary>
        internal bool FacesLens(int ring, int sector) => _stage.Lenses.Any(lens => lens.Ring == ring && Opposite(sector, lens.Sector));

        /// <summary>고리 ring에 놓거나 옮길 발사점이 바깥으로 쏘게 되는지 반환한다. 옮기는 중이면 moving이 원래 자리다. 가장 바깥 고리에서는 안쪽으로만 쏜다.</summary>
        internal bool WillShootOutward(int ring, IrisPuzzleSpot? moving) => ring > 0 && _stage.ShootsOutward(moving?.Ring ?? ring);

        /// <summary>칸 a와 b가 눈 가운데를 두고 정반대인지 반환한다.</summary>
        private bool Opposite(int a, int b) => _stage.Layout.Wrap(a + Sectors / 2) == _stage.Layout.Wrap(b);

        /// <summary>종류 piece를 고리 ring의 칸 sector에 놓는다. 고리에 이미 있는 발사점과 하나뿐인 화살표는 그 자리로 옮긴다. goal은 옮길 표적 번호이고 표적 수와 같으면 새로 더한다. color는 구슬의 색, outer는 반반 구슬의 바깥쪽 색이다.</summary>
        internal void Place(IrisPuzzlePiece piece, int ring, int sector, int goal, IrisColor color, IrisColor outer)
        {
            Refresh();
            switch (piece)
            {
                case IrisPuzzlePiece.Goal:
                    if (goal == _stage.Goals.Length) AddGoal();
                    Find("_goals").GetArrayElementAtIndex(goal).intValue = sector;
                    break;
                case IrisPuzzlePiece.Wall:
                    Add(Ring(ring).FindPropertyRelative("_walls")).intValue = sector;
                    break;
                case IrisPuzzlePiece.Emitter:
                    if (_stage.EmitterAt(ring) < 0) AddEmitter(ring, sector, false);
                    else Find("_layout._nodes").GetArrayElementAtIndex(_stage.EmitterAt(ring)).FindPropertyRelative("_sector").intValue = sector;
                    break;
                case IrisPuzzlePiece.Deflector:
                    Find("_deflectorRing").intValue = ring;
                    Find("_deflectorSector").intValue = sector;
                    Find("_exitOffset").intValue = ExitSide;
                    break;
                case IrisPuzzlePiece.Lens:
                    WriteLens(Add(Find("_lenses")), ring, sector, color, outer);
                    break;
            }
            End("놓기");
        }

        /// <summary>놓인 장치 spot을 고리 ring의 칸 sector로 옮긴다. 되돌리기 한 번으로 돌아간다.</summary>
        internal void Move(IrisPuzzleSpot spot, int ring, int sector)
        {
            Refresh();
            if (spot.Piece == IrisPuzzlePiece.Wall)
            {
                Ring(spot.Ring).FindPropertyRelative("_walls").DeleteArrayElementAtIndex(IndexOf(spot));
                Add(Ring(ring).FindPropertyRelative("_walls")).intValue = sector;
            }
            else if (spot.Piece == IrisPuzzlePiece.Emitter && spot.Ring != ring)
            {
                bool outward = WillShootOutward(ring, spot);
                Find("_layout._nodes").DeleteArrayElementAtIndex(IndexOf(spot));
                AddEmitter(ring, sector, outward);
            }
            else if (spot.Piece == IrisPuzzlePiece.Lens)
                WriteLens(Find("_lenses").GetArrayElementAtIndex(IndexOf(spot)), ring, sector, LensColor(spot), LensOuter(spot));
            else
            {
                Place(spot.Piece, ring, sector, IndexOf(spot), IrisColor.White, IrisColor.White);
                return;
            }
            End("옮기기");
        }

        /// <summary>놓인 장치 spot을 지운다. 지울 수 없는 장치면 이유를, 지웠으면 null을 반환한다.</summary>
        internal string Remove(IrisPuzzleSpot spot)
        {
            if (spot.Piece == IrisPuzzlePiece.Emitter && _stage.Layout.NodeCount == 1) return "발사점은 하나 이상 있어야 합니다.";
            if (spot.Piece == IrisPuzzlePiece.Goal && _stage.Goals.Length == 1) return "표적은 하나 이상 있어야 합니다.";
            Refresh();
            switch (spot.Piece)
            {
                case IrisPuzzlePiece.Wall:
                    Ring(spot.Ring).FindPropertyRelative("_walls").DeleteArrayElementAtIndex(IndexOf(spot));
                    break;
                case IrisPuzzlePiece.Lens:
                    Find("_lenses").DeleteArrayElementAtIndex(IndexOf(spot));
                    break;
                case IrisPuzzlePiece.Deflector:
                    Find("_exitOffset").intValue = 0;
                    break;
                case IrisPuzzlePiece.Emitter:
                    Find("_layout._nodes").DeleteArrayElementAtIndex(IndexOf(spot));
                    break;
                case IrisPuzzlePiece.Goal:
                    int goal = IndexOf(spot);
                    Find("_goals").DeleteArrayElementAtIndex(goal);
                    // 뒤에 있는 표적의 색이 밀리지 않게 색도 함께 지운다.
                    if (goal < Find("_goalColors").arraySize) Find("_goalColors").DeleteArrayElementAtIndex(goal);
                    break;
            }
            End("지우기");
            return null;
        }

        /// <summary>벽, 구슬, 표적, 발사점 spot이 저장된 목록에서 몇 번째인지 반환한다. 목록이 없는 장치는 -1이다.</summary>
        internal int IndexOf(IrisPuzzleSpot spot) => spot.Piece switch
        {
            IrisPuzzlePiece.Wall => System.Array.FindIndex(_stage.Layout.Ring(spot.Ring).Walls.ToArray(), wall => _stage.Layout.Wrap(wall) == spot.Sector),
            IrisPuzzlePiece.Lens => System.Array.FindIndex(_stage.Lenses, lens => lens.Ring == spot.Ring && _stage.Layout.Wrap(lens.Sector) == spot.Sector),
            IrisPuzzlePiece.Goal => System.Array.IndexOf(_stage.Goals, spot.Sector),
            IrisPuzzlePiece.Emitter => _stage.EmitterAt(spot.Ring),
            _ => -1
        };

        /// <summary>구슬 spot의 색을 반환한다.</summary>
        internal IrisColor LensColor(IrisPuzzleSpot spot) => _stage.Lenses[IndexOf(spot)].Color;

        /// <summary>반반 구슬 spot의 바깥쪽 색을 반환한다. 반반 구슬이 아니면 White다.</summary>
        internal IrisColor LensOuter(IrisPuzzleSpot spot) => _stage.Lenses[IndexOf(spot)].Outer;

        /// <summary>구슬 spot의 색을 color로 바꾼다. 반반 구슬이면 안쪽이 color, 바깥쪽이 outer이고 아니면 outer는 White다.</summary>
        internal void SetLensColor(IrisPuzzleSpot spot, IrisColor color, IrisColor outer)
        {
            Refresh();
            WriteLens(Find("_lenses").GetArrayElementAtIndex(IndexOf(spot)), spot.Ring, spot.Sector, color, outer);
            End("구슬 색");
        }

        /// <summary>목록 list의 끝에 한 칸을 더해 반환한다.</summary>
        private static SerializedProperty Add(SerializedProperty list)
        {
            list.arraySize++;
            return list.GetArrayElementAtIndex(list.arraySize - 1);
        }

        /// <summary>구슬 저장값 lens에 고리 ring과 칸 sector, 색 color, 반반 구슬의 바깥쪽 색 outer를 적는다.</summary>
        private static void WriteLens(SerializedProperty lens, int ring, int sector, IrisColor color, IrisColor outer)
        {
            lens.FindPropertyRelative("_ring").intValue = ring;
            lens.FindPropertyRelative("_sector").intValue = sector;
            lens.FindPropertyRelative("_color").intValue = (int)color;
            lens.FindPropertyRelative("_outer").intValue = (int)outer;
        }

        /// <summary>goal번 표적에 필요한 빛의 색을 color로 바꾼다.</summary>
        internal void SetGoalColor(int goal, IrisColor color)
        {
            Refresh();
            SerializedProperty colors = Find("_goalColors");
            int before = colors.arraySize;
            colors.arraySize = _stage.Goals.Length;
            for (int i = before; i < colors.arraySize; i++) colors.GetArrayElementAtIndex(i).intValue = (int)IrisColor.White;
            colors.GetArrayElementAtIndex(goal).intValue = (int)color;
            End("표적 색");
        }

        /// <summary>고리 수를 count로 바꾼다. 안쪽에 고리를 더하면 발사점과 표적도 하나씩 더하고, 빼면 그 고리의 장치와 남는 표적을 함께 지운다.</summary>
        internal void SetRingCount(int count)
        {
            Refresh();
            SerializedProperty rings = Find("_layout._rings");
            int before = rings.arraySize;
            rings.arraySize = count;
            for (int i = before; i < count; i++)
            {
                Ring(i).FindPropertyRelative("_walls").arraySize = 0;
                Ring(i).FindPropertyRelative("_gaps").arraySize = 0;
                Ring(i).FindPropertyRelative("_startTurn").intValue = 0;
            }
            SerializedProperty lenses = Find("_lenses");
            for (int i = lenses.arraySize - 1; i >= 0; i--)
                if (lenses.GetArrayElementAtIndex(i).FindPropertyRelative("_ring").intValue >= count) lenses.DeleteArrayElementAtIndex(i);
            MatchPieces(before, count);
            End("고리 수");
        }

        /// <summary>고리 ring의 발사점이 쏘는 쪽을 바꾼다. outward가 참이면 바깥, 거짓이면 눈 가운데다.</summary>
        internal void SetOutward(int ring, bool outward)
        {
            Refresh();
            Find("_layout._nodes").GetArrayElementAtIndex(_stage.EmitterAt(ring)).FindPropertyRelative("_direction").intValue = (int)(outward ? RingFlyDirection.Outward : RingFlyDirection.Inward);
            End("쏘는 방향");
        }

        /// <summary>눈 가운데의 구슬 색을 color로 바꾼다. 반반 구슬이면 나머지 반이 other이고 아니면 other는 White다. color가 White면 치운다.</summary>
        internal void SetCore(IrisColor color, IrisColor other)
        {
            Refresh();
            Find("_coreColor").intValue = (int)color;
            Find("_coreOther").intValue = (int)other;
            End("가운데 구슬");
        }

        /// <summary>눈 가운데의 반반 구슬을 steps칸 돌린다. 양수는 오른쪽이다.</summary>
        internal void TurnCore(int steps)
        {
            Refresh();
            SerializedProperty sector = Find("_coreSector");
            sector.intValue = _stage.Layout.Wrap(sector.intValue + steps);
            End("가운데 구슬 방향");
        }

        /// <summary>놓인 화살표가 빛을 보내는 쪽을 side로 바꾼다. 1은 시계 방향, -1은 반시계 방향의 옆 칸이다.</summary>
        internal void SetExitSide(int side)
        {
            Refresh();
            Find("_exitOffset").intValue = side;
            End("꺾는 방향");
        }

        /// <summary>같은 칸에 둘 이상 놓이거나 발사점과 구슬이 마주 보는 자리를 사람이 읽는 글로 모아 반환한다.</summary>
        internal IEnumerable<string> Overlaps()
        {
            for (int ring = 0; ring < RingCount; ring++)
                for (int sector = 0; sector < Sectors; sector++)
                    if (PiecesAt(ring, sector).Count() > 1) yield return RingName(ring, RingCount) + " 고리의 한 칸에 둘 이상 겹쳐 있습니다.";
            if (_stage.Goals.Distinct().Count() < _stage.Goals.Length) yield return "표적이 같은 칸에 겹쳐 있습니다.";
            if (_stage.Goals.Length > MaxGoals) yield return "표적이 발사점보다 많습니다.";
            string[] facing = Enumerable.Range(0, RingCount)
                .Where(ring => _stage.EmitterAt(ring) >= 0 && !_stage.ShootsOutward(ring) && FacesLens(ring, _stage.Layout.Node(_stage.EmitterAt(ring)).Sector)).Select(ring => RingName(ring, RingCount)).ToArray();
            if (facing.Length > 0) yield return "구슬과 발사점이 마주 봄: " + string.Join(", ", facing);
        }

        /// <summary>전체 count개 가운데 바깥부터 센 ring번 고리의 이름을 반환한다.</summary>
        internal static string RingName(int ring, int count) => ring == 0 ? "바깥" : ring == count - 1 ? "안쪽" : "가운데";

        /// <summary>고리 ring의 고리 기준 칸 sector에 놓인 벽과 장치를 모두 반환한다.</summary>
        private IEnumerable<IrisPuzzlePiece> PiecesAt(int ring, int sector)
        {
            foreach (int wall in _stage.Layout.Ring(ring).Walls)
                if (_stage.Layout.Wrap(wall) == sector) yield return IrisPuzzlePiece.Wall;
            if (_stage.EmitterAt(ring) >= 0 && _stage.Layout.Wrap(_stage.Layout.Node(_stage.EmitterAt(ring)).Sector) == sector) yield return IrisPuzzlePiece.Emitter;
            if (_stage.HasDeflector && ring == _stage.DeflectorRing && _stage.Layout.Wrap(Find("_deflectorSector").intValue) == sector) yield return IrisPuzzlePiece.Deflector;
            foreach (IrisLens lens in _stage.Lenses)
                if (lens.Ring == ring && _stage.Layout.Wrap(lens.Sector) == sector) yield return IrisPuzzlePiece.Lens;
        }

        /// <summary>고리 수를 before에서 rings로 바꾼 뒤 발사점과 표적을 맞춘다. 늘어난 고리마다 하나씩 더하고, 없어진 고리의 발사점과 발사점보다 많은 표적을 지운다.</summary>
        private void MatchPieces(int before, int rings)
        {
            SerializedProperty nodes = Find("_layout._nodes");
            SerializedProperty goals = Find("_goals");
            for (int i = nodes.arraySize - 1; i >= 0; i--)
                if (nodes.GetArrayElementAtIndex(i).FindPropertyRelative("_ring").intValue >= rings) nodes.DeleteArrayElementAtIndex(i);
            if (nodes.arraySize == 0) AddEmitter(0, FreeSector(0), false);
            for (int ring = before; ring < rings; ring++)
            {
                AddEmitter(ring, 0, false);
                if (goals.arraySize < nodes.arraySize) AddGoal();
            }
            if (goals.arraySize > nodes.arraySize) goals.arraySize = nodes.arraySize;
            SerializedProperty colors = Find("_goalColors");
            colors.arraySize = Mathf.Min(colors.arraySize, goals.arraySize);
        }

        /// <summary>고리 ring에서 비어 있는 첫 칸을 반환한다. 모두 찼으면 0이다.</summary>
        private int FreeSector(int ring) => Enumerable.Range(0, Sectors).FirstOrDefault(sector => !PiecesAt(ring, sector).Any());

        /// <summary>고리 ring의 칸 sector에 발사점을 더한다. outward가 참이면 바깥으로 쏜다. 목록은 바깥 고리부터 차례를 지킨다.</summary>
        private void AddEmitter(int ring, int sector, bool outward)
        {
            SerializedProperty nodes = Find("_layout._nodes");
            int index = Enumerable.Range(0, nodes.arraySize).Count(i => nodes.GetArrayElementAtIndex(i).FindPropertyRelative("_ring").intValue < ring);
            nodes.InsertArrayElementAtIndex(index);
            SerializedProperty node = nodes.GetArrayElementAtIndex(index);
            node.FindPropertyRelative("_kind").intValue = 0;
            node.FindPropertyRelative("_direction").intValue = (int)(outward ? RingFlyDirection.Outward : RingFlyDirection.Inward);
            node.FindPropertyRelative("_oneShot").boolValue = false;
            node.FindPropertyRelative("_ring").intValue = ring;
            node.FindPropertyRelative("_sector").intValue = sector;
        }

        /// <summary>표적이 없는 첫 칸에 색 없는 표적을 목록 끝에 더한다.</summary>
        private void AddGoal()
        {
            SerializedProperty goals = Find("_goals");
            int[] used = Enumerable.Range(0, goals.arraySize).Select(i => goals.GetArrayElementAtIndex(i).intValue).ToArray();
            // 남아 있던 색이 새 표적에 붙지 않게 한다.
            SerializedProperty colors = Find("_goalColors");
            colors.arraySize = Mathf.Min(colors.arraySize, used.Length);
            Add(goals).intValue = Enumerable.Range(0, Sectors).First(sector => !used.Contains(sector));
        }

        /// <summary>바깥부터 센 index번 고리의 저장값을 반환한다.</summary>
        private SerializedProperty Ring(int index) => Find("_layout._rings").GetArrayElementAtIndex(index);

        /// <summary>판 안의 경로 path에 있는 저장값을 반환한다.</summary>
        private SerializedProperty Find(string path)
        {
            _object ??= new SerializedObject(this);
            return _object.FindProperty("_stage." + path);
        }

        /// <summary>현재 판의 값을 수정용 저장값으로 다시 읽는다. 되돌리기로 판이 바뀐 뒤에도 부른다.</summary>
        internal void Refresh()
        {
            _object ??= new SerializedObject(this);
            _object.Update();
        }

        /// <summary>수정한 값을 판에 적용하고 되돌리기 이름을 name으로 남긴다.</summary>
        private void End(string name)
        {
            Undo.SetCurrentGroupName("눈 퍼즐: " + name);
            _object.ApplyModifiedProperties();
        }
    }
}
