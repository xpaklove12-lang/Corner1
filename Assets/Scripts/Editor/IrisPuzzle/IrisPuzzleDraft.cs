using System.Collections.Generic;
using System.Linq;

using UnityEngine;

using UnityEditor;

namespace EyeMaze.EditorTools
{
    /// <summary>눈의 칸에 놓는 것</summary>
    internal enum IrisPuzzlePiece { Wall, Emitter, Goal, Prism, Deflector, Lens }

    /// <summary>저장하기 전의 판 하나. 게임 규칙에 맞게만 고치고 모든 수정을 Undo에 남긴다.</summary>
    internal sealed class IrisPuzzleDraft : ScriptableObject
    {
        internal const int MIN_RINGS = 2;
        internal const int MAX_RINGS = 3;
        private const int COLORS = 3;
        private const string EMPTY_PLATE =
            "{\"_layout\":{\"_sectors\":12,\"_rings\":[{},{}],\"_nodes\":[{\"_ring\":0,\"_sector\":0},{\"_ring\":1,\"_sector\":3}]},\"_goals\":[6,9]}";

        [SerializeField] private IrisBeamStage _stage = new IrisBeamStage();

        private SerializedObject _object;

        internal IrisBeamStage Stage => _stage;
        internal int Sectors => _stage.Layout.Sectors;
        internal int RingCount => _stage.Layout.RingCount;
        internal int PrismSpread => Find("_prismSpread").intValue;
        internal int ExitOffset => Find("_exitOffset").intValue;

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

        /// <summary>종류 piece를 고리 ring의 칸 sector에 놓는다. 표적은 화면 칸, 나머지는 고리 기준 칸이고 color는 렌즈에만 쓴다. 놓을 수 없으면 이유를, 놓았으면 null을 반환한다.</summary>
        internal string Place(IrisPuzzlePiece piece, int ring, int sector, int goal, IrisColor color)
        {
            Refresh();
            switch (piece)
            {
                case IrisPuzzlePiece.Goal:
                    int other = System.Array.IndexOf(_stage.Goals, sector);
                    if (other >= 0 && other != goal) return "다른 표적이 있는 칸입니다.";
                    Find("_goals").GetArrayElementAtIndex(goal).intValue = sector;
                    break;
                case IrisPuzzlePiece.Wall:
                    SerializedProperty walls = Ring(ring).FindPropertyRelative("_walls");
                    int index = System.Array.IndexOf(_stage.Layout.Ring(ring).Walls, sector);
                    if (index >= 0) walls.DeleteArrayElementAtIndex(index);
                    else if (PiecesAt(ring, sector).Any()) return "다른 장치가 있는 칸입니다.";
                    else
                    {
                        walls.arraySize++;
                        walls.GetArrayElementAtIndex(walls.arraySize - 1).intValue = sector;
                    }
                    break;
                case IrisPuzzlePiece.Emitter:
                    if (ring >= _stage.Layout.NodeCount) return "프리즘 판의 발사점은 바깥 고리에만 있습니다.";
                    if (PiecesAt(ring, sector).Any(p => p != IrisPuzzlePiece.Emitter)) return "다른 장치가 있는 칸입니다.";
                    Find("_layout._nodes").GetArrayElementAtIndex(ring).FindPropertyRelative("_sector").intValue = sector;
                    break;
                case IrisPuzzlePiece.Prism:
                    if (!_stage.HasPrism) return "먼저 프리즘을 켜 주세요.";
                    if (ring != RingCount - 1) return "프리즘은 가장 안쪽 고리에만 놓입니다.";
                    if (PiecesAt(ring, sector).Any(p => p != IrisPuzzlePiece.Prism)) return "다른 장치가 있는 칸입니다.";
                    Find("_prismSector").intValue = sector;
                    break;
                case IrisPuzzlePiece.Deflector:
                    if (!_stage.HasDeflector) return "먼저 화살표를 켜 주세요.";
                    if (PiecesAt(ring, sector).Any(p => p != IrisPuzzlePiece.Deflector)) return "다른 장치가 있는 칸입니다.";
                    Find("_deflectorRing").intValue = ring;
                    Find("_deflectorSector").intValue = sector;
                    break;
                case IrisPuzzlePiece.Lens:
                    if (_stage.HasPrism) return "프리즘 판에는 렌즈를 놓을 수 없습니다.";
                    SerializedProperty lenses = Find("_lenses");
                    int placed = System.Array.FindIndex(_stage.Lenses, lens => lens.Ring == ring && lens.Sector == sector);
                    if (placed >= 0 && _stage.Lenses[placed].Color == color) lenses.DeleteArrayElementAtIndex(placed);
                    else
                    {
                        if (placed < 0)
                        {
                            if (PiecesAt(ring, sector).Any()) return "다른 장치가 있는 칸입니다.";
                            placed = lenses.arraySize++;
                        }
                        SerializedProperty added = lenses.GetArrayElementAtIndex(placed);
                        added.FindPropertyRelative("_ring").intValue = ring;
                        added.FindPropertyRelative("_sector").intValue = sector;
                        added.FindPropertyRelative("_color").intValue = (int)color;
                    }
                    break;
            }
            End("칸 편집");
            return null;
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

        /// <summary>고리 수를 count로 바꾼다. 안쪽에 고리를 더하거나 빼고 발사점과 표적 수를 맞춘다.</summary>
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
            SerializedProperty deflector = Find("_deflectorRing");
            deflector.intValue = Mathf.Min(deflector.intValue, count - 1);
            SerializedProperty lenses = Find("_lenses");
            for (int i = lenses.arraySize - 1; i >= 0; i--)
                if (lenses.GetArrayElementAtIndex(i).FindPropertyRelative("_ring").intValue >= count) lenses.DeleteArrayElementAtIndex(i);
            MatchPieces(count, PrismSpread > 0);
            End("고리 수");
        }

