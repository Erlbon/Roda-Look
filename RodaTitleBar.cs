#nullable disable   // the programs that build this in differ in their nullable setting
// Licensed under the Apache License 2.0.
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Roda.Common
{
    /// <summary>Windows' own title bar, dark or light with the program: Windows leaves it light on a program that has not asked.</summary>
    internal static class RodaTitleBar
    {
        /// <summary>For every window the program opens from now on.</summary>
        public static void MatchAll(Func<bool> dark) =>
            EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler((s, e) => Match((Window)s, dark())));

        public static void Match(Window window, bool dark)
        {
            int on = dark ? 1 : 0;
            DwmSetWindowAttribute(new WindowInteropHelper(window).Handle, 20 /* DWMWA_USE_IMMERSIVE_DARK_MODE */, ref on, sizeof(int));
        }

        [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    }
}
