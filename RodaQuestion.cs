#nullable disable   // the programs that build this in differ in their nullable setting
// Licensed under the Apache License 2.0, like the rest of this tree.
using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Roda.Common
{
    /// <summary>
    /// A question or a message of Roda and its Spokes (4463A): small, in the window frame, a sign at the left and the buttons at the
    /// lower right, each with its action's name. Needs Window.xaml and a theme's colours.
    /// </summary>
#if RODA_LOOK_PUBLIC
    public
#else
    internal
#endif
    sealed class RodaQuestion : Window
    {
        public const string Information = "M4,0 H10 L14,4 V10 L10,14 H4 L0,10 V4 Z M7,6 V10.5 M7,3.5 V4.4";
        public const string Question = "M4,0 H10 L14,4 V10 L10,14 H4 L0,10 V4 Z M4.8,5 L6,3.5 H8 L9.2,5 V6 L7,7.6 V8.6 M7,10 V10.9";
        public const string Warning = "M7,0 L14,13 H0 Z M7,4.5 V9 M7,10.4 V11.3";
        public const string Error = "M4,0 H10 L14,4 V10 L10,14 H4 L0,10 V4 Z M4.5,4.5 L9.5,9.5 M9.5,4.5 L4.5,9.5";

        private readonly StackPanel _buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };

        public RodaQuestion(string text, string title, UIElement sign)
        {
            text = RodaLanguage.Text(text);
            Title = title;
            SetResourceReference(StyleProperty, "RodaWindow");
            SetResourceReference(BackgroundProperty, "SettingsContentBackground");
            SetResourceReference(ForegroundProperty, "RodaBarText");
            FontFamily = RodaFonts.Text;
            FontSize = RodaFonts.MediumSize;
            SizeToContent = SizeToContent.WidthAndHeight;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            AutomationProperties.SetHelpText(this, text);   // read out when the window opens

            // a text box, so that a path or an error can be marked and copied
            var words = new TextBox
            {
                Text = text, IsReadOnly = true, IsTabStop = false, TextWrapping = TextWrapping.Wrap, MaxWidth = 400, MaxHeight = 420, Style = new Style(typeof(TextBox)),
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, BorderThickness = new Thickness(0), Background = Brushes.Transparent, Padding = new Thickness(0),
            };
            words.SetResourceReference(ForegroundProperty, "RodaBarText");
            Body.Children.Add(words);
            DockPanel.SetDock(sign, Dock.Left);
            Content = new StackPanel { Margin = new Thickness(18, 16, 18, 16), MinWidth = 220, Children = { new DockPanel { Children = { sign, Body } }, _buttons } };
        }

        /// <summary>The text, and under it what a program adds.</summary>
        public StackPanel Body { get; } = new StackPanel { VerticalAlignment = VerticalAlignment.Center };

        /// <summary>What the pressed button stands for; null for Cancel and for a window that was closed.</summary>
        public bool? Answer { get; private set; }

        /// <summary>A button, from the left. Enter presses the default one, and Esc the one that cancels.</summary>
        public Button Add(string action, bool? answer, bool isDefault = false, bool isCancel = false)
        {
            var button = new Button { Content = action, IsDefault = isDefault, IsCancel = isCancel, MinWidth = 86, Margin = new Thickness(_buttons.Children.Count == 0 ? 0 : 8, 0, 0, 0) };
            button.SetResourceReference(StyleProperty, "RodaButton");
            button.Click += (_, _) =>
            {
                Answer = answer;
                Close();
            };
            _buttons.Children.Add(button);
            return button;
        }

        /// <summary>One of the four signs above, in the theme's accent.</summary>
        public static UIElement Sign(string shape)
        {
            var sign = new Path { Data = Geometry.Parse(shape), Width = 24, Height = 24, Stretch = Stretch.Uniform, StrokeThickness = 1.4, Margin = new Thickness(0, 0, 14, 0), VerticalAlignment = VerticalAlignment.Top };
            sign.SetResourceReference(Shape.StrokeProperty, "RodaAccent");
            return sign;
        }

        /// <summary>Asks, and waits. True for the action, false for the other answer, null for Cancel and for a closed window.</summary>
        /// <param name="safe">Enter presses Cancel: for what cannot be undone.</param>
        public static bool? Ask(Window owner, string text, string title, string action, string other = null, string cancel = "Cancel", bool safe = false, string sign = Question)
        {
            var window = new RodaQuestion(text, title, Sign(sign));
            window.Add(action, true, isDefault: !safe);
            if (other != null) window.Add(other, false);
            window.Add(cancel, null, isDefault: safe, isCancel: true);
            return window.Over(owner).Answer;
        }

        /// <summary>Says something, and waits until it is read.</summary>
        public static void Tell(Window owner, string text, string title, string sign = Information)
        {
            var window = new RodaQuestion(text, title, Sign(sign));
            window.Add("OK", true, isDefault: true, isCancel: true);
            window.Over(owner);
        }

        /// <summary>Shows the window over another one, or alone, and waits.</summary>
        public RodaQuestion Over(Window owner)
        {
            if (owner != null) Resources.MergedDictionaries.Add(owner.Resources);   // some programs have the look on their window
            if (owner is { IsVisible: true })
            {
                Owner = owner;
                WindowStartupLocation = WindowStartupLocation.CenterOwner;
                ShowInTaskbar = false;
            }
            ShowDialog();
            return this;
        }
    }
}
