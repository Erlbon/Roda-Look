#nullable disable   // the programs that build this in differ in their nullable setting
// Licensed under the Apache License 2.0, like the rest of this tree.
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace Roda.Common
{
    /// <summary>What a program does with an error it did not expect: it says so in Roda's small window and keeps working, or says so and closes when it cannot go on.</summary>
#if RODA_LOOK_PUBLIC
    public
#else
    internal
#endif
    static class RodaErrors
    {
        private static bool _open;
        private static string _last;
        private static DateTime _seen;

        /// <summary>Call as soon as the program has its Application. An error the program handles itself is left alone.</summary>
        /// <param name="program">The name the user knows; feedback goes to the project Spoke-name.</param>
        public static void Catch(Application app, string program, bool norwegian = false)
        {
            if (Environment.GetEnvironmentVariable("CI") != null) return;   // the start test on a build computer must see the program end
            app.DispatcherUnhandledException += (_, e) =>
            {
                if (e.Handled) return;
                e.Handled = true;
                // without a window the program would stay running unseen
                bool ends = !app.Windows.OfType<Window>().Any(w => w.IsVisible);
                Show(app, program, norwegian, e.Exception, ends);
                if (ends) Environment.Exit(1);
            };
            // on another thread, or before the program runs: .NET ends the program when this returns
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
                app.Dispatcher.Invoke(() => Show(app, program, norwegian, (Exception)e.ExceptionObject, true), DispatcherPriority.Send, CancellationToken.None, TimeSpan.FromSeconds(5));
        }

        private static void Show(Application app, string program, bool norwegian, Exception error, bool ends)
        {
            error = error.GetBaseException();
            string what = Details(error);
            // an error in drawing, or at every tick of a clock, comes back at once and would show window after window
            bool again = what == _last && DateTime.UtcNow - _seen < TimeSpan.FromSeconds(3);
            _seen = DateTime.UtcNow;
            if (_open || again) return;
            _open = true;
            try
            {
                string text = norwegian
                    ? ends ? $"{program} må lukkes fordi noe gikk galt." : $"Noe gikk galt, og {program} fikk ikke fullført det. Du kan jobbe videre."
                    : ends ? $"{program} has to close because something went wrong." : $"Something went wrong, and {program} could not finish it. You can keep working.";
                var window = new RodaQuestion(text + "\n\n" + error.Message, program, RodaQuestion.Sign(RodaQuestion.Error));
                window.Add(norwegian ? "Send tilbakemelding..." : "Send feedback...", true);
                window.Add(ends ? norwegian ? "Lukk" : "Close" : norwegian ? "Jobb videre" : "Keep working", null, isDefault: true, isCancel: true);
                Window owner = app.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) ?? app.MainWindow;
                if (window.Over(owner == window ? null : owner).Answer == true) Send(program, norwegian, what);
            }
            finally
            {
                _open = false;
                _last = what;
                _seen = DateTime.UtcNow;
            }
        }

        private static void Send(string program, bool norwegian, string what)
        {
            try { Process.Start(new ProcessStartInfo(Page(program, "", what)) { UseShellExecute = true })?.Dispose(); }
            catch (Win32Exception)
            {
                RodaQuestion.Tell(null, (norwegian ? "Ingen nettleser åpnet seg. Siden er " : "No web browser opened. The page is ") + Project(program) + "/issues/new", program, RodaQuestion.Warning);
            }
        }

        internal static string Project(string program) => "https://github.com/Erlbon/Spoke-" + program;

        /// <summary>A new issue, with room to write under the question, and the versions. Never the PC's name or any address: the page is public.</summary>
        internal static string Page(string program, string question, string details)
        {
            string body = $"{question}\n\n\n---\n{program} {typeof(RodaErrors).Assembly.GetName().Version}, Windows {Environment.OSVersion.Version}\n\n{details}";
            return Project(program) + "/issues/new?body=" + Uri.EscapeDataString(body.Length > 2500 ? body.Substring(0, 2500) : body);
        }

        /// <summary>The kind of error and where in the code it happened. Not its text, nor the folders of the PC it was built on: the page is public, and the text can name the user's files.</summary>
        internal static string Details(Exception error) =>
            error.GetType() + "\n" + Regex.Replace(error.StackTrace ?? "", @" in .*[\\/](?=[^\\/]+:line \d+)", " in ");
    }
}
