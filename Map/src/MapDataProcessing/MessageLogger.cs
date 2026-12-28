// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal static class MessageLogger
    {
        private static readonly List<(XmlLogLevelEnum LogLevel, string Message)> _pendingMessages = new List<(XmlLogLevelEnum LogLevel, string Message)>();
        private static bool _initialized;

        static MessageLogger()
        {
            LogFileName = "log.txt";
            ConsoleLogLevel = XmlLogLevelEnum.MESSAGE;
            FileLogLevel = XmlLogLevelEnum.MESSAGE;
        }

        internal static string LogFileName { get; private set; }
        internal static XmlLogLevelEnum ConsoleLogLevel { get; private set; }
        internal static XmlLogLevelEnum FileLogLevel { get; private set; }
        internal static bool IsInitialized => _initialized;

        // Called once the XML configuration has been loaded, so that the log file
        // named by the configuration is the one that gets cleared and written to.
        internal static void Initialize(string logFileName, XmlLogLevelEnum fileLogLevel, XmlLogLevelEnum consoleLogLevel)
        {
            bool firstInitialization = !_initialized;

            LogFileName = logFileName;
            FileLogLevel = fileLogLevel;
            ConsoleLogLevel = consoleLogLevel;
            _initialized = true;

            if (firstInitialization && File.Exists(LogFileName))
            {
                File.Delete(LogFileName);
            }

            foreach ((XmlLogLevelEnum logLevel, string message) in _pendingMessages)
            {
                AddFileMessage(logLevel, message);
            }

            _pendingMessages.Clear();
        }

        internal static void AddMessage(XmlLogLevelEnum logLevel, string message)
        {
            AddFileMessage(logLevel, message);
            AddConsoleMessage(logLevel, message);
        }

        private static void AddFileMessage(XmlLogLevelEnum logLevel, string message)
        {
            if (!_initialized)
            {
                _pendingMessages.Add((logLevel, message));
                return;
            }

            if (logLevel == XmlLogLevelEnum.NO_LOG || logLevel > FileLogLevel)
            {
                return;
            }

            using (StreamWriter file = new StreamWriter(LogFileName, true))
            {
                if (logLevel == XmlLogLevelEnum.ERROR)
                {
                    file.Write("Error: ");
                }
                else if (logLevel == XmlLogLevelEnum.WARNING)
                {
                    file.Write("Warning: ");
                }
                else
                {
                    file.Write("Message: ");
                }

                file.WriteLine(message);
            }
        }

        private static void AddConsoleMessage(XmlLogLevelEnum logLevel, string message)
        {
            if (logLevel == XmlLogLevelEnum.NO_LOG || logLevel > ConsoleLogLevel)
            {
                return;
            }

            if (logLevel == XmlLogLevelEnum.ERROR)
            {
                Console.Write("Error: ");
            }
            else if (logLevel == XmlLogLevelEnum.WARNING)
            {
                Console.Write("Warning: ");
            }
            else
            {
                Console.Write("Message: ");
            }

            Console.WriteLine(message);
        }
    }
}
