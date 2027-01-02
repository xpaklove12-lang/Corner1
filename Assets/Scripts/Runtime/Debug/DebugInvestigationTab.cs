#if UNITY_EDITOR
using UnityEngine;

using UnityEditor;

namespace EyeMaze
{
    /// <summary>에디터에서 달력의 날짜와 현재 눈의 판독 단계를 고르는 명령 목록.</summary>
    internal sealed class DebugInvestigationTab
    {
        private const string SCENE = "Investigation";

        private CaseCalendar _calendar;
        private EvidencePuzzle _puzzle;
        private CaseDesktop _desktop;

        /// <summary>프로젝트의 사건 달력과 현재 씬에서 비활성 상태일 수도 있는 판독 장비를 찾아 보관한다.</summary>
        internal void Refresh()
        {
            _calendar = AssetDatabase.LoadAssetAtPath<CaseCalendar>("Assets/Data/CaseCalendar.asset");
            _desktop = Object.FindFirstObjectByType<CaseDesktop>();
            _puzzle = Object.FindFirstObjectByType<EvidencePuzzle>(FindObjectsInactive.Include);
        }

        /// <summary>sectionStyle로 날짜 명령을 그리고 명령을 실행했으면 창을 닫도록 참을 반환한다.</summary>
        internal bool DrawDays(GUIStyle sectionStyle)
        {
            using (new GUILayout.VerticalScope(sectionStyle))
            {
                GUILayout.Label("날짜 이동  ·  선택한 날의 업무 시작");
                GUILayout.Label("현재 진행은 초기화됩니다. 이동 후에는 자동 저장하지 않습니다.");
                if (!_calendar || !Application.CanStreamedLevelBeLoaded(SCENE))
                    GUILayout.Label("사건 달력 또는 수사실 씬을 찾을 수 없습니다.");
                else
                {
                    if (_calendar.HasPractice && GUILayout.Button("장비 시범부터 시작")) return StartDay(-1);
                    for (int i = 0; i < _calendar.DebugDays.Count; i++)
                    {
                        CaseDay day = _calendar.DebugDays[i];
                        if (day && GUILayout.Button($"{i + 1}일차    {day.StartTime:yyyy.MM.dd  HH:mm}"))
                            return StartDay(i);
                    }
                }
            }

            return false;
        }

        /// <summary>sectionStyle로 현재 사건에서 가능한 진행 명령을 그리고 선택하면 창을 닫도록 참을 반환한다.</summary>
        internal bool Draw(GUIStyle sectionStyle)
        {
            if (!_desktop)
            {
                GUILayout.Label("날짜를 골라 수사를 시작하세요.");
                return DrawDays(sectionStyle);
            }

            using (new GUILayout.VerticalScope(sectionStyle))
            {
                GUILayout.Label($"오늘의 수사   ·   {_desktop.Day.StartTime:MM월 dd일}   {_desktop.Day.Number}");
                if (!_desktop.CanSkip)
                {
                    GUILayout.Label("진행 중인 연출이나 보고가 끝나면 다시 열어 주세요.");
                    return false;
                }
                if (_desktop.CanSkipPuzzle)
                {
                    if (_desktop.AwaitingHandover && GUILayout.Button("인계 스킵 → 눈 퍼즐 시작", GUILayout.Height(36f)))
                        return Skip(CaseDesktop.SkipTarget.Puzzle);
                    if (GUILayout.Button("눈 퍼즐 전체 완료 → 사진 확인", GUILayout.Height(36f)))
                        return Skip(CaseDesktop.SkipTarget.Photos);
                }
                if (_desktop.CanSkipSearch)
                {
                    string next = _desktop.SearchByArticle ? "기사 찾기 안내" : "검안 연락";
                    if (GUILayout.Button($"현장 수색까지 완료 → {next}", GUILayout.Height(36f)))
                        return Skip(CaseDesktop.SkipTarget.Report);
                }
                if (!_desktop.CanSkipPuzzle && !_desktop.CanSkipSearch)
                    GUILayout.Label("현재 단계에서 건너뛸 수 있는 수사 명령이 없습니다.");
            }

            using (new GUILayout.VerticalScope(sectionStyle))
            {
                GUILayout.Label("판독 진행  ·  현재 눈");
                if (!_puzzle || !_puzzle.CanDebugPlate)
                {
                    GUILayout.Label("렌즈를 확대하고 홍채 퍼즐을 푸는 중에 사용할 수 있습니다.");
                    return false;
                }

                int current = _puzzle.Plate;
                int last = _puzzle.PlateCount;
                if (GUILayout.Button($"현재 판 완료  ({current} / {last})"))
                {
                    _puzzle.JumpToPlate(current, true);
                    return true;
                }
                if (current == last) return false;
                GUILayout.Label("건너뛴 판의 사진은 자동으로 받습니다.");
                for (int plate = current + 1; plate <= last; plate++)
                {
                    if (!GUILayout.Button($"{plate}번째 판 시작")) continue;
                    _puzzle.JumpToPlate(plate, false);
                    return true;
                }
                if (!GUILayout.Button("마지막 판까지 완료")) return false;
                _puzzle.JumpToPlate(last, true);
                return true;
            }
        }

        /// <summary>현재 수사실에서 target 단계까지 진행을 시작하고 창을 닫도록 참을 반환한다.</summary>
        private bool Skip(CaseDesktop.SkipTarget target)
        {
            _desktop.StartCoroutine(_desktop.SkipTo(target));
            return true;
        }

        /// <summary>날짜 index로 달력과 플래그를 초기화하고 수사실을 불러온 뒤 창을 닫도록 참을 반환한다.</summary>
        private static bool StartDay(int index)
        {
            CaseCalendar.StartDebugDay(index);
            Flags.ResetAll();
            DebugSceneTab.LoadSceneClean(SCENE, -1);
            return true;
        }
    }
}
#endif
