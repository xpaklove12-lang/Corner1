#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections.Generic;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 디버그 창의 "플래그 & 단서" 탭.
    /// 플래그 검색·토글·직접 추가·리로드·초기화와 만남 씬의 기억 파편 개별/일괄 획득·해제를 제공한다.
    /// </summary>
    public class DebugFlagsTab
    {
        private readonly List<string> _mergedIds = new List<string>();
        private string _search = "";
        private string _customFlag = "";
        private bool _onlyOn;

        /// <summary>
        /// 씬 전환 시 임시 캐시를 비운다.
        /// 입력값은 없으며, _mergedIds를 비운다.
        /// </summary>
        public void ResetCache()
        {
            _mergedIds.Clear();
        }

        /// <summary>
        /// 플래그 제어와 기억 파편 제어 UI를 그린다.
        /// director(현재 씬의 EyeMazeDirector, 없으면 null), sectionStyle, badgeOnStyle, badgeOffStyle을 사용한다.
        /// </summary>
        public void Draw(EyeMazeDirector director, GUIStyle sectionStyle, GUIStyle badgeOnStyle, GUIStyle badgeOffStyle)
        {
            DrawCustomAndBulk(sectionStyle);
            DrawFragments(director, sectionStyle);
            DrawFlagList(director, sectionStyle, badgeOnStyle, badgeOffStyle);
        }

        /// <summary>
        /// 임의 플래그 입력과 Flags.csv 리로드·전체 초기화 버튼을 그린다.
        /// sectionStyle을 사용하며, 사용자 입력에 따라 Flags 상태를 바꾼다.
        /// </summary>
        private void DrawCustomAndBulk(GUIStyle sectionStyle)
        {
            GUILayout.BeginVertical(sectionStyle);
            GUILayout.Label("<b>플래그 직접 제어</b>");

            GUILayout.BeginHorizontal();
            _customFlag = GUILayout.TextField(_customFlag ?? "");
            if (GUILayout.Button("ON", GUILayout.Width(44f)) && !string.IsNullOrWhiteSpace(_customFlag))
            {
                Flags.Set(_customFlag.Trim(), true);
            }
            if (GUILayout.Button("OFF", GUILayout.Width(44f)) && !string.IsNullOrWhiteSpace(_customFlag))
            {
                Flags.Set(_customFlag.Trim(), false);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Flags.csv 다시 읽기")) Flags.ReloadDefinitions();
            if (GUILayout.Button("전체 플래그 초기화")) Flags.ResetAll();
            GUILayout.EndHorizontal();
            GUILayout.EndVertical();
        }

        /// <summary>
        /// 만남 씬에 있는 기억 파편 목록과 개별/일괄 획득·해제 버튼을 그린다.
        /// director와 sectionStyle을 사용하며, 버튼 클릭 시 파편의 Collected 상태와 해당 플래그를 바꾼다.
        /// </summary>
        private void DrawFragments(EyeMazeDirector director, GUIStyle sectionStyle)
        {
            if (director == null) return;
            MemoryFragment[] fragments = director.Fragments.All;
            if (fragments == null || fragments.Length == 0) return;

            GUILayout.BeginVertical(sectionStyle);
            GUILayout.Label($"<b>기억 파편</b> ({fragments.Length}개)");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("모든 파편 획득"))
            {
                foreach (MemoryFragment f in fragments) SetFragmentCollected(director, f, true);
            }
            if (GUILayout.Button("모든 파편 해제"))
            {
                foreach (MemoryFragment f in fragments) SetFragmentCollected(director, f, false);
            }
            GUILayout.EndHorizontal();

            foreach (MemoryFragment f in fragments)
            {
                if (f == null) continue;
                GUILayout.BeginHorizontal();
                string flagText = string.IsNullOrEmpty(f.Flag) ? "(플래그 없음)" : f.Flag;
                GUILayout.Label($"{f.Title} [{flagText}]");
                string btnLabel = f.Collected ? "획득됨" : "미획득";
                if (GUILayout.Button(btnLabel, GUILayout.Width(64f)))
                {
                    SetFragmentCollected(director, f, !f.Collected);
                }
                GUILayout.EndHorizontal();
            }
            GUILayout.EndVertical();
        }

        /// <summary>
        /// 검색어와 필터 조건에 맞는 플래그 목록을 그리고 ON/OFF 토글을 제공한다.
        /// director, sectionStyle, badgeOnStyle, badgeOffStyle을 사용하며, 버튼 클릭 시 Flags 상태를 바꾼다.
        /// </summary>
        private void DrawFlagList(EyeMazeDirector director, GUIStyle sectionStyle, GUIStyle badgeOnStyle, GUIStyle badgeOffStyle)
        {
            GUILayout.BeginVertical(sectionStyle);
            GUILayout.Label("<b>플래그 목록</b>");

            GUILayout.BeginHorizontal();
            GUILayout.Label("검색", GUILayout.Width(34f));
            _search = GUILayout.TextField(_search ?? "");
            _onlyOn = GUILayout.Toggle(_onlyOn, "켜진 것만", GUILayout.Width(78f));
            GUILayout.EndHorizontal();

            CollectFlagIds(director);
            string query = (_search ?? "").Trim();
            int shown = 0;

            foreach (string id in _mergedIds)
            {
                bool on = Flags.IsOn(id);
                if (_onlyOn && !on) continue;
                if (query.Length > 0 && id.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) continue;

                shown++;
                bool computed = Flags.IsComputed(id);
                GUILayout.BeginHorizontal();
                GUILayout.Label(on ? "●" : "○", on ? badgeOnStyle : badgeOffStyle, GUILayout.Width(16f));
                string title = Flags.TitleOf(id);
                string label = string.IsNullOrEmpty(title) ? id : $"{id} ({title})";
                GUILayout.Label(label);

                if (computed)
                {
                    GUILayout.Label(on ? "[계산: 참]" : "[계산: 거짓]", GUILayout.Width(76f));
                }
                else if (GUILayout.Button(on ? "ON" : "OFF", GUILayout.Width(52f)))
                {
                    Flags.Set(id, !on);
                }
                GUILayout.EndHorizontal();
            }

            if (shown == 0) GUILayout.Label("표시할 플래그가 없습니다.");
            GUILayout.EndVertical();
        }

        /// <summary>
        /// Flags, 현재 대화 스크립트, 현재 미로 파편에서 알고 있는 플래그 id를 모두 모아 정렬한다.
        /// director를 사용하며, _mergedIds를 다시 채운다.
        /// </summary>
        private void CollectFlagIds(EyeMazeDirector director)
        {
            var set = new HashSet<string>(Flags.AllKnownIds());
            if (director != null)
            {
                DialogueScript script = director.Client.Script;
                if (script != null)
                {
                    foreach (string id in script.FlagsSet())
                    {
                        if (!string.IsNullOrEmpty(id)) set.Add(id);
                    }
                }
                foreach (MemoryFragment f in director.Fragments.All)
                {
                    if (f != null && !string.IsNullOrEmpty(f.Flag)) set.Add(f.Flag);
                }
            }
            _mergedIds.Clear();
            _mergedIds.AddRange(set);
            _mergedIds.Sort(StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 기억 파편 하나의 수집 상태와 연결된 플래그, 단서 칸 알림을 함께 맞춘다.
        /// director, fragment, collected를 사용하며, 파편 상태와 Flags, Inventory를 바꾼다.
        /// </summary>
        private static void SetFragmentCollected(EyeMazeDirector director, MemoryFragment fragment, bool collected)
        {
            if (fragment == null) return;
            fragment.Collected = collected;
            if (!string.IsNullOrEmpty(fragment.Flag))
            {
                Flags.Set(fragment.Flag, collected);
                if (collected) director.Inventory.NotifyAdded(fragment.Flag);
            }
        }
    }
}
#endif
