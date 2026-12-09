using System;
using SandboxStartCustomization.Core.AutoTest;

namespace SandboxStartCustomization.Core.Logging
{
    /// <summary>
    /// Where the bug-report log goes (D-009): the game's user folder. Only under <c>SSC_AUTOTEST=1</c> may R3 point it
    /// elsewhere with <c>SSC_AUTOTEST_LOGDIR</c>, so R3 never touches the player's own logs (release plan S1).
    /// </summary>
    public static class LogFolder
    {
        /// <summary>The folder; <paramref name="userFolder"/> is read only when it is the answer.</summary>
        public static string Choose(string autoTestValue, string redirected, Func<string> userFolder)
        {
            if (AutoTestGate.IsEnabled(autoTestValue) && !string.IsNullOrWhiteSpace(redirected))
            {
                return redirected;
            }

            return userFolder();
        }
    }
}
