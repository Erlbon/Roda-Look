#nullable disable   // the programs that build this in differ in their nullable setting
// Licensed under the Apache License 2.0.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;

namespace Roda.Common
{
    /// <summary>Shows a program that is written in English in Norwegian when Roda is, or without Roda when Windows is. The program's Norwegian.json, beside
    /// its project file, maps each English text as the code writes it ({0}, {1} for what is filled in) to its Norwegian. What a TextBlock, a button, a
    /// header, a tooltip, a window's title or a screen reader's name shows is replaced as it is shown, so the code stays as it is. Bound text is not: it
    /// is the user's data, or comes through <see cref="Text"/>. Neither is anything in an element marked Keep.</summary>
    internal static class RodaLanguage
    {
        /// <summary>For an element that shows the user's own words or files: nothing in it is translated.</summary>
        public static readonly DependencyProperty KeepProperty = DependencyProperty.RegisterAttached(
            "Keep", typeof(bool), typeof(RodaLanguage), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

        public static bool GetKeep(DependencyObject d) => (bool)d.GetValue(KeepProperty);
        public static void SetKeep(DependencyObject d, bool value) => d.SetValue(KeepProperty, value);

        // follows what an element shows, so that a text the code sets later is translated too; it lives and dies with the element
        private static readonly DependencyProperty ShownProperty = DependencyProperty.RegisterAttached(
            "Shown", typeof(object), typeof(RodaLanguage), new PropertyMetadata(null, (d, _) => Translate((FrameworkElement)d)));

        private static RodaTexts _norwegian;

        public static bool Norwegian => _norwegian != null;

        /// <summary>Call before the first window. The window buttons' names are put in <paramref name="resources"/>.</summary>
        public static void Start(ResourceDictionary resources)
        {
            if (Norwegian || !Chosen(RodaSettings.Saved("Language"), CultureInfo.CurrentUICulture)) return;
            using Stream table = typeof(RodaLanguage).Assembly.GetManifestResourceStream("Norwegian.json");
            _norwegian = new RodaTexts(JsonSerializer.Deserialize<Dictionary<string, string>>(table));
            WindowFrame.InNorwegian(resources);
            // SizeChanged comes to every element once it is laid out; Loaded only to one that has a handler of its own for it
            EventManager.RegisterClassHandler(typeof(FrameworkElement), FrameworkElement.SizeChangedEvent, new RoutedEventHandler((sender, _) => Meet((FrameworkElement)sender)), true);
            EventManager.RegisterClassHandler(typeof(FrameworkElement), FrameworkElement.ToolTipOpeningEvent, new ToolTipEventHandler((sender, _) => TranslateToolTip((FrameworkElement)sender)), true);
        }

        /// <param name="saved">Roda's language: null without Roda, "" when nobody has chosen one: Roda is in English then, whatever Windows is in.</param>
        internal static bool Chosen(string saved, CultureInfo windows) =>
            saved == null ? windows.TwoLetterISOLanguageName is "nb" or "nn" or "no" : saved == "nb_NO";

        /// <summary>The text in the user's language, for what is not shown by an element of the window's own: a bound text, a file dialog's title.</summary>
        public static string Text(string english) => Norwegian ? _norwegian.Translate(english) : english;

        private static void Meet(FrameworkElement element)
        {
            if (BindingOperations.IsDataBound(element, ShownProperty)) return;
            DependencyProperty shown = element switch
            {
                TextBlock => TextBlock.TextProperty,
                HeaderedItemsControl => HeaderedItemsControl.HeaderProperty,
                HeaderedContentControl => HeaderedContentControl.HeaderProperty,
                Window => Window.TitleProperty,
                ContentControl => ContentControl.ContentProperty,
                _ => null,
            };
            if (element is Window window) WindowFrame.InNorwegian(window.Resources);   // a window with Window.xaml in its own resources finds the English there first
            Translate(element);
            if (shown != null)
                element.SetBinding(ShownProperty, new Binding { Path = new PropertyPath(shown), RelativeSource = RelativeSource.Self, Mode = BindingMode.OneWay });
        }

        private static void Translate(FrameworkElement element)
        {
            if (GetKeep(element)) return;
            switch (element)
            {
                case TextBlock block: TranslateBlock(block); break;
                case HeaderedItemsControl: TranslateOwn(element, HeaderedItemsControl.HeaderProperty); break;
                case HeaderedContentControl:
                    TranslateOwn(element, HeaderedContentControl.HeaderProperty);
                    TranslateOwn(element, ContentControl.ContentProperty);
                    break;
                case Window: TranslateOwn(element, Window.TitleProperty); break;
                case ContentControl: TranslateOwn(element, ContentControl.ContentProperty); break;
            }
            TranslateToolTip(element);
            TranslateShown(element, AutomationProperties.NameProperty);
            TranslateShown(element, AutomationProperties.HelpTextProperty);
        }

        private static void TranslateBlock(TextBlock block)
        {
            if (BindingOperations.IsDataBound(block, TextBlock.TextProperty)) return;
            // not Inlines: asking for it makes WPF lay out the whole window at once, for each text
            List<Inline> inlines = LogicalTreeHelper.GetChildren(block).OfType<Inline>().ToList();
            if (inlines.Count == 0 || block.ReadLocalValue(TextBlock.TextProperty) is string) TranslateShown(block, TextBlock.TextProperty);
            else foreach (Inline inline in inlines) TranslateInline(inline);
        }

        private static void TranslateInline(Inline inline)
        {
            if (inline is Run run && !BindingOperations.IsDataBound(run, Run.TextProperty))
            {
                string shown = Text(run.Text);
                if (shown != run.Text) run.Text = shown;
            }
            else if (inline is Span span)
                foreach (Inline part in span.Inlines.ToList()) TranslateInline(part);
        }

        private static void TranslateToolTip(FrameworkElement element)
        {
            if (GetKeep(element)) return;
            TranslateOwn(element, FrameworkElement.ToolTipProperty);
            if (element.ToolTip is ToolTip tip) TranslateOwn(tip, ContentControl.ContentProperty);
        }

        /// <summary>A text set on the element itself. One that a template hands on from its owner can be a name out of the user's data.</summary>
        private static void TranslateOwn(DependencyObject d, DependencyProperty property)
        {
            if (d.ReadLocalValue(property) is string) TranslateShown(d, property);
        }

        private static void TranslateShown(DependencyObject d, DependencyProperty property)
        {
            if (BindingOperations.IsDataBound(d, property) || d.GetValue(property) is not string english) return;
            string shown = Text(english);
            if (shown != english) d.SetCurrentValue(property, shown);
        }
    }

