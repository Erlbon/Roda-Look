#nullable disable   // the programs that build this in differ in their nullable setting
// Licensed under the Apache License 2.0.
using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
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

        /// <summary>Where this program keeps what it remembers: in the user's own folder in Roda, or without Roda where Windows keeps programs' settings.</summary>
        public static string ProgramFolder
        {
            get
            {
                string home = Path.Combine(Folder, "Home", Environment.UserName);
                return Path.Combine(Directory.Exists(home) ? home : Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), typeof(RodaSettings).Assembly.GetName().Name);
            }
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
