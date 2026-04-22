using System;
using System.Diagnostics;

namespace SchoolMigrationTool
{
    public class MigrationOrchestrator
    {
        private readonly MigrationEngine _engine;
        private readonly MigrationLogger _logger;

        public MigrationOrchestrator(MigrationEngine engine, MigrationLogger logger)
        {
            _engine = engine;
            _logger = logger;
        }

        public void RunMigration(string academicYear)
        {
            var timer = Stopwatch.StartNew();
            _engine.ResetStats();

            try
            {
                _logger.LogInfo($"Starting Dynamic Migration for Academic Year: {academicYear}");
                _logger.LogInfo($"Start Time: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");

                // 1. Support & Settings
                _engine.MigrateClassSettings(academicYear);

                // 2. Staff Information
               // _engine.MigrateStaffRecords();

                // 3. Student Personal Info
               // _engine.MigrateStudentRecords();

                // 4. Student Class Mappings
                _engine.MigrateStudentClassMappings(academicYear);

                timer.Stop();
                DisplaySummaryBoard(timer.Elapsed);
            }
            catch (Exception ex)
            {
                _logger.LogError("GlobalMigration", "Critical failure during orchestration", ex);
            }
        }

        private void DisplaySummaryBoard(TimeSpan duration)
        {
            _logger.LogSuccess("\n====================================================");
            _logger.LogSuccess("           MIGRATION SUMMARY (MySQL)              ");
            _logger.LogSuccess("====================================================");
            _logger.LogSuccess($"End Time:       {DateTime.Now:HH:mm:ss}");
            _logger.LogSuccess($"Total Duration: {duration.Minutes}m {duration.Seconds}s");
            _logger.LogSuccess($"Total Records:  {_engine.TotalProcessed}");
            _logger.LogSuccess($"Inserted:       {_engine.TotalInserted}");
            _logger.LogSuccess($"Skipped (Dup):  {_engine.TotalSkipped}");
            _logger.LogSuccess("====================================================");
        }
    }
}
