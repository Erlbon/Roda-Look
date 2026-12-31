using System;
using System.IO;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using System.Windows;
using Roda.Common;
using Xunit;

namespace Roda.Look.Tests
{
    public class RodaSettingsTests
    {
        [Theory]
        [InlineData("Metal Light", false)]
        [InlineData("Ianitor Light", false)]   // what Roda saves for its Light theme
        [InlineData("Wood Light", false)]
        [InlineData("Default", true)]          // what Roda saves for its Dark theme
        [InlineData("Metal Dark", true)]
        [InlineData("Glass", true)]
        public void Roda_s_light_themes_are_light_and_every_other_theme_is_dark(string saved, bool dark) =>
            With("{ \"Language\": \"nb_NO\", \"Theme\" : \"" + saved + "\", \"Volume\": 3 }", _ => Assert.Equal(dark, RodaSettings.IsDark));

        [Fact]
        public void A_Roda_that_has_saved_no_theme_is_dark_and_without_Roda_or_while_it_writes_Windows_decides()
        {
            With("{ }", file =>
            {
                Assert.True(RodaSettings.IsDark);
                Assert.Equal("", RodaSettings.Saved("Language"));

                using (new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    Assert.Null(RodaSettings.Saved("Theme"));

                File.Delete(file);
                Assert.Null(RodaSettings.Saved("Theme"));
                Assert.Equal(RodaSettings.WindowsIsDark, RodaSettings.IsDark);
            });
        }

        [Fact]
        public void Metal_Light_and_Dark_have_the_same_keys()
        {
            Exception failed = null;
            var thread = new Thread(() =>
            {
                try
                {
                    _ = Application.Current;   // wakes the class that makes pack: addresses work
                    Assert.Equal(RodaSettings.Colours(false).Keys.Cast<object>().Select(k => k.ToString()).Order(), RodaSettings.Colours(true).Keys.Cast<object>().Select(k => k.ToString()).Order());
                }
                catch (Exception ex) { failed = ex; }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            Assert.True(thread.Join(TimeSpan.FromSeconds(30)), "the colours test hung");
            Assert.Null(failed);
        }

        [Fact]
        public void What_a_program_kept_in_Windows_folder_comes_along_and_a_file_already_in_Roda_s_folder_stays_as_it_is() => InFolders((before, folder) =>
        {
            Put(before, "connections.json", "saved");
            Put(before, @"logs\deep\one.txt", "log");
            Put(before, "tabs.json", "old");
            Put(folder, "tabs.json", "new");

            Assert.Equal(folder, RodaSettings.BringAlong(before, folder));

            Assert.Equal("saved", File.ReadAllText(Path.Combine(folder, "connections.json")));
            Assert.Equal("log", File.ReadAllText(Path.Combine(folder, @"logs\deep\one.txt")));
            Assert.Equal("new", File.ReadAllText(Path.Combine(folder, "tabs.json")));
            Assert.Equal(new[] { "tabs.json" }, Directory.GetFileSystemEntries(before).Select(Path.GetFileName));   // not copied, so not deleted
        });

        [Fact]
        public void While_one_file_is_in_use_everything_stays_and_the_next_start_brings_it() => InFolders((before, folder) =>
        {
            Put(before, "a.json", "a");
            Put(before, "b.lock", "b");
            using (new FileStream(Path.Combine(before, "b.lock"), FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.Equal(before, RodaSettings.BringAlong(before, folder));
            Assert.Equal("a", File.ReadAllText(Path.Combine(before, "a.json")));
            Assert.Empty(Directory.GetFileSystemEntries(folder));

            Assert.Equal(folder, RodaSettings.BringAlong(before, folder));
            Assert.Equal("a", File.ReadAllText(Path.Combine(folder, "a.json")));
            Assert.False(Directory.Exists(before));
        });

        [Fact]
        public void A_program_s_folder_made_as_administrator_stays_open_to_the_user() => InFolders((before, folder) =>
        {
            RodaSettings.BringAlong(before, folder);
            Put(folder, "settings.json", "");
            var rules = new FileInfo(Path.Combine(folder, "settings.json")).GetAccessControl().GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>();
            Assert.Contains(rules, r => r.IdentityReference.Equals(WindowsIdentity.GetCurrent().User) && r.FileSystemRights == FileSystemRights.FullControl);
        });

        private static void Put(string folder, string file, string text)
        {
            file = Path.Combine(folder, file);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            File.WriteAllText(file, text);
        }

        /// <summary>The home has the rules of Roda's: a file belongs to the account that made it, which an administrator's program does as the administrators.</summary>
        private static void InFolders(Action<string, string> check)
        {
            string root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            DirectoryInfo home = Directory.CreateDirectory(Path.Combine(root, "home"));
            var rules = new DirectorySecurity();
            rules.SetAccessRuleProtection(true, false);
            rules.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User, FileSystemRights.FullControl, AccessControlType.Allow));   // this folder only
            home.SetAccessControl(rules);
            try { check(Path.Combine(root, "windows"), Path.Combine(home.FullName, "Program")); }
            finally { Directory.Delete(root, true); }
        }

        private static void With(string settings, Action<string> check)
        {
            string file = Path.GetTempFileName();
            File.WriteAllText(file, settings);
            RodaSettings.SettingsFile = file;
            try { check(file); }
            finally
            {
                RodaSettings.SettingsFile = null;
                File.Delete(file);
            }
        }
    }
}
