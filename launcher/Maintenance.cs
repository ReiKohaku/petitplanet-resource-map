using System;
using System.IO;
using System.Linq;

namespace ResourceMapLauncher
{
    /// <summary>
    /// Startup housekeeping: remove stale update extraction folders and cap diagnostic log size.
    /// All failures are swallowed so maintenance never blocks launcher startup.
    /// </summary>
    internal static class Maintenance
    {
        private static readonly TimeSpan ExtractMaxAge = TimeSpan.FromDays(2);
        private static readonly TimeSpan DownloadMaxAge = TimeSpan.FromDays(7);
        private const long MaxLogBytes = 4L * 1024 * 1024;
        private const int MaxLogCopies = 5;

        public static void Run()
        {
            try { CleanUpdateTemp(); } catch { }
            try { CleanDiagnosticLogs(); } catch { }
        }

        private static void CleanUpdateTemp()
        {
            var temp = Path.GetTempPath();
            var updateRoot = Path.Combine(temp, "PetitPlanetUpdate");
            var now = DateTime.UtcNow;

            if (Directory.Exists(updateRoot))
            {
                foreach (var dir in Directory.GetDirectories(updateRoot))
                {
                    var extract = Path.Combine(dir, "extract");
                    if (Directory.Exists(extract) && now - Directory.GetLastWriteTimeUtc(extract) > ExtractMaxAge)
                        TryDeleteDir(extract);

                    if (now - Directory.GetLastWriteTimeUtc(dir) > DownloadMaxAge)
                        TryDeleteDir(dir);
                    else if (Directory.Exists(dir) && !Directory.EnumerateFileSystemEntries(dir).Any())
                        TryDeleteDir(dir);
                }

                foreach (var file in Directory.GetFiles(updateRoot, "*.zip"))
                {
                    if (now - File.GetLastWriteTimeUtc(file) > DownloadMaxAge)
                        TryDeleteFile(file);
                }

                if (!Directory.EnumerateFileSystemEntries(updateRoot).Any())
                    TryDeleteDir(updateRoot);
            }

            foreach (var file in Directory.GetFiles(temp, "PetitPlanet-update*.zip"))
            {
                if (now - File.GetLastWriteTimeUtc(file) > DownloadMaxAge)
                    TryDeleteFile(file);
            }
        }

        private static void CleanDiagnosticLogs()
        {
            var root = AppDomain.CurrentDomain.BaseDirectory;
            var state = Path.Combine(root, "state");
            string[] logs =
            {
                Path.Combine(root, "launcher_startup.log"),
                Path.Combine(state, "launcher.log"),
                Path.Combine(state, "capture-resources.jsonl"),
                Path.Combine(state, "capture-failures.jsonl"),
                Path.Combine(state, "write-auth.jsonl"),
            };

            foreach (var log in logs)
            {
                if (!File.Exists(log)) continue;
                var info = new FileInfo(log);
                if (info.Length > MaxLogBytes)
                    TrimTail(log, MaxLogBytes);

                // Keep at most MaxLogCopies rotated copies (.1, .2, ...), removing the oldest.
                var dir = Path.GetDirectoryName(log)!;
                var name = Path.GetFileName(log);
                var copies = Directory.GetFiles(dir, name + ".*")
                    .Where(p => int.TryParse(Path.GetFileName(p).Substring(name.Length + 1), out _))
                    .OrderByDescending(p =>
                    {
                        int n;
                        return int.TryParse(Path.GetFileName(p).Substring(name.Length + 1), out n) ? n : 0;
                    })
                    .Skip(MaxLogCopies - 1);
                foreach (var copy in copies)
                    TryDeleteFile(copy);
            }
        }

        private static void TrimTail(string path, long maxBytes)
        {
            var tmp = path + ".trim";
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                long skip = fs.Length - maxBytes;
                if (skip > 0) fs.Seek(skip, SeekOrigin.Begin);
                using (var sr = new StreamReader(fs))
                {
                    if (skip > 0) sr.ReadLine(); // discard partial first line
                    var tail = sr.ReadToEnd();
                    File.WriteAllText(tmp, tail);
                }
            }
            File.Delete(path);
            File.Move(tmp, path);
        }

        private static void TryDeleteFile(string path)
        {
            try { File.Delete(path); } catch { }
        }

        private static void TryDeleteDir(string path)
        {
            try { Directory.Delete(path, true); } catch { }
        }
    }
}
