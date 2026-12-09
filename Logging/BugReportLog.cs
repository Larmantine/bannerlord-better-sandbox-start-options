using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using SandboxStartCustomization.Core.AutoTest;
using SandboxStartCustomization.Core.Logging;
using TaleWorlds.Library;
using TaleWorlds.ModuleManager;

namespace SandboxStartCustomization.Logging
{
    /// <summary>
    /// The silent bug-report log (D-009, release plan step 4). One file per game session in the game's user folder,
    /// <c>Logs\BetterSandboxStartOptions</c> (facts section 15), created at the first entry; the newest 5 are kept, each up
    /// to 1 MB. Every entry is scrubbed of private values first, and the same text goes to the game log (S7).
    /// Nothing here throws into the game: the first failure of the file goes to the game log and turns the file off.
    /// </summary>
    internal static class BugReportLog
    {
        internal const string ModuleId = "BetterSandboxStartOptions";

        /// <summary>The prefix of every line this mod writes to the game log.</summary>
        internal const string Prefix = "[" + ModuleId + "] ";

        private const string FinalLine = "Log full (1 MB): later entries are only in the game log.";

        private static readonly object Gate = new object();
        private static readonly Encoding Utf8 = new UTF8Encoding(false);

        private static LogScrubber _scrubber;
        private static LogBudget _budget;
        private static string _filePath;
        private static bool _fileOff;

        /// <summary>Writes an entry to the game log and to this session's log file.</summary>
        internal static void Write(string text)
        {
            lock (Gate)
            {
                string clean;
                try
                {
                    _scrubber = _scrubber ?? CreateScrubber();
                    clean = _scrubber.Scrub(text);
                    Debug.Print(Prefix + clean);
                }
                catch (Exception)
                {
                    // No scrubber, no game log: there is nowhere left to report to, and unscrubbed text must not be written.
                    return;
                }

                if (_fileOff)
                {
                    return;
                }

                try
                {
                    DateTime now = DateTime.Now;
                    if (_filePath == null)
                    {
                        Open(now);
                    }

                    Append(LogFormat.Lines(now, clean).SelectMany(_budget.Admit).ToList());
                }
                catch (Exception exception)
                {
                    TurnFileOff(exception);
                }
            }
        }

        /// <summary>
        /// Builds the text inside the log's own guard, so a failure to describe the game never reaches the caller
        /// (release review F2): the entry then says what could not be described.
        /// </summary>
        internal static void Write(Func<string> describe)
        {
            string text;
            try
            {
                text = describe();
            }
            catch (Exception exception)
            {
                text = "(entry could not be built: " + exception.GetType().Name + ")";
            }

            Write(text);
        }

        /// <summary>An error with its stack trace.</summary>
        internal static void Error(string what, Exception exception)
        {
            Write(what + ": " + exception);
        }

        private static void Open(DateTime now)
        {
            string folder = Folder();
            Directory.CreateDirectory(folder);
            foreach (string name in LogRetention.ToDelete(ListFiles(folder)))
            {
                try
                {
                    File.Delete(Path.Combine(folder, name));
                }
                catch (Exception)
                {
                    // Another running game may hold it open; a later session deletes it (release plan S6).
                }
            }

            _budget = new LogBudget(FinalLine);
            _filePath = Path.Combine(folder, LogRetention.FileName(now, System.Diagnostics.Process.GetCurrentProcess().Id));
            Append(Header(now).Select(_scrubber.Scrub).SelectMany(_budget.Admit).ToList());
        }

        /// <summary>The game's user folder (facts section 15); only under <c>SSC_AUTOTEST=1</c> may R3 redirect it (S1).</summary>
        private static string Folder()
        {
            return LogFolder.Choose(
                Environment.GetEnvironmentVariable(AutoTestGate.Variable),
                Environment.GetEnvironmentVariable(AutoTestGate.LogDirVariable),
                () =>
                {
                    var probe = new PlatformFilePath(new PlatformDirectoryPath(PlatformFileType.User, "Logs/" + ModuleId), "probe");
                    return Path.GetDirectoryName(FileHelper.GetFileFullPath(probe));
                });
        }

        /// <summary>The file names in the folder, or null when it cannot be listed (then nothing is deleted).</summary>
        private static List<string> ListFiles(string folder)
        {
            try
            {
                return Directory.GetFiles(folder, LogRetention.SearchPattern).Select(Path.GetFileName).ToList();
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static IEnumerable<string> Header(DateTime now)
        {
            List<ModuleInfo> modules = ActiveModules();
            ModuleInfo self = modules.FirstOrDefault(module => module.Id == ModuleId);
            yield return "Better Sandbox Start Options " + (self != null ? self.Version.ToString() : "(version unknown)") + ", bug-report log";
            yield return "Session " + now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " (local time)";
            yield return "Modules: " + (modules.Count == 0 ? "(unknown)" : string.Join(", ", modules.Select(module => module.Id + " " + module.Version)));
            yield return "Private values appear as " + string.Join(", ", LogTokens.Profile, LogTokens.Documents, LogTokens.Game, LogTokens.User, LogTokens.Pc) + ".";
            yield return string.Empty;
        }

        private static List<ModuleInfo> ActiveModules()
        {
            try
            {
                return ModuleHelper.GetActiveModules().ToList();
            }
            catch (Exception)
            {
                return new List<ModuleInfo>();
            }
        }

        private static void Append(IReadOnlyCollection<string> lines)
        {
            if (lines.Count > 0)
            {
                File.AppendAllText(_filePath, string.Join("\n", lines) + "\n", Utf8);
            }
        }

        private static void TurnFileOff(Exception exception)
        {
            _fileOff = true;
            try
            {
                Debug.Print(Prefix + "Bug-report log file off: " + _scrubber.Scrub(exception.GetType().Name + ": " + exception.Message));
            }
            catch (Exception)
            {
                // The game log was the last place to report to.
            }
        }

        /// <summary>The private values of this PC (release plan step 3). A value that cannot be read is left out.</summary>
        private static LogScrubber CreateScrubber()
        {
            string profile = Read(() => Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
            return new LogScrubber(new[]
            {
                PrivateValue.Folder(Read(() => Environment.GetFolderPath(Environment.SpecialFolder.Personal)), LogTokens.Documents),
                PrivateValue.Folder(Read(GameFolder), LogTokens.Game),
                PrivateValue.Folder(profile, LogTokens.Profile),
                PrivateValue.Folder(Read(() => ShortPath(profile)), LogTokens.Profile),
                PrivateValue.Name(Read(() => Environment.UserName), LogTokens.User),
                PrivateValue.Name(Read(() => Path.GetFileName(profile?.TrimEnd('\\', '/'))), LogTokens.User),
                PrivateValue.Name(Read(() => Environment.MachineName), LogTokens.Pc),
            }.SelectMany(values => values));
        }

        private static string Read(Func<string> read)
        {
            try
            {
                return read();
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>The game folder: the executable runs in <c>bin\Win64_Shipping_Client</c> under it.</summary>
        private static string GameFolder()
        {
            return Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", ".."));
        }

        /// <summary>The 8.3 form of a path, which TEMP often uses; null when it has none.</summary>
        private static string ShortPath(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            var buffer = new StringBuilder(1024);
            uint length = GetShortPathName(path, buffer, (uint)buffer.Capacity);
            return length == 0 || length >= buffer.Capacity ? null : buffer.ToString();
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern uint GetShortPathName(string longPath, StringBuilder shortPath, uint bufferLength);
    }
}
