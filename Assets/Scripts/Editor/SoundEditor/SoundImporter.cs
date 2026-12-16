using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using UnityEditor;
using UnityEngine;

using FMODUnity;

namespace EyeMaze
{
    /// <summary>
    /// 가져오기 폴더의 wav를 FMOD 이벤트로 만든다. 파일을 읽어 가져올 수 있는지 판정하고, 덮어쓸 파일과 뱅크를 미리 복사해 둔 뒤
    /// 메타데이터를 쓰고 FMOD 명령줄로 검사와 빌드를 한다. 실패하면 다시 돌리지 않고 복사본으로 되돌린다.
    /// 성공하면 출처 목록에 줄을 붙이고 넣은 파일을 지운 뒤 Unity의 FMOD 이벤트 목록을 새로 읽는다.
    /// </summary>
    public static class SoundImporter
    {
        private const string FMOD_CL = @"C:\Program Files\FMOD SoundSystem\FMOD Studio 2.04.00\fmodstudiocl.exe";
        private const string FMOD_STUDIO_PROCESS = "FMOD Studio";
        private const int BUILD_TIMEOUT_MS = 300000;
        private const int KILL_WAIT_MS = 15000;
        private const int LOG_TAIL_LINES = 15;

        private static readonly string[] _sourceNames = { "고르기", "Suno", "Freesound", "Splice", "직접 제작", "그 밖" };

        public static string[] SourceNames => _sourceNames;
        public static string ImportDir => Path.Combine(FmodEventWriter.ProjectDir, "Assets", "Licensed", "Import");
        private static string ProjectFile => Path.Combine(FmodEventWriter.ProjectDir, "Epic3Audio.fspro");
        private static string BuildDir => Path.Combine(FmodEventWriter.ProjectDir, "Build");
        private static string SourcesPath => Path.Combine(FmodEventWriter.ProjectDir, "SOURCES.md");
        private static string CreditsPath => Path.Combine(FmodEventWriter.ProjectDir, "CREDITS.md");

        /// <summary>
        /// 덮어쓰거나 새로 만들 파일을 기억해 두었다가 되돌리거나 버린다. 있던 파일은 임시 폴더에 복사하고, 없던 파일은 지울 목록에 넣는다.
        /// 폴더를 기억하면 그 폴더에 나중에 새로 생긴 파일도 되돌릴 때 지운다.
        /// </summary>
        private class FileBackup
        {
            private readonly string _dir;
            private readonly List<KeyValuePair<string, string>> _entries = new List<KeyValuePair<string, string>>();
            private readonly HashSet<string> _seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            private readonly List<KeyValuePair<string, string>> _folders = new List<KeyValuePair<string, string>>();

            public string Dir => _dir;

            /// <summary>
            /// 복사본을 둘 임시 폴더 dir을 받아 만든다.
            /// </summary>
            public FileBackup(string dir)
            {
                _dir = dir;
                Directory.CreateDirectory(_dir);
            }

            /// <summary>
            /// path의 지금 상태를 기억한다. 같은 경로는 처음 한 번만 기억한다. 파일이 있으면 복사본을 만들고 없으면 지울 표시만 남긴다.
            /// </summary>
            public void Remember(string path)
            {
                string full = Path.GetFullPath(path);
                if (!_seen.Add(full)) return;

                string copy = null;
                if (File.Exists(full))
                {
                    copy = Path.Combine(_dir, _entries.Count + ".bak");
                    File.Copy(full, copy, true);
                }
                _entries.Add(new KeyValuePair<string, string>(full, copy));
            }

            /// <summary>
            /// 폴더 folder 안에서 pattern에 맞는 파일을 지금 있는 것은 모두 기억하고, 나중에 새로 생긴 것은 되돌릴 때 지우게 한다.
            /// </summary>
            public void RememberFolder(string folder, string pattern)
            {
                string full = Path.GetFullPath(folder);
                if (Directory.Exists(full))
                {
                    foreach (string file in Directory.GetFiles(full, pattern)) Remember(file);
                }
                _folders.Add(new KeyValuePair<string, string>(full, pattern));
            }

