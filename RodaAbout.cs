#nullable disable   // the programs that build this in differ in their nullable setting
// Licensed under the Apache License 2.0, like the rest of this tree.
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Roda.Common
{
    /// <summary>
    /// About, as an entry in a dictionary (Spoke-Sincere, docs/SPOKE-TEMPLATE.md): the word, where it comes from, two meanings, Send feedback,
    /// quiet lines, and "made by erlbon". Needs Window.xaml, a theme's colours, and the assembly metadata BuildDate (yyyy-MM-dd).
    /// </summary>
#if RODA_LOOK_PUBLIC
    public
#else
    internal
#endif
    sealed class RodaAbout : Window
    {
        private const string Sign = "M3,0 H8 L11,3 V8 L8,11 H3 L0,8 V3 Z M5.5,5 V8.6 M5.5,2.5 V3.4";
        // Spoke-Sincere, art/erlbon/erlbon-solid-black.svg, in its 100 x 100 units
        private const string Mark = "M25 6.7 L75 6.7 96.5 44 91 50 96.5 56 75 93.3 63.5 93.3 63.5 79.3 67 79.3 80 57 63.5 57 63.5 43 80 43 67 20.7 56.5 20.7 56.5 93.3 43.5 93.3 43.5 20.7 33 20.7 20 43 36.5 43 36.5 57 20 57 33 79.3 36.5 79.3 36.5 93.3 25 93.3 0 50 Z";
        private const string Erlbon = "https://erlbon.github.io/";

        private readonly bool _norwegian;
        private readonly TextBlock _note = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8), Visibility = Visibility.Collapsed };

        /// <summary>Puts the button that opens About in the window's title bar (4454A).</summary>
        /// <param name="program">The name the user knows; feedback goes to the project Spoke-name.</param>
        /// <param name="word">The name in its syllables, with a raised dot between them.</param>
        /// <param name="origin">What kind of word it is, and where it comes from.</param>
        /// <param name="meaning">What the word means.</param>
        /// <param name="what">What the program is, what it changes on the PC, and when it goes online.</param>
        /// <param name="picture">The program's icon, if it has one.</param>
        /// <param name="built">The line that names the parts the program is built with; a part with a page is a link to it.</param>
        public static void AddTo(Window window, string program, string word, string origin, string meaning, string what, ImageSource picture, bool norwegian, params (string Text, string Page)[] built)
        {
            string title = (norwegian ? "Om " : "About ") + program;
            var button = new Button { Tag = Sign, Height = 24, ToolTip = title };
            AutomationProperties.SetName(button, title);
            button.SetResourceReference(StyleProperty, "RodaWindowButton");
            button.Click += (_, _) => new RodaAbout(window, title, program, word, origin, meaning, what, picture, norwegian, built).ShowDialog();
            WindowFrame.SetTools(window, button);
        }

        private RodaAbout(Window owner, string title, string program, string word, string origin, string meaning, string what, ImageSource picture, bool norwegian, (string, string)[] built)
        {
            _norwegian = norwegian;
            Owner = owner;
            Resources.MergedDictionaries.Add(owner.Resources);   // some programs have the look on their window
            Title = title;
            Width = 660;
            SizeToContent = SizeToContent.Height;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            ShowInTaskbar = false;
            FontFamily = RodaFonts.Text;
            FontSize = RodaFonts.MediumSize;
            SetResourceReference(StyleProperty, "RodaWindow");
            SetResourceReference(BackgroundProperty, "SettingsContentBackground");
            SetResourceReference(ForegroundProperty, "RodaBarText");
            KeyDown += (_, e) => { if (e.Key == Key.Escape) Close(); };

            var head = new DockPanel();
            if (picture != null)
            {
                var icon = new Image { Source = picture, Width = 48, Height = 48, VerticalAlignment = VerticalAlignment.Top };
                DockPanel.SetDock(icon, Dock.Right);
                head.Children.Add(icon);
            }
            TextBlock name = Entry(word, 37), from = Entry(origin, 15);
            name.FontWeight = FontWeights.Bold;
            from.FontStyle = FontStyles.Italic;
            from.Margin = new Thickness(0, 2, 0, 22);
            from.SetResourceReference(TextBlock.ForegroundProperty, "RodaBarMuted");
            head.Children.Add(new StackPanel { Children = { name, from } });

            var send = new Button
            {
                Content = norwegian ? "Send tilbakemelding..." : "Send feedback...", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 14, 0, 12),
                ToolTip = norwegian
                    ? $"Åpner en offentlig side på GitHub, der versjonen av {program} og Windows er fylt inn.\nIngenting blir sendt før du sender det der."
                    : $"Opens a public page on GitHub, with the versions of {program} and Windows filled in.\nNothing is sent until you send it there.",
            };
            send.SetResourceReference(StyleProperty, "RodaButton");
            string date = BuildDate(norwegian);
            send.Click += (_, _) => Open(RodaErrors.Page(program, norwegian ? "**Hva skjedde, eller hva ønsker du deg?**" : "**What happened, or what would you like?**", ""));

            var page = new StackPanel
            {
                Margin = new Thickness(28, 22, 28, 12),
                Children =
                {
                    head, Meaning("1", meaning), Meaning("2", what), send, _note,
                    Quiet(((norwegian ? $"Versjon {Version}, bygd {date}" : $"Version {Version}, built {date}") + "   ·   Apache License 2.0   ·   ", null),
                        (program + (norwegian ? " på GitHub" : " on GitHub"), RodaErrors.Project(program)), ("   ·   ", null), ("the Roda Works", "https://github.com/Erlbon/Roda")),
                    Quiet(built),
                },
            };

            var mark = new Path { Data = Geometry.Parse(Mark), Stretch = Stretch.Uniform, Width = 28, Height = 28, Cursor = Cursors.Hand, ToolTip = Erlbon };
            mark.Fill = Foreground is SolidColorBrush { Color.G: > 127 } ? Brushes.White : Brushes.Black;   // only these two, by the theme
            mark.MouseLeftButtonUp += (_, _) => Open(Erlbon);
            DockPanel.SetDock(mark, Dock.Right);
            TextBlock by = Quiet((norwegian ? "laget av erlbon" : "made by erlbon", Erlbon));
            by.Margin = new Thickness(0);
            by.VerticalAlignment = VerticalAlignment.Center;
            var bottom = new Border { BorderThickness = new Thickness(0, 1, 0, 0), Child = new DockPanel { Margin = new Thickness(24, 10, 24, 10), Children = { mark, by } } };
            bottom.SetResourceReference(Border.BorderBrushProperty, "RodaBarLine");
            Content = new StackPanel { Children = { page, bottom } };
        }

        private static string Version => typeof(RodaAbout).Assembly.GetName().Version is var v && v.Revision > 0 ? v.ToString() : v.ToString(3);

        private static string BuildDate(bool norwegian)
        {
            string date = typeof(RodaAbout).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().First(a => a.Key == "BuildDate").Value;
            return DateTime.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture)
                .ToString(norwegian ? "d. MMM yyyy" : "d MMM yyyy", norwegian ? CultureInfo.GetCultureInfo("nb-NO") : CultureInfo.InvariantCulture);
        }

        private static TextBlock Entry(string text, double size) => new TextBlock { Text = text, FontFamily = new FontFamily("Georgia"), FontSize = size, TextWrapping = TextWrapping.Wrap };

        private static DockPanel Meaning(string number, string text)
        {
            TextBlock n = Entry(number, 16.5);
            n.FontWeight = FontWeights.Bold;
            n.Width = 30;
            DockPanel.SetDock(n, Dock.Left);
            return new DockPanel { Margin = new Thickness(0, 0, 0, 10), Children = { n, Entry(text, 16.5) } };
        }

        private TextBlock Quiet(params (string Text, string Page)[] parts)
        {
            var line = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
            line.SetResourceReference(TextBlock.ForegroundProperty, "RodaBarMuted");
            foreach (var (text, page) in parts)
            {
                if (page == null) { line.Inlines.Add(text); continue; }
                var link = new Hyperlink(new Run(text)) { TextDecorations = null, ToolTip = page };
                link.SetResourceReference(TextElement.ForegroundProperty, "RodaAccent");
                link.Click += (_, _) => Open(page);
                line.Inlines.Add(link);
            }
            return line;
        }

        private void Open(string page)
        {
            try { Process.Start(new ProcessStartInfo(page) { UseShellExecute = true })?.Dispose(); }
            catch (Win32Exception e)
            {
                _note.Text = (_norwegian ? "Kunne ikke åpne siden: " : "Could not open the page: ") + e.Message;
                _note.Visibility = Visibility.Visible;
            }
        }
    }
}
