using System;
using System.IO;
using Roda.Common;
using Xunit;

namespace Roda.Look.Tests
{
    public class RodaErrorsTests
    {
        [Fact]
        public void Feedback_on_a_public_page_names_the_error_and_its_place_but_no_file_of_the_user()
        {
            string what = null;
            try { throw new FileNotFoundException(@"Could not find C:\Users\someone\secret.txt"); }
            catch (FileNotFoundException e) { what = RodaErrors.Details(e); }

            Assert.Contains("System.IO.FileNotFoundException", what);
            Assert.Contains(nameof(Feedback_on_a_public_page_names_the_error_and_its_place_but_no_file_of_the_user), what);
            Assert.DoesNotContain("secret", what);
            Assert.DoesNotContain(@"\", what);
        }
    }
}