            /// <summary>
            /// 기억한 파일들을 기억한 때의 상태로 되돌린다. 없던 파일과 기억한 폴더에 새로 생긴 파일은 지우고, 있던 파일은 복사본으로 덮는다.
            /// 파일마다 따로 시도해 하나가 막혀도 나머지는 되돌리며, 되돌리지 못한 경로와 이유를 목록으로 돌려준다.
            /// </summary>
            public List<string> Restore()
            {
                var failures = new List<string>();
                foreach (KeyValuePair<string, string> folder in _folders)
                {
                    if (!Directory.Exists(folder.Key)) continue;
                    foreach (string file in Directory.GetFiles(folder.Key, folder.Value))
                    {
                        if (_seen.Contains(Path.GetFullPath(file))) continue;
                        TryRun(() => File.Delete(file), file, failures);
                    }
                }
                for (int i = _entries.Count - 1; i >= 0; i--)
                {
                    string path = _entries[i].Key;
                    string copy = _entries[i].Value;
                    if (copy == null) TryRun(() => { if (File.Exists(path)) File.Delete(path); }, path, failures);
                    else TryRun(() => File.Copy(copy, path, true), path, failures);
                }
                return failures;
            }

            /// <summary>
            /// 파일 하나를 되돌리는 action을 돌린다. 실패하면 path와 이유를 failures에 더한다.
            /// </summary>
            private static void TryRun(Action action, string path, List<string> failures)
            {
                try
                {
                    action();
                }
                catch (Exception exception)
                {
                    failures.Add(path + " (" + exception.Message + ")");
                }
            }

            /// <summary>
            /// 복사본을 둔 임시 폴더를 지운다.
            /// </summary>
            public void Discard()
            {
                if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
            }
        }

        /// <summary>
        /// 가져오기 폴더의 파일을 모두 읽어 목록을 만들고 Inspect로 가져올 수 있는지 판정한다. 폴더가 없으면 만든다.
        /// </summary>
        public static List<SoundImportItem> Scan()
        {
            Directory.CreateDirectory(ImportDir);
            List<SoundImportItem> items = Directory.GetFiles(ImportDir)
                .Where(p => !Path.GetFileName(p).StartsWith(".", StringComparison.Ordinal))
                .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                .Select(p => new SoundImportItem(p))
                .ToList();
            Inspect(items);
            return items;
        }

        /// <summary>
        /// items 중 이름 규칙을 통과한 파일마다 지금의 FMOD 이벤트와 파일 상태로 가져올 수 있는지 다시 판정한다.
        /// 파일 없음, 같은 묶음 안의 이름 겹침, 대소문자만 다른 이벤트, 다른 방법으로 만든 같은 이름 이벤트, wav 머리글 오류면 Problem에 이유를 적는다.
        /// 이 도구가 만든 이벤트와 이름이 같으면 Overwrites를 켜고, wav의 채널 수·샘플레이트·길이를 새로 읽어 넣는다.
        /// </summary>
        private static void Inspect(List<SoundImportItem> items)
        {
            Dictionary<string, string> events = FmodEventWriter.FindEvents();
            FmodGuidTable table = FmodGuidTable.Load();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (SoundImportItem item in items)
            {
                if (!item.IsValid) continue;
                item.Overwrites = false;

                string key = item.Group + "/" + item.EventName;
                if (!File.Exists(item.SourcePath))
                {
                    item.Problem = "목록을 읽은 뒤 파일이 없어졌습니다.";
                    continue;
                }
                if (!seen.Add(key))
                {
                    item.Problem = "같은 이벤트 이름이 될 파일이 이 폴더에 또 있어 가져오지 않습니다. 이름은 대소문자를 가리지 않습니다.";
                    continue;
                }
                if (events.TryGetValue(key, out string eventGuid))
                {
                    if (!events.Keys.Contains(key, StringComparer.Ordinal))
                    {
                        item.Problem = "대소문자만 다른 이벤트가 이미 있어 가져오지 않습니다. 그 소리를 바꾸려면 기존 이벤트와 똑같은 이름으로 맞춰 주세요.";
                        continue;
                    }
                    if (table.Find(key + ":event") != eventGuid)
                    {
                        item.Problem = "같은 이름의 이벤트가 이미 있는데 이 도구로 만든 것이 아니라 덮어쓰지 않습니다. 다른 이름으로 바꿔 주세요.";
                        continue;
                    }
                    item.Overwrites = true;
                }

                string wavProblem = FmodEventWriter.ReadWav(item.SourcePath, out int channels, out int sampleRate, out double seconds);
                if (wavProblem != null)
                {
                    item.Problem = wavProblem;
                    continue;
                }
                item.Channels = channels;
                item.SampleRate = sampleRate;
                item.Seconds = seconds;
            }
        }

