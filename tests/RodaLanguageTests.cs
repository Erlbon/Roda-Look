// Licensed under the Apache License 2.0.
using System.Collections.Generic;
using System.Globalization;
using Roda.Common;
using Xunit;

namespace Roda.Look.Tests
{
    public class RodaLanguageTests
    {
        private static readonly RodaTexts Texts = new RodaTexts(new Dictionary<string, string>
        {
            ["Close"] = "Lukk",
            ["Copied {0}."] = "Kopierte {0}.",
            ["{0} files"] = "{0} filer",
            ["Could not read {0}: {1}"] = "Kunne ikke lese {0}: {1}",
            ["The disk is full."] = "Disken er full.",
            ["not found on drive {0}"] = "ikke funnet på stasjon {0}",
            ["{0} of {1}"] = "{0} av {1}",
            ["Nothing was moved. Try again."] = "Ingenting ble flyttet. Prøv igjen.",
        });

        [Theory]
        [InlineData("Close", "Lukk")]
        [InlineData("  Close ", "  Lukk ")]
        [InlineData("Close\nCopied a.txt.", "Lukk\nKopierte a.txt.")]
        [InlineData("Copied a.txt. Copied b.txt.", "Kopierte a.txt. Kopierte b.txt.")]
        [InlineData("Could not read Close: The disk is full.", "Kunne ikke lese Close: Disken er full.")]   // a file named Close keeps its name
        [InlineData("3 files · Paint", "3 filer · Paint")]
        [InlineData("Copied {0} of Mr. Smith.txt.", "Kopierte {0} of Mr. Smith.txt.")]
        [InlineData("Could not read a.txt: not found on drive D:", "Kunne ikke lese a.txt: ikke funnet på stasjon D:")]
        [InlineData("3 of 4", "3 av 4")]
        [InlineData("House of Cards", "House of Cards")]
        [InlineData("Paint", "Paint")]
        [InlineData("The disk is full. Nothing was moved.", "Disken er full. Ingenting ble flyttet.")]
        [InlineData("3 files,  Close", "3 filer,  Lukk")]
        public void A_text_is_found_whole_or_by_its_parts(string english, string norwegian) => Assert.Equal(norwegian, Texts.Translate(english));

        [Theory]
        [InlineData("nb_NO", "en-US", true)]
        [InlineData("en_US", "nb-NO", false)]
        [InlineData("", "nb-NO", false)]
        [InlineData(null, "nn-NO", true)]
        [InlineData(null, "en-US", false)]
        public void Roda_decides_and_without_it_Windows(string saved, string windows, bool norwegian) =>
            Assert.Equal(norwegian, RodaLanguage.Chosen(saved, new CultureInfo(windows)));
    }
}
