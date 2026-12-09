namespace SandboxStartCustomization.Core.AutoTest
{
    /// <summary>
    /// The R3 gate (D-006): the autotest runner exists only when the environment variable <c>SSC_AUTOTEST</c> is
    /// exactly "1". Normal play never sets it, so normal play has no runner.
    /// </summary>
    public static class AutoTestGate
    {
        public const string Variable = "SSC_AUTOTEST";

        /// <summary>Full path of the scenario file to run.</summary>
        public const string ScenarioVariable = "SSC_AUTOTEST_SCENARIO";

        /// <summary>Full path of the results file to write.</summary>
        public const string ResultVariable = "SSC_AUTOTEST_RESULT";

        /// <summary>Folder for the bug-report log during R3, so R3 never touches the player's own logs (release plan S1).</summary>
        public const string LogDirVariable = "SSC_AUTOTEST_LOGDIR";

        public static bool IsEnabled(string value)
        {
            return value == "1";
        }
    }
}
