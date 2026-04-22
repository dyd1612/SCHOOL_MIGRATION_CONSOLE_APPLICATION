using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace SchoolMigrationTool
{
    public class MigrationLogger
    {
        private readonly string _logFilePath;

        public MigrationLogger(string logFileName)
        {
            _logFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, logFileName);
            if (!File.Exists(_logFilePath))
            {
                File.WriteAllText(_logFilePath, "Timestamp,Module,RecordDetails,ErrorMessage,StackTrace\n", Encoding.UTF8);
            }
        }

        public void LogError(string module, string recordDetails, Exception ex)
        {
            string logEntry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss},\"{module}\",\"{recordDetails?.Replace("\"", "''")}\",\"{ex.Message.Replace("\"", "''")}\",\"{ex.StackTrace?.Replace("\"", "''")}\"\n";
            File.AppendAllText(_logFilePath, logEntry, Encoding.UTF8);
        }

        public void LogInfo(string message)
        {
            Console.ForegroundColor = ConsoleColor.Gray;
            Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {message}");
            Console.ResetColor();
        }

        public void LogSuccess(string message)
        {
            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine($"[SUCCESS] {message}");
            Console.ResetColor();
        }

        public void LogWarning(string message)
        {
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"[WARNING] {message}");
            Console.ResetColor();
        }
    }
}