        /// <summary>
        /// 가져올 수 있는 항목을 FMOD 이벤트로 만들고 빌드한다. items 중 IsValid인 것만 쓰고, 진행과 결과를 log에 적는다.
        /// FMOD Studio 창이 열려 있거나, 명령줄이 없거나, 출처를 고르지 않은 항목이 있으면 시작하지 않는다.
        /// 검사나 빌드가 실패하면 다시 돌리지 않고 바꾼 파일을 모두 되돌린다. 성공하면 true를 반환한다.
        /// </summary>
        public static bool Run(List<SoundImportItem> items, StringBuilder log)
        {
            List<SoundImportItem> todo = items.Where(i => i.IsValid).ToList();
            if (todo.Count == 0)
            {
                log.AppendLine("가져올 수 있는 파일이 없습니다.");
                return false;
            }
            if (Process.GetProcessesByName(FMOD_STUDIO_PROCESS).Length > 0)
            {
                log.AppendLine("FMOD Studio 창이 열려 있어 시작하지 않았습니다. 창을 닫고 다시 눌러 주세요. 열린 창은 저장할 때 바꾼 파일을 덮어씁니다.");
                return false;
            }
            if (!File.Exists(FMOD_CL))
            {
                log.AppendLine("FMOD 명령줄을 찾지 못했습니다: " + FMOD_CL);
                return false;
            }
            SoundImportItem noSource = todo.FirstOrDefault(i => i.SourceIndex <= 0);
            if (noSource != null)
            {
                log.AppendLine("출처를 고르지 않은 파일이 있습니다: " + noSource.FileName);
                return false;
            }
            SoundImportItem noCredit = todo.FirstOrDefault(MissesCredit);
            if (noCredit != null)
            {
                log.AppendLine("크레딧 표기가 필요한데 원작자나 표기 문구를 적지 않은 파일이 있습니다: " + noCredit.FileName);
                return false;
            }

            // 목록을 읽은 뒤 파일이나 이벤트가 바뀌었을 수 있어, 창에서 확인받은 상태와 지금 상태가 같은지 다시 판정한다.
            Dictionary<SoundImportItem, bool> confirmed = todo.ToDictionary(i => i, i => i.Overwrites);
            Inspect(items);
            SoundImportItem changed = todo.FirstOrDefault(i => !i.IsValid || i.Overwrites != confirmed[i]);
            if (changed != null)
            {
                string reason = changed.IsValid ? (changed.Overwrites ? "이제 이미 있는 이벤트를 덮어쓰게 됨" : "이제 새로 만들게 됨") : changed.Problem;
                log.AppendLine($"목록을 읽은 뒤 {changed.FileName}의 상태가 바뀌어 시작하지 않았습니다({reason}). 확인한 뒤 다시 눌러 주세요.");
                return false;
            }

            string backupDir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Temp/SoundImportBackup", DateTime.Now.ToString("yyyyMMdd-HHmmss")));
            var backup = new FileBackup(backupDir);
            // 넣은 파일을 복사한 때의 크기와 고친 시각. 빌드 동안 같은 이름의 새 파일로 바뀌었으면 지우지 않는다.
            var copied = new Dictionary<SoundImportItem, KeyValuePair<long, DateTime>>();
            bool finished = false;
            try
            {
                backup.RememberFolder(Path.Combine(BuildDir, "Desktop"), "*.bank");
                backup.Remember(Path.Combine(BuildDir, "GUIDs.txt"));
                backup.Remember(FmodGuidTable.FilePath);
                backup.Remember(SourcesPath);
                backup.Remember(CreditsPath);

                FmodGuidTable table = FmodGuidTable.Load();
                HashSet<string> assetFolders = FmodEventWriter.FindAssetFolders();
                foreach (SoundImportItem item in todo)
                {
                    string assetPath = "Licensed/Imported/" + item.Group + "/" + item.TargetFileName;
                    string wavPath = Path.Combine(FmodEventWriter.ProjectDir, "Assets", assetPath.Replace('/', Path.DirectorySeparatorChar));
                    backup.Remember(wavPath);
                    Directory.CreateDirectory(Path.GetDirectoryName(wavPath));
                    var source = new FileInfo(item.SourcePath);
                    copied[item] = new KeyValuePair<long, DateTime>(source.Length, source.LastWriteTimeUtc);
                    File.Copy(item.SourcePath, wavPath, true);

                    // 이벤트에 적는 채널 수와 길이는 실제로 복사된 파일에서 읽는다.
                    string wavProblem = FmodEventWriter.ReadWav(wavPath, out int channels, out int sampleRate, out double seconds);
                    if (wavProblem != null) throw new InvalidDataException(item.FileName + ": " + wavProblem);
                    item.Channels = channels;
                    item.SampleRate = sampleRate;
                    item.Seconds = seconds;

                    FmodEventWriter.Write(item, assetPath, table, assetFolders, backup.Remember);
                    log.AppendLine((item.Overwrites ? "덮어씀: " : "새로 만듦: ") + item.EventPath);
                }
                table.Save();

                if (!RunCommandLine("-diagnostic", log) || !RunCommandLine("-build -export-guids", log))
                {
                    log.AppendLine("검사나 빌드가 실패했습니다. 다시 돌리지 말고 위 기록으로 원인을 먼저 확인해 주세요.");
                    return false;
                }

                foreach (SoundImportItem item in todo)
                {
                    AppendSource(item);
                    // 덮어쓴 이벤트의 앞 음원은 더 쓰이지 않으므로 크레딧 줄을 안 씀으로 바꾼다.
                    if (item.Overwrites) RetireCredit(item);
                    if (item.NeedsCredit) AppendCredit(item);
                }
                finished = true;
            }
            catch (Exception exception)
            {
                log.AppendLine("가져오는 중 오류가 났습니다: " + exception.Message);
                return false;
            }
            finally
            {
                if (!finished) RestoreBackup(backup, log);
            }

            // 넣은 파일 지우기는 가져오기가 다 끝난 뒤에 하고, 지우지 못해도 되돌리지 않는다.
            foreach (SoundImportItem item in todo)
            {
                try
                {
                    var source = new FileInfo(item.SourcePath);
                    if (!source.Exists) continue;
                    if (source.Length != copied[item].Key || source.LastWriteTimeUtc != copied[item].Value)
                    {
                        log.AppendLine($"가져오는 동안 넣은 파일이 바뀌어 지우지 않았습니다. 새 파일이면 다시 가져와 주세요: {item.FileName}");
                        continue;
                    }
                    source.Delete();
                }
                catch (Exception exception)
                {
                    log.AppendLine($"가져오기는 끝났지만 넣은 파일을 지우지 못했습니다. 직접 지워 주세요: {item.FileName} ({exception.Message})");
                }
            }
            backup.Discard();
            EventManager.RefreshBanks();
            // 같은 이름으로 덮어쓴 소리는 길이가 바뀌었을 수 있어, 연출 표의 소리 상자 길이를 지금 소리 길이에 다시 맞춘다.
            if (todo.Any(i => i.Overwrites)) RefitBoxes(log);
            List<SoundImportItem> unlisted = todo.Where(i => EventManager.EventFromPath(i.EventPath) == null).ToList();
            if (unlisted.Count > 0)
            {
                log.AppendLine("빌드와 출처 기록은 끝났지만 Unity의 FMOD 이벤트 목록에 아직 보이지 않는 소리가 있습니다. 메뉴 FMOD > Refresh Banks를 눌러 주세요: " + string.Join(", ", unlisted.Select(i => i.EventPath)));
                return true;
            }
            log.AppendLine($"{todo.Count}개를 가져왔습니다. 출처 목록에 줄을 붙이고 FMOD 이벤트 목록에 보이는 것까지 확인했습니다.");
            return true;
        }

