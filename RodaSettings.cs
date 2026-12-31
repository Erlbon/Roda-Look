#nullable disable   // the programs that build this in differ in their nullable setting
// Licensed under the Apache License 2.0.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using Microsoft.Win32;

namespace Roda.Common
{
    /// <summary>What a program beside Roda takes from Roda's settings, first of all whether it is light or dark. Without Roda it follows Windows.</summary>
    internal static class RodaSettings
    {
        // the names Roda saves for its light themes (ThemeNames.cs there); every other one is dark
        private static readonly string[] LightThemes = { "Light", "Ianitor Light", "Metal Light", "Wood Light" };

        private static string _file;

        /// <summary>The Roda folder the user chose, or its default (Roda's RodaFolder.cs).</summary>
        public static string Folder
        {
            get
            {
                using RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Roda");
                return key?.GetValue("Folder") is string chosen && chosen.Length > 0 ? chosen : Path.Combine(Path.GetPathRoot(Environment.SystemDirectory), "Roda");
            }
        }

        /// <summary>Roda's settings file: where the program was told it is, else in Roda's folder or, for a Roda that is not installed, in the profile.</summary>
        public static string SettingsFile
        {
            get
            {
                if (_file != null) return _file;
                string installed = Path.Combine(Folder, "Home", Environment.UserName, "settings.json");
                return File.Exists(installed) ? installed : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Roda", "settings.json");
            }
            set => _file = value;
        }

        /// <summary>Where a program keeps what it remembers: in the user's own folder in Roda, or without Roda where Windows keeps programs' settings.</summary>
        public static string ProgramFolder(string program)
        {
            string home = Path.Combine(Folder, "Home", Environment.UserName);
            return Path.Combine(Directory.Exists(home) ? home : Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), program);
        }

        /// <summary>The same place, for a program that first kept its files in <paramref name="before"/>, one of Windows' folders: they are brought along.
        /// Without Roda they stay there. Ask once and keep the answer: a file that is in use now can be free a moment later.</summary>
        public static string ProgramFolder(string program, string before)
        {
            string home = Path.Combine(Folder, "Home", Environment.UserName);
            return Directory.Exists(home) ? BringAlong(before, Path.Combine(home, program)) : before;
        }

        /// <summary>All or nothing: when one file cannot be copied (the earlier version still runs), <paramref name="before"/> stays the place until the
        /// next start. An old file goes only when its copy has arrived, and never replaces one that is in <paramref name="folder"/> already.</summary>
        internal static string BringAlong(string before, string folder)
        {
            using var one = new Mutex(false, "Roda.BringAlong." + Path.GetFileName(folder), new NamedWaitHandleOptions { CurrentUserOnly = true, CurrentSessionOnly = true });
            try { one.WaitOne(); }
            catch (AbandonedMutexException) { }   // the other start was ended halfway: this one goes on from there
            try
            {
                if (CopyAll(before, folder) is not { } arrived) return before;
                foreach (string old in arrived) TryDelete(old);
                DeleteEmpty(before);
                return folder;
            }
            finally { one.ReleaseMutex(); }
        }

        /// <summary>The files that were copied, or null when one could not be: then none is.</summary>
        private static List<string> CopyAll(string before, string folder)
        {
            var arrived = new List<string>();
            string InFolder(string old) => Path.Combine(folder, Path.GetRelativePath(before, old));
            string next = null;
            try
            {
                MakeFolder(folder);
                if (!Directory.Exists(before)) return arrived;
                foreach (string old in Directory.GetFiles(before, "*", SearchOption.AllDirectories))
                {
                    if (File.Exists(InFolder(old))) continue;
                    next = InFolder(old) + ".tmp";
                    Directory.CreateDirectory(Path.GetDirectoryName(next));
                    File.Copy(old, next, overwrite: true);
                    File.Move(next, InFolder(old));   // in one step: a stop halfway never leaves half a file under the real name
                    arrived.Add(old);
                }
                return arrived;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                if (next != null) TryDelete(next);
                foreach (string old in arrived) TryDelete(InFolder(old));
                return null;
            }
        }

        private static void DeleteEmpty(string folder)
        {
            try
            {
                foreach (string inside in Directory.GetDirectories(folder)) DeleteEmpty(inside);
                Directory.Delete(folder);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }   // not there, or something is still in it
        }

        private static void TryDelete(string file)
        {
            try { File.Delete(file); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }
        }

        /// <summary>A folder made as administrator would belong to the administrators alone: this one, and what is made in it, stays the user's too.</summary>
        internal static void MakeFolder(string folder)
        {
            if (Directory.Exists(folder)) return;
            DirectoryInfo made = Directory.CreateDirectory(folder);
            try
            {
                DirectorySecurity rules = made.GetAccessControl();
                rules.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User, FileSystemRights.FullControl,
                    InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
                made.SetAccessControl(rules);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is PlatformNotSupportedException || e is InvalidOperationException) { }   // a drive without permissions
        }

        /// <summary>One text from Roda's settings: "" when Roda has not saved it, null when there is no Roda to follow.</summary>
        public static string Saved(string name)
        {
            string file = SettingsFile;
            if (!File.Exists(file)) return null;
            try
            {
                using var reader = new StreamReader(new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete));
                return Regex.Match(reader.ReadToEnd(), "\"" + name + "\"\\s*:\\s*\"([^\"]*)\"").Groups[1].Value;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { return null; }   // Roda is writing it
        }

        public static bool IsDark => Saved("Theme") is string theme ? !LightThemes.Contains(theme, StringComparer.OrdinalIgnoreCase) : WindowsIsDark;

        public static bool WindowsIsDark =>
            Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is 0;

        /// <summary>Metal Light's or Dark's colours, for the program's resources.</summary>
        public static ResourceDictionary Colours(bool dark) => new ResourceDictionary
        {
            Source = new Uri("/" + typeof(RodaSettings).Assembly.GetName().Name + ";component/Roda-Look/" + (dark ? "Dark" : "MetalLight") + ".xaml", UriKind.Relative),
        };
    }
}
