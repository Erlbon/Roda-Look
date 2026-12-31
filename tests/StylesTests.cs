using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Roda.Common;
using Xunit;

namespace Roda.Look.Tests
{
    public class StylesTests
    {
        [Fact]
        public void The_styles_are_found_in_the_program_and_drawn_with_its_colours()
        {
            Exception failed = null;
            var thread = new Thread(() =>
            {
                try
                {
                    _ = Application.Current;   // wakes the class that makes pack: addresses work
                    var page = new StackPanel();
                    string program = typeof(StylesTests).Assembly.GetName().Name;
                    foreach (string file in new[] { "Buttons", "Inputs", "ScrollBar", "Popups", "Lists", "Window" })
                        page.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri($"/{program};component/Roda-Look/{file}.xaml", UriKind.Relative) });
                    page.Resources["RodaBarRise"] = Brushes.Red;
                    page.Resources["MenuHeaderButtonSunken"] = Brushes.Green;
                    page.Resources["RodaAccent"] = Brushes.Blue;
                    page.Resources["SettingsTextBoxBackground"] = Brushes.White;

                    var action = new Button { Content = "Go", Style = (Style)page.FindResource("RodaButtonHot") };
                    var view = new Button { Content = "Here", Tag = "sel", Style = (Style)page.FindResource("RodaSegment") };
                    var on = new ToggleButton { Content = "On", IsChecked = true, Style = (Style)page.FindResource("RodaToggle") };
                    var field = new TextBox { Style = (Style)page.FindResource("RodaTextBox") };
                    var bar = new ScrollBar();
                    page.Children.Add(action);
                    page.Children.Add(view);
                    page.Children.Add(on);
                    page.Children.Add(field);
                    var table = new DataGrid { Style = (Style)page.FindResource("RodaTable") };
                    var tip = new ToolTip { Style = (Style)page.FindResource(typeof(ToolTip)) };
                    page.Children.Add(bar);
                    page.Children.Add(table);
                    page.Measure(new Size(200, 200));

                    Assert.Equal(Brushes.Red, ((DecoBorder)VisualTreeHelper.GetChild(action, 0)).Background);
                    Assert.Equal(Brushes.Green, ((DecoBorder)VisualTreeHelper.GetChild(view, 0)).Background);
                    Assert.Equal(Brushes.Blue, ((DecoBorder)VisualTreeHelper.GetChild(on, 0)).Background);
                    Assert.Equal(Brushes.White, ((DecoBorder)VisualTreeHelper.GetChild(field, 0)).Background);
                    Assert.Equal(12, bar.DesiredSize.Width);
                    Assert.Equal(RodaFonts.Text, tip.FontFamily);

                    var window = new Window { Title = "Question", ResizeMode = ResizeMode.NoResize, Resources = page.Resources, Style = (Style)page.FindResource("RodaWindow") };
                    window.ApplyTemplate();
                    Assert.Equal(new[] { "Close" }, Shown(window));
                    window.ResizeMode = ResizeMode.CanResize;
                    Assert.Equal(new[] { "Minimise", "Maximise", "Close" }, Shown(window));
                }
                catch (Exception ex) { failed = ex; }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            Assert.True(thread.Join(TimeSpan.FromSeconds(30)), "the styles test hung");
            Assert.Null(failed);
        }

        private static IEnumerable<string> Shown(Window window) => Buttons(VisualTreeHelper.GetChild(window, 0)).Where(b => b.Visibility == Visibility.Visible).Select(AutomationProperties.GetName);

        private static IEnumerable<Button> Buttons(DependencyObject under) =>
            LogicalTreeHelper.GetChildren(under).OfType<DependencyObject>().SelectMany(child => child is Button b ? new[] { b } : Buttons(child));
    }
}
