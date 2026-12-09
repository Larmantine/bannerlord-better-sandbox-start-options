using System;
using System.Collections.Generic;
using System.Linq;
using SandboxStartCustomization.Core.Logging;
using Xunit;

namespace SandboxStartCustomization.Tests
{
    public class LogScrubberTests
    {
        private const string Profile = @"C:\Users\Janis";
        private const string Documents = @"C:\Users\Janis\Documents";

        private static LogScrubber Scrubber(params IEnumerable<PrivateValue>[] values)
        {
            return new LogScrubber(values.SelectMany(value => value));
        }

        /// <summary>The values a session collects on a typical PC (fake ones).</summary>
        private static LogScrubber Typical()
        {
            return Scrubber(
                PrivateValue.Folder(Documents, LogTokens.Documents),
                PrivateValue.Folder(Profile, LogTokens.Profile),
                PrivateValue.Folder(@"C:\Users\JANISB~1", LogTokens.Profile),
                PrivateValue.Folder(@"D:\Games\Bannerlord", LogTokens.Game),
                PrivateValue.Name("Janis", LogTokens.User),
                PrivateValue.Name("DESKTOP-TEST01", LogTokens.Pc));
        }

        [Theory]
        [InlineData(@"saved to C:\Users\Janis\Desktop\a.txt", @"saved to <profile>\Desktop\a.txt")]
        [InlineData(@"C:\Users\Janis\Documents\Mount and Blade II Bannerlord", @"<documents>\Mount and Blade II Bannerlord")]
        [InlineData(@"D:\Games\Bannerlord\Modules\Native", @"<game>\Modules\Native")]
        [InlineData("signed in as Janis today", "signed in as <user> today")]
        [InlineData("host DESKTOP-TEST01 ready", "host <pc> ready")]
        public void Each_value_kind_is_replaced_by_its_token(string text, string expected)
        {
            Assert.Equal(expected, Typical().Scrub(text));
        }

        [Fact]
        public void Matching_ignores_case()
        {
            Assert.Equal(@"<profile>\x and <user> and <pc>", Typical().Scrub(@"c:\users\JANIS\x and jAnIs and desktop-test01"));
        }

        [Fact]
        public void A_folder_matches_in_its_slash_form()
        {
            Assert.Equal("file:///<documents>/a.log and <profile>/b", Typical().Scrub("file:///C:/Users/Janis/Documents/a.log and C:/Users/Janis/b"));
        }

        [Fact]
        public void The_short_8_3_form_of_the_profile_is_replaced()
        {
            Assert.Equal(@"<profile>\AppData\Local\Temp", Typical().Scrub(@"C:\Users\JANISB~1\AppData\Local\Temp"));
        }

        [Theory]
        [InlineData("Janis_old", "<user>_old")]
        [InlineData("JanisPC", "<user>PC")]
        [InlineData("Janis2", "<user>2")]
        public void A_long_name_matches_inside_other_text(string text, string expected)
        {
            Assert.Equal(expected, Typical().Scrub(text));
        }

        [Fact]
        public void A_non_ascii_name_matches_text_in_decomposed_form()
        {
            LogScrubber scrubber = Scrubber(PrivateValue.Name("J\u0101nis", LogTokens.User));
            Assert.Equal("by <user> and <user>", scrubber.Scrub("by Ja\u0304nis and J\u0100NIS"));
        }

        [Fact]
        public void The_longest_value_wins_where_values_overlap()
        {
            LogScrubber scrubber = Typical();
            Assert.Equal(@"<documents>\x", scrubber.Scrub(@"C:\Users\Janis\Documents\x"));
            Assert.Equal(@"<profile>\Desktop", scrubber.Scrub(@"C:\Users\Janis\Desktop"));
        }

        [Fact]
        public void A_two_character_name_leaves_words_alone()
        {
            LogScrubber scrubber = Scrubber(PrivateValue.Name("Al", LogTokens.User));
            Assert.Equal("<user> went to Albania with Sal, <user>1 and _<user>_", scrubber.Scrub("Al went to Albania with Sal, Al1 and _Al_"));
        }

