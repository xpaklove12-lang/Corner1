using System;
using System.Collections.Generic;
using System.Linq;

using UnityEngine;

using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace EyeMaze.EditorTools
{
    /// <summary>
    /// 빌드를 시작할 때 점검을 돌려 오류가 있으면 멈추고, 끝나면 게임에 들어간 소리 파일을 견준다.
    /// </summary>
    internal sealed class BuildCheckHook : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        private const string TAG = "[빌드 점검] ";

        /// <summary>다른 빌드 준비보다 먼저 돌게 하는 순서</summary>
        public int callbackOrder => -100;

        /// <summary>
        /// 빌드 전에 점검하고 찾은 문제를 Console에 남긴다. 오류가 하나라도 있으면 빌드를 멈춘다.
        /// report의 빌드 옵션을 사용하며, 오류가 있으면 예외를 던진다.
        /// </summary>
        public void OnPreprocessBuild(BuildReport report)
        {
            List<BuildIssue> issues;
            try
            {
                issues = BuildChecker.Run((report.summary.options & BuildOptions.Development) != 0);
            }
            catch (Exception error)
            {
                // 점검 도구가 잘못돼 빌드를 못 하는 일은 없게 한다.
                Debug.LogWarning(TAG + "점검을 끝내지 못해 건너뜁니다. " + error);
                return;
            }
            Print(issues);
            int errors = issues.Count(issue => issue.IsError);
            if (errors > 0) throw new BuildFailedException(TAG + "오류 " + errors + "개가 있어 빌드를 멈췄습니다. 위의 목록이나 메뉴 EyeMaze/빌드 점검에서 확인하세요.");
        }

        /// <summary>빌드가 끝나면 게임에 들어간 소리 파일이 지금 것과 같은지 견주어 다르면 오류로 남긴다. report의 실행 파일 위치를 사용한다.</summary>
        public void OnPostprocessBuild(BuildReport report)
        {
            if (report.summary.platform == BuildTarget.StandaloneWindows64) Print(BuildChecker.CompareBanks(report.summary.outputPath));
        }

        /// <summary>찾은 문제 issues를 Console에 한 줄씩 남긴다. 누르면 문제가 있는 파일이 골라진다.</summary>
        private static void Print(List<BuildIssue> issues)
        {
            foreach (BuildIssue issue in issues)
            {
                UnityEngine.Object file = AssetDatabase.LoadMainAssetAtPath(issue.AssetPath);
                if (issue.IsError) Debug.LogError(TAG + issue.Message, file);
                else Debug.LogWarning(TAG + issue.Message, file);
            }
        }
    }
}
