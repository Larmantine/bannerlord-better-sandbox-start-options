using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using SandboxStartCustomization.Core;
using Xunit;

namespace SandboxStartCustomization.Tests
{
    /// <summary>Plan step 4: every text the catalogue and the report need exists in ModuleData/global_strings.xml (invariant 3).</summary>
    public class StringsTests
    {
        private static readonly Lazy<List<XElement>> Strings = new Lazy<List<XElement>>(Load);

        [Fact]
        public void Ids_are_unique()
        {
            var ids = Strings.Value.Select(element => (string)element.Attribute("id")).ToList();

            Assert.Empty(ids.GroupBy(id => id).Where(group => group.Count() > 1).Select(group => group.Key));
        }

        [Fact]
        public void Every_text_has_a_unique_localization_key()
        {
            var keys = Strings.Value.Select(element => Regex.Match((string)element.Attribute("text"), @"^\{=(ssc_[a-z0-9_]+)\}.+").Groups[1].Value).ToList();

            Assert.DoesNotContain(string.Empty, keys);
            Assert.Equal(keys.Count, keys.Distinct().Count());
        }

        [Fact]
        public void Every_option_has_a_name_and_a_tooltip()
        {
            foreach (OptionDefinition option in OptionCatalog.All)
            {
                AssertText("str_campaign_starting_options_name." + option.Id);
                AssertText("str_campaign_starting_options_description." + option.Id);
            }
        }

        [Fact]
        public void Every_own_category_has_a_name()
        {
            foreach (string categoryId in OptionCatalog.All.Select(option => option.CategoryId).Where(id => id.StartsWith("SSC_")).Distinct())
            {
                AssertText("str_campaign_starting_options_category_name." + categoryId);
            }
        }

        [Fact]
        public void Every_item_has_a_name_and_every_changed_item_a_summary_line()
        {
            foreach (OptionDefinition option in OptionCatalog.All)
            {
                foreach (OptionItem item in option.Items)
                {
                    AssertText("str_campaign_starting_options_item_name." + item.Id);
                    string summaryId = "str_campaign_starting_options_item_description." + item.Id;
                    if (item == option.DefaultItem)
                    {
                        Assert.False(Has(summaryId), "A default item must not add a summary line: " + item.Id);
                    }
                    else
                    {
                        AssertText(summaryId);
                    }
                }
            }
        }

        [Fact]
        public void Every_own_text_id_exists_with_its_variables()
        {
            IEnumerable<FieldInfo> constants = typeof(TextIds).GetFields(BindingFlags.Public | BindingFlags.Static).Where(field => field.IsLiteral);

            foreach (FieldInfo constant in constants)
            {
                AssertText((string)constant.GetRawConstantValue());
            }

            Assert.Contains("{TIER}", Text(TextIds.ReasonClanTier));
            Assert.Contains("{CAP}", Text(TextIds.ReasonCompanionCap));
            Assert.Contains("{OPTION}", Text(TextIds.ReportIgnored));
            Assert.Contains("{CLAN}", Text(TextIds.ReportFiefReturned));
            Assert.Contains("{MOTHER}", Text(TextIds.ReportParents));
            Assert.Contains("{COUNT}", Text(TextIds.ReportGearKept));
        }

        /// <summary>Show every rule: each family option names the gear of every start (D-013), and minors' clothes where minors exist.</summary>
        [Theory]
        [InlineData(OptionIds.Spouse, false)]
        [InlineData(OptionIds.Children, true)]
        [InlineData(OptionIds.Siblings, true)]
        public void Family_options_tell_the_gear_rule(string optionId, bool hasMinors)
        {
            string text = Text("str_campaign_starting_options_description." + optionId);

            foreach (string word in new[] { "gear", "Beggar", "Trader", "Merchant Venturer", "Vassal", "King", "Fleet Admiral", "simple gear in the other starts" })
            {
                Assert.Contains(word, text);
            }

            Assert.Equal(hasMinors, text.Contains("under 18 wear simple clothes, or a beggar's robe in a Beggar start"));
            Assert.Equal(hasMinors, text.Contains("At 14 the game itself gives them noble town clothes."));
        }

        private static void AssertText(string id)
        {
            Assert.True(Has(id), "Missing text: " + id);
        }

        private static bool Has(string id)
        {
            return Strings.Value.Any(element => (string)element.Attribute("id") == id);
        }

        private static string Text(string id)
        {
            return (string)Strings.Value.Single(element => (string)element.Attribute("id") == id).Attribute("text");
        }

        private static List<XElement> Load()
        {
            XDocument document = XDocument.Load(Path.Combine(TestFiles.Root(), "ModuleData", "global_strings.xml"));
            return document.Root.Elements("string").ToList();
        }
    }
}