        [Fact]
        public void A_three_character_name_needs_a_boundary()
        {
            LogScrubber scrubber = Scrubber(PrivateValue.Name("Bob", LogTokens.User));
            Assert.Equal("<user>'s hobby is Bobby", scrubber.Scrub("Bob's hobby is Bobby"));
        }

        [Fact]
        public void A_one_character_name_is_dropped()
        {
            LogScrubber scrubber = Scrubber(PrivateValue.Name("J", LogTokens.User));
            Assert.Empty(scrubber.Values);
            Assert.Equal("Joe J", scrubber.Scrub("Joe J"));
        }

        [Fact]
        public void An_8_3_form_equal_to_the_long_form_or_empty_adds_nothing()
        {
            LogScrubber scrubber = Scrubber(
                PrivateValue.Folder(Profile, LogTokens.Profile),
                PrivateValue.Folder(Profile, LogTokens.Profile),
                PrivateValue.Folder(string.Empty, LogTokens.Profile));
            Assert.Equal(2, scrubber.Values.Count);
            Assert.Equal(@"<profile>\x", scrubber.Scrub(@"C:\Users\Janis\x"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData(@"C:\")]
        public void An_empty_or_too_short_folder_adds_nothing(string folder)
        {
            Assert.Empty(PrivateValue.Folder(folder, LogTokens.Documents));
            LogScrubber scrubber = Scrubber(PrivateValue.Folder(folder, LogTokens.Documents), PrivateValue.Name("Janis", LogTokens.User));
            Assert.Equal(@"C:\Users\<user>", scrubber.Scrub(@"C:\Users\Janis"));
        }

        [Fact]
        public void A_written_token_is_never_scanned_again()
        {
            LogScrubber scrubber = Scrubber(PrivateValue.Name("Janis", LogTokens.User), PrivateValue.Name("user", LogTokens.Pc));
            Assert.Equal("<user> and <pc>", scrubber.Scrub("Janis and user"));
        }

        [Fact]
        public void Empty_text_and_no_values_are_safe()
        {
            Assert.Equal(string.Empty, Typical().Scrub(null));
            Assert.Equal(string.Empty, Typical().Scrub(string.Empty));
            Assert.Equal("plain", new LogScrubber(null).Scrub("plain"));
        }

        [Fact]
        public void A_lone_surrogate_does_not_throw()
        {
            Assert.Equal("a\uD800 <user>", Typical().Scrub("a\uD800 Janis"));
        }
    }

    public class LogRetentionTests
    {
        private static string Name(int day, int pid = 100)
        {
            return LogRetention.FileName(new DateTime(2026, 12, day, 17, 5, 11), pid);
        }

        [Fact]
        public void A_file_name_holds_the_start_time_and_the_process_id()
        {
            string name = LogRetention.FileName(new DateTime(2026, 12, 9, 17, 5, 11), 4242);
            Assert.Equal("session-20261209-170511-p4242.log", name);
            Assert.True(LogRetention.IsSessionLog(name));
        }

        [Fact]
        public void A_folder_that_could_not_be_listed_deletes_nothing()
        {
            Assert.Empty(LogRetention.ToDelete(null));
        }

        [Fact]
        public void Fewer_than_the_limit_deletes_nothing()
        {
            Assert.Empty(LogRetention.ToDelete(new[] { Name(1), Name(2), Name(3) }));
        }

        [Fact]
        public void Exactly_the_limit_deletes_the_oldest_to_make_room()
        {
            Assert.Equal(new[] { Name(1) }, LogRetention.ToDelete(new[] { Name(3), Name(1), Name(5), Name(2), Name(4) }));
        }

        [Fact]
        public void More_than_the_limit_deletes_all_but_the_newest_four()
        {
            string[] names = Enumerable.Range(1, 7).Select(day => Name(day)).Reverse().ToArray();
            Assert.Equal(new[] { Name(3), Name(2), Name(1) }, LogRetention.ToDelete(names));
        }

        [Fact]
        public void Other_names_are_never_deleted()
        {
            string[] names = Enumerable.Range(1, 6).Select(day => Name(day))
                .Concat(new[] { "notes.txt", "session-abc.log", "session-20261201-170511.log", "session-20261201-170511-p1.log.bak" })
                .ToArray();
            IReadOnlyList<string> deleted = LogRetention.ToDelete(names);
            Assert.Equal(new[] { Name(2), Name(1) }, deleted);
        }

        [Fact]
        public void The_process_id_orders_logs_started_in_the_same_second()
        {
            string[] names = { Name(9, 10), Name(9, 9), Name(9, 100), Name(9, 1) };
            Assert.Equal(new[] { Name(9, 1) }, LogRetention.ToDelete(names, keep: 4));
        }

        /// <summary>A case-sensitive folder can hold both; each is a file of its own.</summary>
        [Fact]
        public void Names_differing_only_in_case_are_separate_files()
        {
            IReadOnlyList<string> deleted = LogRetention.ToDelete(new[] { Name(1), Name(1).ToUpperInvariant(), Name(2), Name(3), Name(4) });
            Assert.Single(deleted);
            Assert.Equal(Name(1), deleted[0], ignoreCase: true);
        }

        [Fact]
        public void Keep_below_one_is_refused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => LogRetention.ToDelete(new string[0], keep: 0));
        }
    }

    public class LogBudgetTests
    {
        [Fact]
        public void Lines_under_the_cap_are_admitted_and_counted_with_their_line_break()
        {
            var budget = new LogBudget("full", maxBytes: 100);
            Assert.Equal(new[] { "abc" }, budget.Admit("abc"));
            Assert.Equal(4, budget.UsedBytes);
            Assert.False(budget.IsFull);
        }

        [Fact]
        public void A_line_that_leaves_exactly_room_for_the_final_line_is_admitted()
        {
            var budget = new LogBudget("full", maxBytes: 10);
            Assert.Equal(new[] { "abcd" }, budget.Admit("abcd"));
            Assert.Equal(new[] { "full" }, budget.Admit("x"));
            Assert.Equal(10, budget.UsedBytes);
        }

        [Fact]
        public void Over_the_cap_the_final_line_comes_once_and_then_nothing()
        {
            var budget = new LogBudget("full", maxBytes: 12);
            Assert.Equal(new[] { "full" }, budget.Admit("this line is too long"));
            Assert.True(budget.IsFull);
            Assert.Empty(budget.Admit("a"));
            Assert.Equal(5, budget.UsedBytes);
        }

        [Fact]
        public void Bytes_are_utf8_bytes_plus_the_line_break()
        {
            Assert.Equal(1, LogBudget.Bytes(null));
            Assert.Equal(3, LogBudget.Bytes("\u0101"));
            Assert.Equal(5, LogBudget.Bytes("\u0101bc"));
        }

        [Fact]
        public void A_cap_that_cannot_hold_the_final_line_is_refused()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LogBudget("full", maxBytes: 4));
        }
    }