        /// <summary>칸 수를 sectors로 바꾸고 놓인 것들을 같은 각도에 가까운 칸으로 옮긴다.</summary>
        internal void SetSectors(int sectors)
        {
            int before = Sectors;
            if (before == sectors) return;
            Refresh();
            Find("_layout._sectors").intValue = sectors;
            for (int i = 0; i < RingCount; i++)
            {
                // 시작 회전은 자리가 아니라 돌린 각도라 비율로만 옮긴다.
                SerializedProperty turn = Ring(i).FindPropertyRelative("_startTurn");
                turn.intValue = Mathf.RoundToInt(turn.intValue * sectors / (float)before);
                SerializedProperty walls = Ring(i).FindPropertyRelative("_walls");
                int[] moved = _stage.Layout.Ring(i).Walls.Select(wall => Nearest(wall, before, sectors)).Distinct().ToArray();
                walls.arraySize = moved.Length;
                for (int k = 0; k < moved.Length; k++) walls.GetArrayElementAtIndex(k).intValue = moved[k];
            }
            SerializedProperty nodes = Find("_layout._nodes");
            for (int i = 0; i < nodes.arraySize; i++) Rescale(nodes.GetArrayElementAtIndex(i).FindPropertyRelative("_sector"), before, sectors);
            SerializedProperty goals = Find("_goals");
            for (int i = 0; i < goals.arraySize; i++) Rescale(goals.GetArrayElementAtIndex(i), before, sectors);
            SerializedProperty lenses = Find("_lenses");
            for (int i = 0; i < lenses.arraySize; i++) Rescale(lenses.GetArrayElementAtIndex(i).FindPropertyRelative("_sector"), before, sectors);
            Rescale(Find("_prismSector"), before, sectors);
            Rescale(Find("_deflectorSector"), before, sectors);
            // 폭과 방향은 0이 되면 장치가 사라지므로 켜진 장치는 한 칸 이상 남긴다.
            if (_stage.HasPrism) Find("_prismSpread").intValue = Mathf.Max(1, PrismSpread * sectors / before);
            if (_stage.HasDeflector) Find("_exitOffset").intValue = System.Math.Sign(ExitOffset) * Mathf.Max(1, Mathf.Abs(ExitOffset) * sectors / before);
            End("칸 수");
        }

        /// <summary>프리즘에서 빛이 벌어지는 칸 수를 spread로 바꾼다. 0이면 프리즘을 없앤다. 발사점과 표적 수도 맞춘다.</summary>
        internal void SetPrismSpread(int spread)
        {
            Refresh();
            bool added = PrismSpread == 0 && spread > 0;
            Find("_prismSpread").intValue = spread;
            if (added) Find("_prismSector").intValue = FreeSector(RingCount - 1);
            MatchPieces(RingCount, spread > 0);
            End("프리즘");
        }

        /// <summary>화살표가 꺾는 칸 수를 offset으로 바꾼다. 양수는 시계 방향이고 0이면 화살표를 없앤다.</summary>
        internal void SetExitOffset(int offset)
        {
            Refresh();
            if (ExitOffset == 0 && offset != 0)
            {
                int ring = Find("_deflectorRing").intValue = Mathf.Clamp(Find("_deflectorRing").intValue, 0, RingCount - 1);
                Find("_deflectorSector").intValue = FreeSector(ring);
            }
            Find("_exitOffset").intValue = offset;
            End("화살표");
        }

