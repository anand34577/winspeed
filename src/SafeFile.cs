using System;
using System.IO;
using System.Text;
using System.Threading;

namespace WinSpeed
{
    /// <summary>File access that survives brief locks (antivirus, backup, sync tools) and power loss.</summary>
    static class SafeFile
    {
        const int Attempts = 4, DelayMs = 60;

        /// <summary>Reads all lines, retrying while another program holds the file. Throws if it stays unreadable.</summary>
        public static string[] ReadAllLines(string path) => Retry(() => File.ReadAllLines(path, Encoding.UTF8));

        /// <summary>
        /// Replaces a file in one step: readers see the old or the new content, never half of it. The data is flushed to
        /// disk first, so a power cut can't leave an empty file behind. The old file is kept as <paramref name="backup"/> if given.
        /// </summary>
        public static void Write(string path, string content, Encoding encoding, string backup = null)
        {
            var tmp = path + ".tmp";
            Retry(() =>
            {
                using (var fs = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    using (var w = new StreamWriter(fs, encoding, 64 * 1024, true)) w.Write(content);
                    fs.Flush(true);
                }
                if (File.Exists(path)) File.Replace(tmp, path, backup);
                else File.Move(tmp, path);
                return true;
            });
        }

        static T Retry<T>(Func<T> action)
        {
            for (int i = 1; ; i++)
            {
                try { return action(); }
                catch (Exception ex) when (i < Attempts && (ex is IOException || ex is UnauthorizedAccessException)
                                           && !(ex is FileNotFoundException) && !(ex is DirectoryNotFoundException))
                {
                    Thread.Sleep(DelayMs);
                }
            }
        }
    }
}
