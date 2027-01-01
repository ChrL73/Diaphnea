// SPDX-FileCopyrightText: 2026-2027 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace MapServer.Tests
{
    internal static class MapServerRunner
    {
        internal static async Task<string> Run(string request, TimeSpan timeout)
        {
            string mapDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));
            string configuration = new DirectoryInfo(AppContext.BaseDirectory).Parent!.Name;

            string executablePath;

            if (OperatingSystem.IsWindows())
            {
                executablePath = Path.Combine(mapDir, "x64", configuration, "MapServer.exe");
            }
            else if (OperatingSystem.IsLinux())
            {
                bool useAsan = Environment.GetEnvironmentVariable("MAPSERVER_ASAN") == "1";

                executablePath = useAsan
                    ? Path.Combine(mapDir, "bin", "asan", "MapServer_France")
                    : Path.Combine(mapDir, "bin", "MapServer_France");
            }
            else
            {
                throw new PlatformNotSupportedException();
            }

            ProcessStartInfo startInfo = new ProcessStartInfo(executablePath)
            {
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8,
                WorkingDirectory = Path.Combine(mapDir, "src", "MapServer"),
                RedirectStandardError = true,
            };

            startInfo.ArgumentList.Add("softExit");

            using Process process = Process.Start(startInfo) ?? throw new InvalidOperationException("Cannot start MapServer");

            try
            {
                Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
                Task<string> errorTask = process.StandardError.ReadToEndAsync();

                process.StandardInput.WriteLine(request);
                process.StandardInput.Close();

                await process.WaitForExitAsync().WaitAsync(timeout);

                string errorOutput = await errorTask;
                Assert.AreEqual(0, process.ExitCode, errorOutput);

                string output = await outputTask;

                return output.TrimEnd('\r', '\n');
            }
            finally
            {
                if (!process.HasExited)
                {
                    process.Kill(true);
                    process.WaitForExit();
                }
            }
        }

        internal static async Task<string> GetResponseJson(string requestBody, string expectedMessageType, int seed)
        {
            List<(string MessageType, string Json)> responses = await GetResponses(requestBody, seed);

            Assert.HasCount(1, responses);
            Assert.AreEqual(expectedMessageType, responses[0].MessageType);

            return responses[0].Json;
        }

        internal static async Task<List<(string MessageType, string Json)>> GetResponses(string requestBody, int seed)
        {
            Random random = new Random(seed);

            string socketId = random.Next(1, int.MaxValue).ToString(CultureInfo.InvariantCulture);
            string requestId = random.Next(1, int.MaxValue).ToString(CultureInfo.InvariantCulture);
            string request = $"{socketId} {requestId} {requestBody}";

            string output = await MapServerRunner.Run(request, TimeSpan.FromSeconds(10));

            List<(string MessageType, string Json)> responses = [];

            using StringReader reader = new StringReader(output);

            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                string[] parts = line.Split(' ', 4);

                Assert.AreEqual(4, parts.Length, $"Invalid response: {line}");
                Assert.AreEqual(socketId, parts[0]);
                Assert.AreEqual(requestId, parts[1]);

                responses.Add((parts[2], parts[3]));
            }

            return responses;
        }

        internal static async Task<List<(string MessageType, string Json)>> GetRenderResponses(string requestBody, int seed)
        {
            List<(string MessageType, string Json)> responses = await GetResponses(requestBody, seed);

            foreach ((string messageType, string json) in responses)
            {
                Assert.IsTrue(messageType is "6" or "7" or "8", $"Unexpected response: {messageType} {json}");
            }

            return responses.Where(response => response.MessageType != "7").ToList();
        }

        internal static async Task<string> GetRenderResponseJson(string requestBody, int seed)
        {
            List<(string MessageType, string Json)> responses = await GetRenderResponses(requestBody, seed);

            Assert.HasCount(1, responses);
            Assert.AreEqual("6", responses[0].MessageType);

            return responses[0].Json;
        }

        internal static string ReadElementInfoReference(string elementId)
        {
            string mapDir = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));
            string referencePath = Path.Combine(mapDir, "tests", "MapServer.Tests", "ReferenceResponses", $"ElementInfo.France.{elementId}.json");

            return File.ReadAllText(referencePath);
        }
    }
}