    public class LogFormatTests
    {
        private static readonly DateTime Time = new DateTime(2026, 12, 9, 17, 5, 11, 123);

        [Fact]
        public void One_line_starts_with_the_time_of_day()
        {
            Assert.Equal(new[] { "17:05:11.123  Start: king" }, LogFormat.Lines(Time, "Start: king"));
        }

        [Fact]
        public void A_stack_trace_is_indented_under_the_first_line_and_blank_lines_are_dropped()
        {
            IReadOnlyList<string> lines = LogFormat.Lines(Time, "Error: boom\r\n   at A.B()\n\n   at C.D()\r");
            Assert.Equal(
                new[] { "17:05:11.123  Error: boom", "                 at A.B()", "                 at C.D()" },
                lines);
        }

        [Fact]
        public void No_line_holds_a_line_break()
        {
            IReadOnlyList<string> lines = LogFormat.Lines(Time, "a\u2028b\u0085c\rd");
            Assert.Equal(4, lines.Count);
            Assert.DoesNotContain(lines, line => line.IndexOfAny(new[] { '\r', '\n', '\u0085', '\u2028', '\u2029' }) >= 0);
        }

        [Fact]
        public void Null_text_gives_the_time_only()
        {
            Assert.Equal(new[] { "17:05:11.123  " }, LogFormat.Lines(Time, null));
        }
    }
}