        /// <summary>
        /// 연출 표의 소리 상자 중 길이가 소리 길이와 어긋난 상자를 다시 맞추고 저장한다.
        /// 연출 표 애셋을 사용하며, 상자의 길이 값을 바꾸고 맞춘 수를 log에 적는다.
        /// </summary>
        private static void RefitBoxes(StringBuilder log)
        {
            FxCueTable table = FxSetup.LoadTable();
            int count = FxSoundBoxDrawer.RefitTable(table);
            if (count == 0) return;
            AssetDatabase.SaveAssetIfDirty(table);
            log.AppendLine($"덮어쓴 소리 길이에 맞춰 연출 표의 소리 상자 {count}개의 시간 줄 길이를 다시 맞췄습니다.");
        }

        /// <summary>
        /// 크레딧 표기가 필요하다고 했는데 원작자나 표기 문구가 비었는지 본다.
        /// item을 사용하며, 비었으면 true를 반환한다.
        /// </summary>
        public static bool MissesCredit(SoundImportItem item)
        {
            return item.NeedsCredit && (string.IsNullOrWhiteSpace(item.Author) || string.IsNullOrWhiteSpace(item.CreditText));
        }

        /// <summary>
        /// backup으로 바꾼 파일을 모두 되돌리고 결과를 log에 적는다. 모두 되돌리면 복사본 폴더를 지우고,
        /// 되돌리지 못한 파일이 있으면 그 목록과 복사본 폴더 위치를 남긴다.
        /// </summary>
        private static void RestoreBackup(FileBackup backup, StringBuilder log)
        {
            List<string> failures = backup.Restore();
            if (failures.Count == 0)
            {
                backup.Discard();
                log.AppendLine("바꾼 파일을 모두 가져오기 전으로 되돌렸습니다.");
                return;
            }

            log.AppendLine("되돌리지 못한 파일이 있습니다. 복사본은 다음 폴더에 남겨 두었습니다: " + backup.Dir);
            foreach (string failure in failures) log.AppendLine("  " + failure);
        }

