using System;
using System.IO;
using Xunit;

namespace SandboxStartCustomization.Tests
{
    /// <summary>The repository root, found from the test output folder up to the solution file.</summary>
    internal static class TestFiles
    {
        public static string Root()
        {
            DirectoryInfo directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "SandboxStartCustomization.sln")))
            {
                directory = directory.Parent;
            }

            Assert.NotNull(directory);
            return directory.FullName;
        }
    }
}
