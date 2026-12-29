using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

using UnityEngine;
using UnityEngine.SceneManagement;

namespace EyeMaze
{
    /// <summary>
    /// 빌드에 든 씬 파일을 다른 스레드에서 한 번 읽어 운영체제가 메모리에 담아 두게 한다. 그 뒤에 씬을 부르면 디스크를 기다리지 않는다.
    /// 씬이나 애셋을 불러오지는 않으므로 화면이 끊기지 않고, 언어 바꾸기 같은 다른 불러오기도 막지 않는다. 편집기에는 이런 파일이 없어 아무것도 하지 않는다.
    /// </summary>
    internal sealed class SceneFileReader
    {
        private const int CHUNK_BYTES = 1024 * 1024;

        private volatile bool _stopped;

        /// <summary>
        /// sceneNames 씬들의 파일을 적힌 순서대로 뒤에서 읽기 시작한다.
        /// 빌드 설정의 씬 번호와 게임 데이터 폴더를 사용하며, 읽는 스레드를 하나 켠다.
        /// </summary>
        internal void Begin(params string[] sceneNames)
        {
            List<string> files = new List<string>();
            foreach (string sceneName in sceneNames) files.AddRange(FilesOf(sceneName));
            if (files.Count == 0) return;
            _stopped = false;
            // 게임이 꺼질 때 붙잡지 않고, 화면을 그리는 일보다 늘 뒤로 밀리게 한다.
            Thread thread = new Thread(() => Read(files));
            thread.IsBackground = true;
            thread.Priority = System.Threading.ThreadPriority.Lowest;
            thread.Start();
        }

        /// <summary>읽기를 그만둔다. 입력값은 없으며, 읽는 스레드가 다음 묶음에서 끝나게 한다.</summary>
        internal void Stop() => _stopped = true;

        /// <summary>
        /// sceneName 씬을 부를 때 읽게 되는 파일 가운데 실제로 있는 것을 찾는다.
        /// 빌드 설정의 씬 목록과 게임 데이터 폴더를 사용하며, 파일 경로 목록을 반환한다.
        /// </summary>
        private static List<string> FilesOf(string sceneName)
        {
            List<string> files = new List<string>();
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                if (Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i)) != sceneName) continue;
                string[] names = { "level" + i, "level" + i + ".resS", "sharedassets" + i + ".assets", "sharedassets" + i + ".assets.resS", "sharedassets" + i + ".resource" };
                foreach (string name in names)
                {
                    string path = Path.Combine(Application.dataPath, name);
                    if (File.Exists(path)) files.Add(path);
                }
            }
            return files;
        }

        /// <summary>
        /// files를 처음부터 끝까지 읽고 내용은 버린다. 읽지 못해도 씬은 그대로 불러올 수 있으므로 조용히 그만둔다.
        /// files와 _stopped를 사용하며, 반환값은 없다.
        /// </summary>
        private void Read(List<string> files)
        {
            byte[] buffer = new byte[CHUNK_BYTES];
            try
            {
                foreach (string path in files)
                {
                    using FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1);
                    while (!_stopped && stream.Read(buffer, 0, buffer.Length) > 0) { }
                    if (_stopped) return;
                }
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
            }
        }
    }
}