        /// <summary>
        /// FMOD 명령줄을 arguments와 프로젝트 파일로 한 번 돌린다. 창을 띄우지 않고 끝날 때까지 기다리며,
        /// 종료 코드와 출력 끝부분을 log에 적는다. 종료 코드가 0이면 true, 아니거나 시간 안에 끝나지 않으면 false를 반환한다.
        /// </summary>
        private static bool RunCommandLine(string arguments, StringBuilder log)
        {
            var info = new ProcessStartInfo(FMOD_CL, arguments + " \"" + ProjectFile + "\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };

            using (Process process = Process.Start(info))
            {
                Task<string> output = process.StandardOutput.ReadToEndAsync();
                Task<string> error = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(BUILD_TIMEOUT_MS))
                {
                    // 멈추라는 신호만으로는 바로 끝나지 않으므로, 되돌리기 전에 프로세스가 뱅크 파일을 놓을 때까지 기다린다.
                    process.Kill();
                    bool exited = process.WaitForExit(KILL_WAIT_MS);
                    log.AppendLine($"fmodstudiocl {arguments}: {BUILD_TIMEOUT_MS / 1000}초 안에 끝나지 않아 멈췄습니다." + (exited ? "" : " 멈춘 뒤에도 프로세스가 남아 있어 되돌리기가 막힐 수 있습니다."));
                    return false;
                }

                log.AppendLine($"fmodstudiocl {arguments}: 종료 코드 {process.ExitCode}");
                string[] lines = (output.Result + "\n" + error.Result).Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Length > 0).ToArray();
                foreach (string line in lines.Skip(Math.Max(0, lines.Length - LOG_TAIL_LINES))) log.AppendLine("  " + line);
                return process.ExitCode == 0;
            }
        }

        /// <summary>
        /// 출처 목록(SOURCES.md)의 마지막 표 줄 뒤에 item의 파일 이름, 출처, 원본, 라이선스, 이벤트 경로 줄을 붙인다.
        /// </summary>
        private static void AppendSource(SoundImportItem item)
        {
            string row = $"| `Assets/Licensed/Imported/{item.Group}/{item.TargetFileName}` | {_sourceNames[item.SourceIndex]} | {Cell(item.Origin)} | {Cell(item.License)} | 사용자 | `{item.EventPath}` |";
            InsertTableRow(SourcesPath, null, row);
        }

