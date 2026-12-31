using System.Windows.Media;
using Roda.Common;
using Xunit;

namespace Roda.Look.Tests
{
    public class RodaFontsTests
    {
        // WPF uses Windows' own font without a word when it does not find the one asked for
        [Fact]
        public void The_fonts_are_found_in_the_program_that_builds_them_in()
        {
            _ = System.Windows.Application.Current;   // wakes the class that makes pack: addresses work
            foreach (var (family, name) in new[] { (RodaFonts.Text, "Jost"), (RodaFonts.Small, "AtkinsonHyperlegibleNext"), (RodaFonts.Mono, "AtkinsonHyperlegibleMono") })
            {
                Assert.True(new Typeface(family, System.Windows.FontStyles.Normal, System.Windows.FontWeights.Bold, System.Windows.FontStretches.Normal).TryGetGlyphTypeface(out GlyphTypeface glyphs), name);
                Assert.EndsWith(name.ToLowerInvariant() + "-bold.ttf", glyphs.FontUri.ToString().ToLowerInvariant());
            }
        }
    }
}
