using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using SandboxStartCustomization.Core;
using SandboxStartCustomization.Core.AutoTest;
using SandboxStartCustomization.Core.Logging;
using Xunit;

namespace SandboxStartCustomization.Tests
{
    public class LogFolderTests
    {
        private const string UserFolder = @"C:\Docs\Logs\BetterSandboxStartOptions";
        private const string R3Folder = @"C:\repo\artifacts\r3\logs\king";

        [Theory]
        [InlineData(null, null)]
        [InlineData(null, R3Folder)]
        [InlineData("0", R3Folder)]
        [InlineData("true", R3Folder)]
        [InlineData("1", null)]
        [InlineData("1", "   ")]
        public void The_user_folder_is_used_unless_the_gate_is_on_and_a_folder_is_given(string gate, string redirected)
        {
            Assert.Equal(UserFolder, LogFolder.Choose(gate, redirected, () => UserFolder));
        }

        [Fact]
        public void Under_the_gate_R3_redirects_the_log_without_reading_the_user_folder()
        {
            Assert.Equal(R3Folder, LogFolder.Choose("1", R3Folder, () => throw new InvalidOperationException("user folder read")));
        }
    }

    public class ScenarioFileTests
    {
        /// <summary>A missing report key counts as 0, so a misspelt id would pass every "= 0" check unseen.</summary>
        [Fact]
        public void Every_report_id_a_scenario_expects_is_a_real_string()
        {
            string root = TestFiles.Root();
            var ids = new HashSet<string>(XDocument.Load(Path.Combine(root, "ModuleData", "global_strings.xml"))
                .Root.Elements("string")
                .Select(element => (string)element.Attribute("id")));
            string[] files = Directory.GetFiles(Path.Combine(root, "scripts", "r3-scenarios"), "*.txt");
            Assert.NotEmpty(files);

            int checkedIds = 0;
            foreach (string file in files)
            {
                Scenario scenario = Scenario.Parse(Path.GetFileNameWithoutExtension(file), File.ReadAllLines(file));
                foreach (Expectation expectation in scenario.Expectations.Where(item => item.Key.StartsWith("report.", StringComparison.Ordinal)))
                {
                    string id = expectation.Key.Substring("report.".Length);
                    Assert.True(ids.Contains(id), Path.GetFileName(file) + " expects an unknown string id: " + id);
                    checkedIds++;
                }
            }

            Assert.True(checkedIds > 0, "no scenario checks a report line");
        }

        /// <summary>A missing outfit key counts as 0 too, so every one a scenario names must be a tally key (D-013).</summary>
        [Fact]
        public void Every_outfit_key_a_scenario_expects_is_a_tally_key()
        {
            string[] files = Directory.GetFiles(Path.Combine(TestFiles.Root(), "scripts", "r3-scenarios"), "*.txt");

            int checkedKeys = 0;
            foreach (string file in files)
            {
                Scenario scenario = Scenario.Parse(Path.GetFileNameWithoutExtension(file), File.ReadAllLines(file));
                foreach (Expectation expectation in scenario.Expectations.Where(item => item.Key.StartsWith("outfit.", StringComparison.Ordinal)))
                {
                    string key = expectation.Key.Substring("outfit.".Length);
                    Assert.True(OutfitTally.Keys.Contains(key), Path.GetFileName(file) + " expects an unknown outfit key: " + key);
                    checkedKeys++;
                }
            }

            Assert.True(checkedKeys > 0, "no scenario checks an outfit");
        }
    }
}
