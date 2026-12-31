using System;
using System.IO;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 이어 할 날짜와 조사한 직원 순번, 괴이 수첩을 파일 하나에 적고 읽는다.
    /// </summary>
    internal static class CaseSave
    {
        private const string FILE_NAME = "foundation.json";
        private const string TEMP_NAME = "foundation.tmp";

        /// <summary>파일에 담는 내용</summary>
        [Serializable]
        private sealed class Data
        {
            public int day;
            public int[] inspectedStaff;
            public string[] notes;
        }

        private static string FilePath => Path.Combine(Application.persistentDataPath, FILE_NAME);

        /// <summary>제목 화면에서 이어 할 날짜를 day에 읽고 저장이 있으면 참을 반환한다.</summary>
        internal static bool TryLoad(out int day) => TryLoad(out day, out _, out _);

        /// <summary>날짜 day, 직원 순번 inspectedStaff와 메모 notes를 읽으면 참을 반환한다. 이전 저장에 없는 목록은 비워 둔다.</summary>
        internal static bool TryLoad(out int day, out int[] inspectedStaff, out string[] notes)
        {
            day = 0;
            inspectedStaff = Array.Empty<int>();
            notes = Array.Empty<string>();
            try
            {
                if (!File.Exists(FilePath)) return false;
                Data data = JsonUtility.FromJson<Data>(File.ReadAllText(FilePath));
                if (data == null || data.day < 0) return false;
                if (data.notes != null) notes = data.notes;
                if (data.day == 0 && notes.Length == 0) return false;
                day = data.day;
                if (data.inspectedStaff != null) inspectedStaff = data.inspectedStaff;
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("저장 파일을 읽지 못해 저장이 없는 것으로 봅니다. " + error.Message);
                return false;
            }
        }

        /// <summary>
        /// 이어 할 날짜 day와 조사한 직원 순번 inspectedStaff, 메모 notes를 저장 파일에 적는다.
        /// 저장하지 못해도 게임은 계속 진행한다.
        /// </summary>
        internal static void Store(int day, int[] inspectedStaff, string[] notes)
        {
            try
            {
                // 임시 파일에 다 적은 뒤 바꿔 넣어, 적는 도중에 꺼져도 앞의 저장이 남게 한다.
                string temp = Path.Combine(Application.persistentDataPath, TEMP_NAME);
                File.WriteAllText(temp, JsonUtility.ToJson(new Data { day = day, inspectedStaff = inspectedStaff, notes = notes }));
                if (File.Exists(FilePath)) File.Replace(temp, FilePath, null);
                else File.Move(temp, FilePath);
            }
            catch (Exception error)
            {
                Debug.LogError("진행을 저장하지 못했습니다. " + error.Message);
            }
        }

        /// <summary>
        /// 저장된 날을 지운다. 저장이 없으면 아무것도 하지 않는다.
        /// 입력값은 없으며, 저장 파일을 지운다.
        /// </summary>
        internal static void Delete()
        {
            try
            {
                File.Delete(FilePath);
            }
            catch (Exception error)
            {
                Debug.LogError("저장 파일을 지우지 못했습니다. " + error.Message);
            }
        }
    }
}
