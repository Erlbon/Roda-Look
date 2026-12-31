using System;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using Roda.Common;
using Xunit;

namespace Roda.Look.Tests
{
    public class WindowPlaceTests
    {
        private readonly string _file = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "window.txt");

        [Fact]
        public void A_window_opens_where_it_was_left_and_as_large()
        {
            Assert.Equal(new Rect(60, 70, 420, 330), OpenAndClose("60 70 480 400 0", out WindowState state));
            Assert.Equal(WindowState.Normal, state);
        }

        [Fact]
        public void A_window_left_on_a_screen_that_is_gone_opens_on_one_that_is_there()
        {
            Rect at = OpenAndClose("90000 90000 190000 190000 1", out WindowState state);
            Assert.Equal(WindowState.Maximized, state);
            Assert.True(at.Width <= SystemParameters.VirtualScreenWidth * 4 && at.Left < 90000 && at.Top < 90000, at.ToString());
        }

        [Theory]
        [InlineData("")]
        [InlineData("1 2 3")]
        [InlineData("a window")]
        [InlineData("5 5 5 5 0")]
        public void A_damaged_file_gives_the_programs_own_size(string saved)
        {
            Rect at = OpenAndClose(saved, out _);
            Assert.True(at.Width > 5 && at.Height > 5, at.ToString());
        }

        /// <summary>Makes the window without showing it, and reads its place in pixels.</summary>
        private Rect OpenAndClose(string saved, out WindowState state)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_file));
            File.WriteAllText(_file, saved);
            Rect at = default;
            WindowState found = default;
            Exception failed = null;
            var thread = new Thread(() =>
            {
                try
                {
                    var window = new Window { Width = 300, Height = 200, ShowInTaskbar = false };
                    WindowPlace.RememberIn(window, _file);
                    new WindowInteropHelper(window).EnsureHandle();
                    found = window.WindowState;
                    window.Close();
                    string[] now = File.ReadAllText(_file).Split(' ');
                    at = new Rect(new Point(int.Parse(now[0]), int.Parse(now[1])), new Point(int.Parse(now[2]), int.Parse(now[3])));
                }
                catch (Exception e) { failed = e; }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            thread.Join();
            Directory.Delete(Path.GetDirectoryName(_file), true);
            if (failed != null) throw new Exception("in the window", failed);
            state = found;
            return at;
        }
    }
}
