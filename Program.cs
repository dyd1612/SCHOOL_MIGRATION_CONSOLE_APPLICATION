using System;
using System.Collections.Generic;
using System.Data;

namespace SchoolMigrationTool
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.Title = "School Database Migration Tool (MySQL Edition)";

            // Configuration for MySQL 
            // this one is the source database connection string, which is the old database we are migrating from
            string sourceConn = "server=172.16.16.152;database=isp_sjsgwt;uid=infoschool;pwd=Jesus@123;convert zero datetime=True;";

            // this one is the destination database connection string, which is the new database we are migrating to
            string destConn = "server=117.232.99.3;port=3307;database=test_db;uid=dbServer;pwd=f1afe7a5cfb57173920de8eaea8e2b0a6f194bdd684aad74b8ca0cd0a0fae60a;convert zero datetime=True;";

            var db = new DatabaseHelper(sourceConn, destConn);
            var logger = new MigrationLogger("MigrationErrors.csv");
            var engine = new MigrationEngine(db, logger);

            Console.WriteLine("====================================================");
            Console.WriteLine("       SCHOOL DATA MIGRATION ARCHITECT (MySQL)      ");
            Console.WriteLine("====================================================");

            try
            {
                logger.LogInfo("Fetching academic years from source (MySQL)...");
                var years = db.GetDataTable(sourceConn, "SELECT ac_year FROM academic_year ORDER BY ac_year DESC");
                
                if (years.Rows.Count == 0)
                {
                    logger.LogWarning("No academic years found.");
                    return;
                }

                Console.WriteLine("\nPlease select the Academic Year to migrate:");
                for (int i = 0; i < years.Rows.Count; i++)
                {
                    Console.WriteLine($"{i + 1}. {years.Rows[i]["ac_year"]}");
                }

                Console.Write("\nEnter number: ");
                if (int.TryParse(Console.ReadLine(), out int choice) && choice > 0 && choice <= years.Rows.Count)
                {
                    string selectedYear = years.Rows[choice - 1]["ac_year"].ToString();
                    
                    Console.ForegroundColor = ConsoleColor.Cyan;
                    Console.WriteLine($"\n>>> WARNING: This will migrate records for {selectedYear} using MySQL logic.");
                    Console.ResetColor();
                    Console.Write("\nAre you sure you want to proceed? (Y/N): ");
                    
                    if (Console.ReadKey().Key == ConsoleKey.Y)
                    {
                        Console.WriteLine("\n\nStarting MySQL Migration Orchestrator...");
                        var orchestrator = new MigrationOrchestrator(engine, logger);
                        orchestrator.RunMigration(selectedYear);
                        
                        logger.LogSuccess($"\nMigration for {selectedYear} finished.");
                    }
                }
                else
                {
                    logger.LogWarning("Invalid selection.");
                }
            }
            catch (Exception ex)
            {
                logger.LogError("MainUI", "Critical UI Failure", ex);
            }

            Console.WriteLine("\nPress any key to exit...");
            Console.ReadKey();
        }
    }
}
