using System;
using System.IO;
using System.Linq;
using System.Text;

using UnityEngine;

namespace EyeMaze
{
    /// <summary>
    /// 실행 시작 시각 이름의 텍스트 파일에 로그를 한 줄씩 남기는 출력처.
    /// 임시로 바탕화면의 Logs 폴더에 저장하며, 오래된 파일은 최근 개수만 남기고 지운다.
    /// </summary>
    public class FileLogSink : ILogSink
    {
        private const string FOLDER_NAME = "Logs";
        private const string FILE_PREFIX = "Log_";
        private const string FILE_EXTENSION = ".txt";
        private const int MAX_FILE_COUNT = 20;

        private readonly object _lock = new object();
        private StreamWriter _writer;

        /// <summary>현재 실행의 로그 파일 경로. 열지 못했으면 빈 문자열이다.</summary>
        public string CurrentPath { get; private set; } = string.Empty;

        /// <summary>
        /// 로그를 저장할 폴더 경로를 돌려준다.
        /// 지금은 바탕화면의 Logs 폴더이며, 저장 위치를 바꿀 때는 이 메서드만 고친다.
        /// </summary>
        public static string GetFolderPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), FOLDER_NAME);
        }

        /// <summary>
        /// 폴더를 정리하고 시작 시각 이름의 파일을 연다.
        /// _writer와 CurrentPath를 설정하며, 실패하면 예외를 그대로 던진다.
        /// </summary>
        public void Open()
        {
            string folder = GetFolderPath();
            Directory.CreateDirectory(folder);
            DeleteOldFiles(folder);

            string fileName = FILE_PREFIX + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + FILE_EXTENSION;
            CurrentPath = Path.Combine(folder, fileName);
            _writer = new StreamWriter(
                new FileStream(CurrentPath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite),
                new UTF8Encoding(false))
            {
                AutoFlush = true
            };

            _writer.WriteLine($"Session start {DateTime.Now:yyyy-MM-dd HH:mm:ss} / {Application.productName} {Application.version} / Unity {Application.unityVersion} / {Application.platform}");
        }

        /// <summary>
        /// 로그 한 건을 시간과 종류를 붙여 파일에 쓴다.
        /// 일반 로그와 경고가 아니면 스택도 함께 쓴다.
        /// </summary>
        public void Write(string condition, string stackTrace, LogType type)
        {
            lock (_lock)
            {
                if (_writer == null) return;

                _writer.WriteLine($"[{DateTime.Now:HH:mm:ss.fff}] [{type}] {condition}");
                if (type != LogType.Log && type != LogType.Warning && !string.IsNullOrEmpty(stackTrace))
                {
                    _writer.WriteLine(stackTrace);
                }
            }
        }

        /// <summary>
        /// 종료 줄을 쓰고 파일을 닫는다.
        /// _writer를 비운다.
        /// </summary>
        public void Close()
        {
            lock (_lock)
            {
                if (_writer == null) return;
                _writer.WriteLine($"Session end {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                _writer.Dispose();
                _writer = null;
            }
        }

        /// <summary>
        /// 폴더에서 최근 파일만 남기고 나머지를 지운다.
        /// 새 파일 자리를 포함해 MAX_FILE_COUNT개 이하로 맞춘다.
        /// </summary>
        private static void DeleteOldFiles(string folder)
        {
            var files = new DirectoryInfo(folder)
                .GetFiles(FILE_PREFIX + "*" + FILE_EXTENSION)
                .OrderByDescending(f => f.Name)
                .Skip(MAX_FILE_COUNT - 1);

            foreach (FileInfo file in files)
            {
                try { file.Delete(); }
                catch (Exception) { }
            }
        }
    }
}
