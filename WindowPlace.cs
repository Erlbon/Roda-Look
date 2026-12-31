#nullable disable   // the programs that build this in differ in their nullable setting
// Licensed under the Apache License 2.0, like the rest of this tree.
using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Roda.Common
{
    /// <summary>Opens a program's window where the user left it, and as large, also after a screen is gone or has become smaller.</summary>
#if RODA_LOOK_PUBLIC
    public
#else
    internal
#endif
    static class WindowPlace
    {
        /// <summary>Call before the window is shown. Another kind of window of the same program needs a name of its own.</summary>
        public static void Remember(Window window, string program, string name = "window") => RememberIn(window, Path.Combine(RodaSettings.ProgramFolder(program), name + ".txt"));

        internal static void RememberIn(Window window, string file)
        {
            window.SourceInitialized += (_, _) => Restore(window, file);
            window.Closing += (_, _) => Save(window, file);
        }

        private static void Restore(Window window, string file)
        {
            int[] saved;
            try { saved = File.ReadAllText(file).Split(' ').Select(int.Parse).ToArray(); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is FormatException || e is OverflowException) { return; }
            if (saved.Length != 5) return;

            var at = new Box { Left = saved[0], Top = saved[1], Right = saved[2], Bottom = saved[3] };
            var screen = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (at.Right <= at.Left || at.Bottom <= at.Top || !GetMonitorInfo(MonitorFromRect(ref at, 2 /* the nearest */), ref screen)) return;

            at = Inside(at, screen);
            // a second window of the program would hide the first
            for (int step = 0; step < 10 && Taken(at); step++)
                at = Inside(new Box { Left = at.Left + 32, Top = at.Top + 32, Right = at.Right + 32, Bottom = at.Bottom + 32 }, screen);

            var place = new Placement { Size = Marshal.SizeOf<Placement>(), Normal = at };   // Show 0: WPF shows it
            IntPtr handle = new WindowInteropHelper(window).Handle;
            SetWindowPlacement(handle, ref place);
            // on a screen with another scaling the first call moves the window there, and WPF then resizes it
            SetWindowPlacement(handle, ref place);
            if (saved[4] == 1) window.WindowState = WindowState.Maximized;
        }

        private static void Save(Window window, string file)
        {
            var place = new Placement { Size = Marshal.SizeOf<Placement>() };
            if (!GetWindowPlacement(new WindowInteropHelper(window).Handle, ref place)) return;
            bool large = place.Show == 3 /* maximised */ || place.Show == 2 /* minimised */ && (place.Flags & 2 /* and maximised before that */) != 0;
            Box at = place.Normal;
            var screen = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (GetMonitorInfo(MonitorFromRect(ref at, 2 /* the nearest */), ref screen)
                && at.Right - at.Left >= screen.Whole.Right - screen.Whole.Left && at.Bottom - at.Top >= screen.Whole.Bottom - screen.Whole.Top) return;   // a program's own full screen
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(file));
                File.WriteAllText(file, $"{at.Left} {at.Top} {at.Right} {at.Bottom} {(large ? 1 : 0)}");
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { }   // it opens at its usual place next time
        }

        /// <summary>A placement counts from the corner of the work area, not of the screen: there the work area starts at the screen's corner.</summary>
        private static Box Inside(Box at, MonitorInfo screen)
        {
            int width = Math.Min(at.Right - at.Left, screen.Work.Right - screen.Work.Left), height = Math.Min(at.Bottom - at.Top, screen.Work.Bottom - screen.Work.Top);
            int left = Math.Clamp(at.Left, screen.Whole.Left, screen.Whole.Left + screen.Work.Right - screen.Work.Left - width);
            int top = Math.Clamp(at.Top, screen.Whole.Top, screen.Whole.Top + screen.Work.Bottom - screen.Work.Top - height);
            return new Box { Left = left, Top = top, Right = left + width, Bottom = top + height };
        }

        private static bool Taken(Box at)
        {
            bool taken = false;
            EnumWindows((other, _) =>
            {
                var place = new Placement { Size = Marshal.SizeOf<Placement>() };
                taken = IsWindowVisible(other) && GetWindowPlacement(other, ref place) && place.Normal.Equals(at);
                return !taken;
            }, IntPtr.Zero);
            return taken;
        }

        private delegate bool EachWindow(IntPtr window, IntPtr nothing);

        [StructLayout(LayoutKind.Sequential)]
        private struct Box { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct Placement { public int Size, Flags, Show, MinX, MinY, MaxX, MaxY; public Box Normal; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo { public int Size; public Box Whole, Work; public int Flags; }

        [DllImport("user32.dll")] private static extern bool EnumWindows(EachWindow each, IntPtr nothing);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] private static extern bool GetWindowPlacement(IntPtr window, ref Placement place);
        [DllImport("user32.dll")] private static extern bool SetWindowPlacement(IntPtr window, ref Placement place);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromRect(ref Box at, int otherwise);
        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    }
}
