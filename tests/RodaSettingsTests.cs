using System;
using System.IO;
using System.Linq;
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
