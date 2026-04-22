using System;
using System.Data;
using MySql.Data.MySqlClient;

namespace SchoolMigrationTool
{
    public class DatabaseHelper
    {
        public string SourceConnectionString { get; private set; }
        public string DestinationConnectionString { get; private set; }

        public DatabaseHelper(string sourceConn, string destConn)
        {
            SourceConnectionString = sourceConn;
            DestinationConnectionString = destConn;
        }

        public DataTable GetDataTable(string connectionString, string query)
        {
            using (var conn = new MySqlConnection(connectionString))
            {
                using (var cmd = new MySqlCommand(query, conn))
                {
                    cmd.CommandTimeout = 120; // 2 minutes
                    var dt = new DataTable();
                    using (var adapter = new MySqlDataAdapter(cmd))
                    {
                        adapter.Fill(dt);
                    }
                    return dt;
                }
            }
        }

        public int ExecuteCommand(string connectionString, string query, params MySqlParameter[] parameters)
        {
            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();
                using (var cmd = new MySqlCommand(query, conn))
                {
                    cmd.CommandTimeout = 120;
                    if (parameters != null)
                        cmd.Parameters.AddRange(parameters);
                    return cmd.ExecuteNonQuery();
                }
            }
        }

        public object ExecuteScalar(string connectionString, string query, params MySqlParameter[] parameters)
        {
            using (var conn = new MySqlConnection(connectionString))
            {
                conn.Open();
                using (var cmd = new MySqlCommand(query, conn))
                {
                    cmd.CommandTimeout = 120;
                    if (parameters != null)
                        cmd.Parameters.AddRange(parameters);
                    return cmd.ExecuteScalar();
                }
            }
        }
    }
}
