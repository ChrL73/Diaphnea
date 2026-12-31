// SPDX-FileCopyrightText: 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

using System.Security.Cryptography;

namespace MapDataProcessing.Tests
{
    [TestClass]
    public sealed class RegressionTests
    {
        [TestMethod]
        [DataRow("France")]
        [DataRow("Gabon")]
        public void GeneratedFilesAreUnchanged(string mapName)
        {
            string testDir = Directory.CreateTempSubdirectory("MapDataProcessing-").FullName;

            try
            {
                Assert.AreEqual(0, MapDataProcessingRunner.RunRealMaps(testDir, TimeSpan.FromMinutes(5), (mapName, "log.txt")));

                string generatedDir = Path.Combine(testDir, mapName, "generated");
                string[] actualHashes = GetFileHashes(generatedDir);

                string mapDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));

                string platform;
                if (OperatingSystem.IsWindows())
                {
                    platform = "Windows";
                }
                else if (OperatingSystem.IsLinux())
                {
                    platform = "Linux";
                }
                else
                {
                    throw new PlatformNotSupportedException();
                }

                string referencePath = Path.Combine(mapDir, "tests", "MapDataProcessing.Tests", "ReferenceHashes", $"{mapName}.{platform}.txt");

                string[] expectedHashes = File.ReadAllLines(referencePath);
                string[] missingHashes = expectedHashes.Except(actualHashes, StringComparer.Ordinal).ToArray();
                string[] unexpectedHashes = actualHashes.Except(expectedHashes, StringComparer.Ordinal).ToArray();

                if (missingHashes.Length != 0 || unexpectedHashes.Length != 0)
                {
                    Assert.Fail(
                        $"Missing or modified reference files ({missingHashes.Length}):\n" +
                        string.Join("\n", missingHashes) +
                        $"\n\nNew or modified generated files ({unexpectedHashes.Length}):\n" +
                        string.Join("\n", unexpectedHashes));
                }

                // To create or update the reference files, temporarily disable the reference file reading
                // and hash comparison above, and uncomment the following instructions.
                //Directory.CreateDirectory(Path.GetDirectoryName(referencePath)!);
                //File.WriteAllLines(referencePath, actualHashes);
            }
            finally
            {
                Directory.Delete(testDir, true);
            }
        }

        private static string[] GetFileHashes(string dir)
        {
            return Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories)
                .Where(path => Path.GetExtension(path) is ".cpp" or ".h" or ".kml")
                .OrderBy(path => Path.GetRelativePath(dir, path).Replace('\\', '/'), StringComparer.Ordinal)
                .Select(path =>
                {
                    string relativePath = Path.GetRelativePath(dir, path).Replace('\\', '/');

                    using FileStream stream = File.OpenRead(path);
                    string hash = Convert.ToHexString(SHA256.HashData(stream));

                    return $"{hash}  {relativePath}";
                })
                .ToArray();
        }
    }
}
