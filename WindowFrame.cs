#nullable disable   // the programs that build this in differ in their nullable setting
// Licensed under the Apache License 2.0, like the rest of this tree.
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace Roda.Common
{
    /// <summary>
    /// What the window frame in Window.xaml (4453A) needs from Windows: the cut corners of the window itself, the window buttons'
    /// work, and the room a maximised window must leave. Windows still moves, snaps, maximises and resizes the window.
    /// </summary>
#if RODA_LOOK_PUBLIC
    public
#else
    internal
#endif
    static class WindowFrame
    {
        /// <summary>The length of each corner's cut. Set by the RodaWindow style, which gives the window everything else.</summary>
        public static readonly DependencyProperty CutProperty = DependencyProperty.RegisterAttached("Cut", typeof(double), typeof(WindowFrame), new PropertyMetadata(0.0, OnCut));

        public static double GetCut(DependencyObject window) => (double)window.GetValue(CutProperty);

        public static void SetCut(DependencyObject window, double cut) => window.SetValue(CutProperty, cut);

        /// <summary>How far Windows lays a maximised window past the work area; the frame stays inside it.</summary>
        public static readonly DependencyProperty OverhangProperty = DependencyProperty.RegisterAttached("Overhang", typeof(Thickness), typeof(WindowFrame), new PropertyMetadata(new Thickness()));

        public static Thickness GetOverhang(DependencyObject window) => (Thickness)window.GetValue(OverhangProperty);

        /// <summary>The program's own buttons, in the title bar beside the window buttons (4454A).</summary>
        public static readonly DependencyProperty ToolsProperty = DependencyProperty.RegisterAttached("Tools", typeof(UIElement), typeof(WindowFrame));

        public static UIElement GetTools(DependencyObject window) => (UIElement)window.GetValue(ToolsProperty);

        public static void SetTools(DependencyObject window, UIElement tools) => window.SetValue(ToolsProperty, tools);

        private static void OnCut(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var window = (Window)d;
            if ((double)e.OldValue != 0) return;
            void Does(ICommand command, Action<Window> act) => window.CommandBindings.Add(new CommandBinding(command, (_, _) => act(window)));
            Does(SystemCommands.MinimizeWindowCommand, SystemCommands.MinimizeWindow);
            Does(SystemCommands.MaximizeWindowCommand, SystemCommands.MaximizeWindow);
            Does(SystemCommands.RestoreWindowCommand, SystemCommands.RestoreWindow);
            Does(SystemCommands.CloseWindowCommand, SystemCommands.CloseWindow);
            window.DpiChanged += (_, _) => Fit(window);
            window.SourceInitialized += (_, _) =>
            {
                // WPF's own SizeChanged comes before a window that is as high as its content has its new size
                HwndSource.FromHwnd(new WindowInteropHelper(window).Handle).AddHook((IntPtr handle, int message, IntPtr wParam, IntPtr lParam, ref bool handled) =>
                {
                    if (message == 0x0005 /* WM_SIZE */) Fit(window);
                    return IntPtr.Zero;
                });
                Fit(window);
                // WPF measures such a window with Windows' own title bar still on it
                window.InvalidateMeasure();
            };
        }

        private static void Fit(Window window)
        {
            IntPtr handle = new WindowInteropHelper(window).Handle;
            if (IsIconic(handle) || !GetWindowRect(handle, out Box at)) return;
            DpiScale dpi = VisualTreeHelper.GetDpi(window);

            if (IsZoomed(handle))
            {
                SetWindowRgn(handle, IntPtr.Zero, true);
                var screen = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
                if (!GetMonitorInfo(MonitorFromWindow(handle, 2 /* the nearest */), ref screen)) return;
                Box work = screen.Work;
                window.SetValue(OverhangProperty, new Thickness(
                    Math.Max(0, work.Left - at.Left) / dpi.DpiScaleX, Math.Max(0, work.Top - at.Top) / dpi.DpiScaleY,
                    Math.Max(0, at.Right - work.Right) / dpi.DpiScaleX, Math.Max(0, at.Bottom - work.Bottom) / dpi.DpiScaleY));
                return;
            }

            window.SetValue(OverhangProperty, new Thickness());
            Spot[] shape = Corners(at.Right - at.Left, at.Bottom - at.Top, (int)Math.Round(GetCut(window) * dpi.DpiScaleX));
            SetWindowRgn(handle, CreatePolygonRgn(shape, shape.Length, 1), true);   // Windows owns the region from here
        }

        /// <summary>The eight corners of a box with its four corners cut, clockwise from the top left, in pixels.</summary>
        private static Spot[] Corners(int width, int height, int cut) => new[]
        {
            At(cut, 0), At(width - cut, 0), At(width, cut), At(width, height - cut),
            At(width - cut, height), At(cut, height), At(0, height - cut), At(0, cut),
        };

        private static Spot At(int x, int y) => new Spot { X = x, Y = y };

        [StructLayout(LayoutKind.Sequential)]
        private struct Spot { public int X, Y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct Box { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo { public int Size; public Box Whole, Work; public int Flags; }

        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")] private static extern bool IsZoomed(IntPtr window);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr window, out Box at);
        [DllImport("user32.dll")] private static extern int SetWindowRgn(IntPtr window, IntPtr region, bool redraw);
        [DllImport("gdi32.dll")] private static extern IntPtr CreatePolygonRgn(Spot[] corners, int count, int fill);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr window, int otherwise);
        [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    }
}
