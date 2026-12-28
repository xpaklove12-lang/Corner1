using System.Collections.Generic;
using System.Linq;

namespace EyeMaze.EditorTools
{
    /// <summary>파일에 저장된 판 하나를 끝까지 세어 본 결과. 편집 창의 목록과 빌드 점검이 함께 쓴다.</summary>
    internal sealed class IrisPuzzleResult
    {
        internal CaseDay Day { get; }
        internal int Plate { get; }
        /// <summary>게임에서 푸는 판인지</summary>
        internal bool Used => Plate < Day.Plates;
        /// <summary>편집 창에서 열 수 있는 모양인지</summary>
        internal bool Readable { get; }
        internal int Moves { get; } = -1;
        internal int Solutions { get; }
        /// <summary>풀 수 없는 판이라 게임이 막히는지</summary>
        internal bool Blocked => Solutions == 0;
        /// <summary>무엇이 잘못됐는지. 문제가 없으면 null이다.</summary>
        internal string Problem => !Readable ? "고리, 발사점, 표적의 수나 자리가 규칙과 맞지 않습니다."
            : Blocked ? "풀 수 없습니다." : Moves == 0 ? "시작부터 풀려 있습니다." : null;

        /// <summary>사건 day의 plate번 판을 모두 세어 결과를 담는다.</summary>
        private IrisPuzzleResult(CaseDay day, int plate)
        {
            Day = day;
            Plate = plate;
            IrisBeamStage stage = day.Stages[plate];
            Readable = IsReadable(stage);
            if (!Readable) return;
            var solver = new IrisPuzzleSolver(stage);
            solver.Run(double.PositiveInfinity);
            Moves = solver.Moves;
            Solutions = solver.Solutions;
        }

        /// <summary>사건 day의 판을 차례로 검사해 반환한다. usedOnly이면 게임에서 푸는 판만 본다.</summary>
        internal static IEnumerable<IrisPuzzleResult> Check(CaseDay day, bool usedOnly) =>
            Enumerable.Range(0, usedOnly ? day.Plates : day.Stages.Length).Select(plate => new IrisPuzzleResult(day, plate));

        /// <summary>게임 판정을 오류 없이 부를 수 있는 판 stage인지 반환한다. Inspector에서 잘못 고친 판을 거른다.</summary>
        private static bool IsReadable(IrisBeamStage stage)
        {
            int rings = stage.Layout.RingCount;
            return rings >= IrisPuzzleDraft.MIN_RINGS && rings <= IrisPuzzleDraft.MAX_RINGS
                && stage.Layout.NodeCount >= 1 && Enumerable.Range(0, stage.Layout.NodeCount).All(i => stage.Layout.Node(i).Ring < rings && stage.EmitterAt(stage.Layout.Node(i).Ring) == i)
                && stage.Goals.Length > 0 && (!stage.HasDeflector || stage.DeflectorRing < rings)
                && stage.Lenses.All(lens => lens.Ring < rings);
        }
    }
}