        /// <summary>
        /// 크레딧 목록(CREDITS.md)의 "표기해야 하는 음원" 표 끝에 item의 이벤트 경로, 원작자, 원본, 라이선스, 표기 문구 줄을 붙인다.
        /// 가져오면 이벤트와 뱅크에 들어가므로 상태는 "씀"으로 둔다.
        /// </summary>
        private static void AppendCredit(SoundImportItem item)
        {
            string row = $"| 씀 | `{item.EventPath}` | {Cell(item.Author)} | {Cell(item.Origin)} | {Cell(item.License)} | {Cell(item.CreditText)} |";
            InsertTableRow(CreditsPath, "## 1.", row);
        }

        /// <summary>
        /// 크레딧 목록의 "표기해야 하는 음원" 표에서 item의 이벤트 경로를 쓰는 "씀" 줄을 찾아 상태를 "안 씀"으로 바꾼다. 덮어쓴 앞 음원의 줄이다.
        /// item의 이벤트 경로와 오늘 날짜를 사용하며, CREDITS.md를 바꾼다. 맞는 줄이 없으면 파일을 그대로 둔다.
        /// </summary>
        private static void RetireCredit(SoundImportItem item)
        {
            if (!File.Exists(CreditsPath)) return;
            List<string> lines = File.ReadAllText(CreditsPath, Encoding.UTF8).Replace("\r\n", "\n").Split('\n').ToList();
            int start = lines.FindIndex(l => l.StartsWith("## 1.", StringComparison.Ordinal));
            if (start < 0) return;
            int end = lines.FindIndex(start + 1, l => l.StartsWith("## ", StringComparison.Ordinal));
            if (end < 0) end = lines.Count;

            string used = "| 씀 |";
            string eventCell = "`" + item.EventPath + "`";
            bool changed = false;
            for (int i = start; i < end; i++)
            {
                if (!lines[i].StartsWith(used, StringComparison.Ordinal) || !lines[i].Contains(eventCell)) continue;
                lines[i] = $"| 안 씀(다른 음원으로 덮어씀, {DateTime.Now:yyyy-MM-dd}) |" + lines[i].Substring(used.Length);
                changed = true;
            }
            if (changed) File.WriteAllText(CreditsPath, string.Join("\n", lines), new UTF8Encoding(false));
        }

        /// <summary>
        /// 마크다운 파일 path의 표 끝에 row를 넣는다. section이 있으면 그 글로 시작하는 제목 아래 절의 마지막 표 줄 뒤에,
        /// 없으면 파일 전체의 마지막 표 줄 뒤에 넣는다. 표 줄을 못 찾으면 파일 끝에 붙인다.
        /// </summary>
        private static void InsertTableRow(string path, string section, string row)
        {
            var lines = File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8).Replace("\r\n", "\n").Split('\n').ToList() : new List<string>();
            int start = 0;
            int end = lines.Count;
            if (section != null)
            {
                start = lines.FindIndex(l => l.StartsWith(section, StringComparison.Ordinal));
                if (start < 0) start = 0;
                int next = lines.FindIndex(start + 1, l => l.StartsWith("## ", StringComparison.Ordinal));
                if (next >= 0) end = next;
            }

            int last = -1;
            for (int i = start; i < end; i++)
            {
                if (lines[i].StartsWith("|", StringComparison.Ordinal)) last = i;
            }
            if (last >= 0) lines.Insert(last + 1, row);
            else
            {
                if (lines.Count > 0 && lines[lines.Count - 1].Length == 0) lines.Insert(lines.Count - 1, row);
                else lines.Add(row);
            }
            File.WriteAllText(path, string.Join("\n", lines), new UTF8Encoding(false));
        }

        /// <summary>
        /// 표 칸에 넣을 글을 다듬는다. 줄바꿈과 세로선을 빼고, 비면 "적지 않음"을 돌려준다.
        /// </summary>
        private static string Cell(string text)
        {
            string clean = (text ?? "").Replace("\r", " ").Replace("\n", " ").Replace("|", "/").Trim();
            return clean.Length > 0 ? clean : "적지 않음";
        }
    }
}
