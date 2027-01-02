// SPDX-FileCopyrightText: 2016-2018, 2026 Christophe LEFEBVRE <https://github.com/ChrL73>
// SPDX-License-Identifier: AGPL-3.0-only

namespace MapDataProcessing
{
    internal static class MessageLogger
    {
        static MessageLogger()
        {
            LogFileName = "log.txt";
            ConsoleLogLevel = XmlLogLevelEnum.MESSAGE;
            FileLogLevel = XmlLogLevelEnum.MESSAGE;

        }

        internal static string LogFileName { get; set; }
        internal static XmlLogLevelEnum ConsoleLogLevel { get; set; }
        internal static XmlLogLevelEnum FileLogLevel { get; set; }

        internal static void Initialize(string logFileName, XmlLogLevelEnum fileLogLevel, XmlLogLevelEnum consoleLogLevel)
        {
            LogFileName = logFileName;
            FileLogLevel = fileLogLevel;
            ConsoleLogLevel = consoleLogLevel;
            File.Delete(LogFileName);
        }

        internal static void AddMessage(XmlLogLevelEnum logLevel, string message)
        {
            AddFileMessage(logLevel, message);
            AddConsoleMessage(logLevel, message);
        }

        private static void AddFileMessage(XmlLogLevelEnum logLevel, string message)
        {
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