        /// <summary>같은 칸에 둘 이상 놓인 자리를 사람이 읽는 글로 모아 반환한다.</summary>
        internal IEnumerable<string> Overlaps()
        {
            for (int ring = 0; ring < RingCount; ring++)
                for (int sector = 0; sector < Sectors; sector++)
                    if (PiecesAt(ring, sector).Count() > 1) yield return RingName(ring, RingCount) + " 고리의 한 칸에 둘 이상 겹쳐 있습니다.";
            if (_stage.Goals.Distinct().Count() < _stage.Goals.Length) yield return "표적이 같은 칸에 겹쳐 있습니다.";
        }

        /// <summary>전체 count개 가운데 바깥부터 센 ring번 고리의 이름을 반환한다.</summary>
        internal static string RingName(int ring, int count) => ring == 0 ? "바깥" : ring == count - 1 ? "안쪽" : "가운데";

        /// <summary>고리 ring의 고리 기준 칸 sector에 놓인 벽과 장치를 모두 반환한다.</summary>
        private IEnumerable<IrisPuzzlePiece> PiecesAt(int ring, int sector)
        {
            foreach (int wall in _stage.Layout.Ring(ring).Walls)
                if (_stage.Layout.Wrap(wall) == sector) yield return IrisPuzzlePiece.Wall;
            if (ring < _stage.Layout.NodeCount && _stage.Layout.Wrap(_stage.Layout.Node(ring).Sector) == sector) yield return IrisPuzzlePiece.Emitter;
            if (_stage.HasPrism && ring == RingCount - 1 && _stage.Layout.Wrap(Find("_prismSector").intValue) == sector) yield return IrisPuzzlePiece.Prism;
            if (_stage.HasDeflector && ring == _stage.DeflectorRing && _stage.Layout.Wrap(Find("_deflectorSector").intValue) == sector) yield return IrisPuzzlePiece.Deflector;
            foreach (IrisLens lens in _stage.Lenses)
                if (lens.Ring == ring && _stage.Layout.Wrap(lens.Sector) == sector) yield return IrisPuzzlePiece.Lens;
        }

        /// <summary>고리 ring에서 비어 있는 첫 칸을 반환한다. 모두 찼으면 0이다.</summary>
        private int FreeSector(int ring) => Enumerable.Range(0, Sectors).FirstOrDefault(sector => !PiecesAt(ring, sector).Any());

        /// <summary>고리 수 rings와 프리즘 여부 prism에 맞게 발사점과 표적 수를 맞춘다. 늘어난 것은 빈 칸에 놓는다.</summary>
        private void MatchPieces(int rings, bool prism)
        {
            SerializedProperty nodes = Find("_layout._nodes");
            int before = nodes.arraySize;
            nodes.arraySize = prism ? 1 : rings;
            for (int i = before; i < nodes.arraySize; i++)
            {
                SerializedProperty node = nodes.GetArrayElementAtIndex(i);
                node.FindPropertyRelative("_kind").intValue = 0;
                node.FindPropertyRelative("_direction").intValue = 0;
                node.FindPropertyRelative("_oneShot").boolValue = false;
                node.FindPropertyRelative("_ring").intValue = i;
                node.FindPropertyRelative("_sector").intValue = i < RingCount ? FreeSector(i) : 0;
            }
            SerializedProperty goals = Find("_goals");
            int count = prism ? COLORS : rings;
            var used = Enumerable.Range(0, Mathf.Min(goals.arraySize, count)).Select(i => goals.GetArrayElementAtIndex(i).intValue).ToList();
            goals.arraySize = count;
            for (int i = used.Count; i < count; i++)
            {
                used.Add(Enumerable.Range(0, Sectors).First(sector => !used.Contains(sector)));
                goals.GetArrayElementAtIndex(i).intValue = used[i];
            }
            SerializedProperty colors = Find("_goalColors");
            colors.arraySize = Mathf.Min(colors.arraySize, count);
        }

        /// <summary>칸 수 before의 칸 sector와 가운데 각도가 가장 가까운, 칸 수 after의 칸을 반환한다.</summary>
        private static int Nearest(int sector, int before, int after) => (2 * sector + 1) * after / (2 * before);

        /// <summary>칸 번호 value를 칸 수 before 기준에서 after 기준의 가장 가까운 칸으로 옮긴다.</summary>
        private static void Rescale(SerializedProperty value, int before, int after) => value.intValue = Nearest(value.intValue, before, after);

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