    /// <summary>The Norwegian of a program's texts. Roda's TextsFile.cs does the same for Roda's own.</summary>
    internal sealed class RodaTexts
    {
        private static readonly Regex Places = new Regex(@"\{(\d+)\}");
        private static readonly Regex Joints = new Regex("(\r?\n| · |,  |(?<=[.!?]) (?=[\"“«(]?[A-ZÆØÅ0-9]))");

        private readonly Dictionary<string, string> _table;
        private readonly List<(Regex English, string Norwegian, string Anchor, int Letters)> _patterns;

        public RodaTexts(Dictionary<string, string> table)
        {
            _table = new Dictionary<string, string>(table);
            // a sentence of a longer text is also shown alone, or beside another
            foreach (var (english, norwegian) in table)
            {
                string[] from = Joints.Split(english), to = Joints.Split(norwegian);
                if (from.Length == 1 || from.Length != to.Length) continue;
                for (int i = 0; i < from.Length; i += 2)
                    if (Places.Matches(from[i]).Select(p => p.Value).Order().SequenceEqual(Places.Matches(to[i]).Select(p => p.Value).Order())) _table.TryAdd(from[i], to[i]);
            }
            // the most words first
            _patterns = _table.Where(t => Places.IsMatch(t.Key) && Places.Replace(t.Key, "").Any(char.IsLetter))
                .OrderByDescending(t => Places.Replace(t.Key, "").Length)
                .Select(t => (Pattern(t.Key), t.Value, Places.Split(t.Key).Where((_, i) => i % 2 == 0).MaxBy(part => part.Length),
                    Places.Replace(t.Key, "").Count(char.IsLetter))).ToList();
        }

        private static Regex Pattern(string english)
        {
            var seen = new HashSet<string>();
            return new Regex("^" + Places.Replace(Regex.Escape(english).Replace(@"\{", "{"), m =>
                seen.Add(m.Groups[1].Value) ? $"(?<p{m.Groups[1].Value}>.*?)" : $@"\k<p{m.Groups[1].Value}>") + "$", RegexOptions.Singleline | RegexOptions.CultureInvariant);
        }

        /// <summary>The whole text, else each line and sentence of it; what has no Norwegian stays as it is.</summary>
        public string Translate(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return text;
            if (Whole(text, inOne: true) is { } whole) return whole;
            string byParts = string.Concat(Joints.Split(text).Select(part => Whole(part, inOne: true) ?? part));
            return byParts != text ? byParts : Whole(text, inOne: false) ?? text;
        }

        /// <param name="inOne">What is filled in is no more than one sentence: "Copied {0}." is not to take "Copied a.txt. Copied b.txt." as one long name.</param>
        private string Whole(string text, bool inOne)
        {
            if (_table.TryGetValue(text, out string found)) return found;
            string words = text.Trim();
            if (words.Length != text.Length)
                return words.Length > 0 && Whole(words, inOne) is { } inner ? text.Replace(words, inner) : null;
            foreach (var (english, norwegian, anchor, letters) in _patterns)
            {
                if (!text.Contains(anchor, StringComparison.Ordinal)) continue;
                Match m = english.Match(text);
                if (!m.Success || (inOne && m.Groups.Values.Skip(1).Any(g => Joints.IsMatch(g.Value)))) continue;
                // "{0} of {1}" is for amounts; between words it would match anything
                if (letters >= 4 || m.Groups.Values.Skip(1).All(g => g.Length > 0 && char.IsDigit(g.Value[0])))
                    return Places.Replace(norwegian, p => Filled(m.Groups["p" + p.Groups[1].Value].Value));
            }
            return null;
        }

        /// <summary>What is filled in can be a sentence, a count or a phrase of the program's own; a name, which is not in the table, is left alone.</summary>
        private string Filled(string value) =>
            value.Contains(' ') && (_table.ContainsKey(value) || char.IsDigit(value[0]) || ".!?".Contains(value[^1])
                || _patterns.Any(p => p.Letters >= 12 && value.Contains(p.Anchor, StringComparison.Ordinal) && p.English.IsMatch(value))) ? Translate(value) : value;
    }
}
