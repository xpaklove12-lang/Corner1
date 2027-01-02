using System;
using System.IO;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 이어 할 날의 번호와 전날 헛걸음한 횟수, 찾은 단서를 저장 폴더의 파일 하나에 적고 읽는다. 하루를 마칠 때만 적으며 하루 도중의 진행은 담지 않는다.
    /// </summary>
    internal static class CaseSave
    {
        private const string FILE_NAME = "save.json";
        private const string TEMP_NAME = "save.tmp";

        /// <summary>파일에 담는 내용</summary>
        [Serializable]
        private sealed class Data
        {
            public int day;
            // 예전 저장에는 없으며 없으면 0으로 읽힌다.
            public int misses;
            // 예전 저장에는 없으며 없으면 거짓으로 읽힌다.
            public bool listsClues;
            public string[] clues;
            public string[] checkedPhotos;
        }

        private static string FilePath => Path.Combine(Application.persistentDataPath, FILE_NAME);

        /// <summary>
        /// 저장된 날의 번호와 전날 헛걸음한 횟수를 읽는다. 파일이 없거나 읽을 수 없으면 저장이 없는 것으로 본다.
        /// 저장 파일을 사용하며, day에 0부터 세는 날의 번호를, misses에 횟수를, clues에 단서를 찾은 눈의 사건 번호와 checkedPhotos에 조사한 사진 목록을 넣고 읽었으면 true를 반환한다. 찾은 단서를 적지 않던 저장이면 clues는 null이다.
        /// </summary>
        internal static bool TryLoad(out int day, out int misses, out string[] clues, out string[] checkedPhotos)
        {
            day = misses = 0;
            clues = null;
            checkedPhotos = null;
            try
            {
                if (!File.Exists(FilePath)) return false;
                Data data = JsonUtility.FromJson<Data>(File.ReadAllText(FilePath));
                if (data == null || data.day <= 0) return false;
                day = data.day;
                misses = data.misses;
                checkedPhotos = data.checkedPhotos;
                if (data.listsClues) clues = data.clues;
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("저장 파일을 읽지 못해 저장이 없는 것으로 봅니다. " + error.Message);
                return false;
            }
        }

        /// <summary>
        /// 이어 할 날의 번호 day와 전날 헛걸음한 횟수 misses, 단서를 찾은 눈의 사건 번호 clues를 파일에 적는다. 적지 못해도 게임은 계속 진행한다.
        /// day, misses, clues와 조사한 사진 목록 checkedPhotos를 사용하며, 저장 파일을 바꾼다.
        /// </summary>
        internal static void Store(int day, int misses, string[] clues, string[] checkedPhotos)
        {
            try
            {
                // 임시 파일에 다 적은 뒤 바꿔 넣어, 적는 도중에 꺼져도 앞의 저장이 남게 한다.
                string temp = Path.Combine(Application.persistentDataPath, TEMP_NAME);
                File.WriteAllText(temp, JsonUtility.ToJson(new Data { day = day, misses = misses, listsClues = true, clues = clues, checkedPhotos = checkedPhotos }));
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
