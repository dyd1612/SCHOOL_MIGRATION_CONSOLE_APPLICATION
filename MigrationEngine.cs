using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data;
using MySql.Data.MySqlClient;

namespace SchoolMigrationTool
{
    public class MigrationEngine
    {
        private readonly DatabaseHelper _db;
        private readonly MigrationLogger _logger;
        
        private readonly ConcurrentDictionary<string, ConcurrentDictionary<string, string>> _lookupCache = 
            new ConcurrentDictionary<string, ConcurrentDictionary<string, string>>();

        // Public Performance Statistics
        public int TotalProcessed { get; private set; } = 0;
        public int TotalInserted { get; private set; } = 0;
        public int TotalSkipped { get; private set; } = 0;

        public MigrationEngine(DatabaseHelper db, MigrationLogger logger)
        {
            _db = db;
            _logger = logger;
        }

        public void ResetStats()
        {
            TotalProcessed = 0;
            TotalInserted = 0;
            TotalSkipped = 0;
        }

        private bool CheckExists(string query, params MySqlParameter[] parameters)
        {
            object result = _db.ExecuteScalar(_db.DestinationConnectionString, query, parameters);
            if (result != null && long.TryParse(result.ToString(), out long count))
            {
                return count > 0;
            }
            return false;
        }

        public string GetOrInsertLookupId(string tableName, string nameCol, string idCol, object rawValue)
        {
            string value = rawValue?.ToString()?.Trim();
            if (string.IsNullOrEmpty(value)) return null;

            var tableCache = _lookupCache.GetOrAdd(tableName, _ => new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase));
            if (tableCache.TryGetValue(value, out string cachedId)) return cachedId;

            string selectSql = MigrationQueries.SelectLookupById(tableName, nameCol, idCol);
            object existingId = _db.ExecuteScalar(_db.DestinationConnectionString, selectSql, new MySqlParameter[] { new MySqlParameter("@name", value) });

            if (existingId != null)
            {
                string id = existingId.ToString();
                tableCache.TryAdd(value, id);
                return id;
            }

            _logger.LogInfo($"Adding new entry to {tableName}: {value}");
            string insertSql = MigrationQueries.InsertLookup(tableName, nameCol, idCol);
            _db.ExecuteCommand(_db.DestinationConnectionString, insertSql, new MySqlParameter[] { new MySqlParameter("@name", value) });

            existingId = _db.ExecuteScalar(_db.DestinationConnectionString, selectSql, new MySqlParameter[] { new MySqlParameter("@name", value) });
            string newId = existingId.ToString();
            tableCache.TryAdd(value, newId);
            return newId;
        }

        public void MigrateClassSettings(string academicYear)
        {
            _logger.LogInfo($"Migrating Class Settings for {academicYear}...");
            try
            {
                string fetchSql = @"
                    SELECT cs.*, sc.class_name as sup_clas_name, ss.section_name, ay.ac_year
                    FROM class_setting cs
                    JOIN sup_class sc ON cs.class_id = sc.class_id
                    JOIN sup_section ss ON cs.section_id = ss.section_id
                    JOIN academic_year ay ON cs.academic_year_id = ay.academic_year_id
                    WHERE ay.ac_year = @year";

                var settingsData = _db.GetDataTable(_db.SourceConnectionString, fetchSql.Replace("@year", $"'{academicYear}'"));
                
                foreach (DataRow row in settingsData.Rows)
                {
                    TotalProcessed++;
                    try
                    {
                        string classId = GetOrInsertLookupId("sup_class", "class_name", "class_id", row["sup_clas_name"]);
                        string secId = GetOrInsertLookupId("sup_section", "section_name", "section_id", row["section_name"]);
                        string yearId = GetOrInsertLookupId("academic_year", "ac_year", "academic_year_id", row["ac_year"]);

                        if (CheckExists(MigrationQueries.CheckClassSettingExists, 
                            new MySqlParameter("@class", classId),
                            new MySqlParameter("@sec", secId),
                            new MySqlParameter("@year", yearId)))
                        {
                            TotalSkipped++;
                            continue;
                        }

                        string insertSql = "INSERT INTO class_setting (classes_id, class_id, section_id, academic_year_id, IS_DELETED) VALUES (UUID(), @class, @sec, @year, @del)";
                        _db.ExecuteCommand(_db.DestinationConnectionString, insertSql,
                            new MySqlParameter("@class", classId),
                            new MySqlParameter("@sec", secId),
                            new MySqlParameter("@year", yearId),
                            new MySqlParameter("@del", row["IS_DELETED"]));
                        TotalInserted++;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError("ClassSetting", $"Class: {row["class_name"]}", ex);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("ClassSetting", "Batch", ex);
            }
        }

        public void MigrateStaffRecords()
        {
            _logger.LogInfo("Migrating Staff Info (Dynamic Lookups + Validation)...");
            try
            {
                var staffData = _db.GetDataTable(_db.SourceConnectionString, MigrationQueries.FetchDetailedStaff);
                int count = 0;
                int total = staffData.Rows.Count;

                foreach (DataRow row in staffData.Rows)
                {
                    TotalProcessed++;
                    try
                    {
                        if (CheckExists(MigrationQueries.CheckStaffExists, 
                            new MySqlParameter("@ecode", row["EMPLOYEE_CODE"]),
                            new MySqlParameter("@fname", row["FIRST_NAME"]),
                            new MySqlParameter("@del", row["IS_LEFT"])))
                        {
                            TotalSkipped++;
                            continue;
                        }

                        _db.ExecuteCommand(_db.DestinationConnectionString, MigrationQueries.InsertStaff,
                            new MySqlParameter[] {
                                new MySqlParameter("@fname", row["FIRST_NAME"]),
                                new MySqlParameter("@lname", row["LAST_NAME"]),
                                new MySqlParameter("@dob", row["DOB"]),
                                new MySqlParameter("@gender", GetOrInsertLookupId("sup_gender", "gender_name", "gender_id", row["GENDER_NAME"])),
                                new MySqlParameter("@faname", row["FATHER_NAME"]),
                                new MySqlParameter("@ecode", row["EMPLOYEE_CODE"]),
                                new MySqlParameter("@doj", row["DOJ"]),
                                new MySqlParameter("@dept", GetOrInsertLookupId("sup_dept_category", "dept_category_name", "dept_category_id", row["DEPT_CATEGORY_NAME"])),
                                new MySqlParameter("@desig", GetOrInsertLookupId("sup_designation", "designation", "designation_id", row["DESIGNATION"])),
                                new MySqlParameter("@qual", GetOrInsertLookupId("sup_qualification", "qualification_name", "qualification_id", row["QUALIFICATION_NAME"])),
                                new MySqlParameter("@doi", row["DATE_OF_ISSUE"]),
                                new MySqlParameter("@bg", GetOrInsertLookupId("sup_bloodgroup", "bloodgroup_name", "bloodgroup_id", row["BLOODGROUP_NAME"])),
                                new MySqlParameter("@exp", row["TOTAL_EXPERIENCE"]),
                                new MySqlParameter("@utype", row["USER_TYPE_ID"]),
                                new MySqlParameter("@paddr", row["PERMANENT_ADDRESS"]),
                                new MySqlParameter("@praddr", row["PRESENT_ADDRESS"]),
                                new MySqlParameter("@city", row["CITY"]),
                                new MySqlParameter("@pin", row["PINCODE"]),
                                new MySqlParameter("@country", GetOrInsertLookupId("sup_country", "country_name", "id", row["COUNTRY_NAME"])),
                                new MySqlParameter("@state", GetOrInsertLookupId("sup_states", "state_name", "state_id", row["STATE_NAME"])),
                                new MySqlParameter("@phone", row["PHONE"]),
                                new MySqlParameter("@mob", row["MOBILE"]),
                                new MySqlParameter("@email", row["EMAIL"]),
                                new MySqlParameter("@scat", GetOrInsertLookupId("sup_staff_category", "stf_category", "stf_category_id", row["STF_CATEGORY"])),
                                new MySqlParameter("@rel", GetOrInsertLookupId("sup_religion", "religion_name", "religion_id", row["RELIGION_NAME"])),
                                new MySqlParameter("@left", row["IS_LEFT"]),
                                new MySqlParameter("@ldate", row["IS_LEFTDATE"]),
                                new MySqlParameter("@mt", row["MOTHER_TONGUE"]),
                                new MySqlParameter("@mstat", row["MARITAL_STATUS"])
                            });

                        TotalInserted++;
                        count++;
                        if (count % 5 == 0 || count == total)
                            Console.Write($"\rMigrating Staff: {count}/{total} ({(count * 100 / total)}%)");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError("StaffMigration", $"EmpCode: {row["EMPLOYEE_CODE"]}", ex);
                    }
                }
                _logger.LogSuccess("\nStaff migration complete.");
            }
            catch (Exception ex)
            {
                _logger.LogError("StaffMigration", "Batch", ex);
            }
        }

        public void MigrateStudentRecords()
        {
            _logger.LogInfo("Migrating Student Personal Info (Dynamic Lookups + Validation)...");
            try
            {
                var studentData = _db.GetDataTable(_db.SourceConnectionString, MigrationQueries.FetchDetailedStudents);
                int count = 0;
                int total = studentData.Rows.Count;

                foreach (DataRow row in studentData.Rows)
                {
                    TotalProcessed++;
                    try
                    {
                        if (CheckExists(MigrationQueries.CheckStudentExists, 
                            new MySqlParameter("@adm", row["admission_no"])))
                        {
                            TotalSkipped++;
                            continue;
                        }

                        _db.ExecuteCommand(_db.DestinationConnectionString, MigrationQueries.InsertStudent,
                            new MySqlParameter[] {
                                new MySqlParameter("@reg", row["register_number"]),
                                new MySqlParameter("@adm_date", row["admission_date"]),
                                new MySqlParameter("@roll", row["roll_number"]),
                                new MySqlParameter("@emis", row["EMIS_NO"]),
                                new MySqlParameter("@fname", row["first_name"]),
                                new MySqlParameter("@lname", row["last_name"]),
                                new MySqlParameter("@gender", GetOrInsertLookupId("sup_gender", "gender_name", "gender_id", row["gender_name"])),
                                new MySqlParameter("@bg", GetOrInsertLookupId("sup_bloodgroup", "bloodgroup_name", "bloodgroup_id", row["bloodgroup_name"])),
                                new MySqlParameter("@pob", row["place_of_birth"]),
                                new MySqlParameter("@mt", row["mother_tounge"]),
                                new MySqlParameter("@paddr", row["permanent_address"]),
                                new MySqlParameter("@praddr", row["present_address"]),
                                new MySqlParameter("@city", row["city"]),
                                new MySqlParameter("@pin", row["pincode"]),
                                new MySqlParameter("@country", GetOrInsertLookupId("sup_country", "country_name", "id", row["country_name"])),
                                new MySqlParameter("@state", GetOrInsertLookupId("sup_states", "state_name", "state_id", row["state_name"])),
                                new MySqlParameter("@phone", row["phone"]),
                                new MySqlParameter("@mob", row["mobile"]),
                                new MySqlParameter("@email", row["email"]),
                                new MySqlParameter("@fname2", row["father_name"]),
                                new MySqlParameter("@fmob", row["father_mobile"]),
                                new MySqlParameter("@mname", row["mother_name"]),
                                new MySqlParameter("@mmob", row["mother_mobile"]),
                                new MySqlParameter("@adm_no", row["admission_no"]),
                                new MySqlParameter("@dob", row["dob"]),
                                new MySqlParameter("@rel", GetOrInsertLookupId("sup_religion", "religion_name", "religion_id", row["religion_name"])),
                                new MySqlParameter("@del", row["IS_DELETED"]),
                                new MySqlParameter("@left", row["IS_LEFT"]),
                                new MySqlParameter("@age", row["age"] ?? "0")
                            });

                        TotalInserted++;
                        count++;
                        if (count % 10 == 0 || count == total)
                            Console.Write($"\rMigrating Students: {count}/{total} ({(count * 100 / total)}%)");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError("StudentMigration", $"AdmNo: {row["admission_no"]}", ex);
                    }
                }
                _logger.LogSuccess("\nStudent migration complete.");
            }
            catch (Exception ex)
            {
                _logger.LogError("StudentMigration", "Batch", ex);
            }
        }

        public void MigrateStudentClassMappings(string academicYear)
        {
            _logger.LogInfo("Migrating Student Class Mappings (Validation)...");
            try
            {
                var classMappings = _db.GetDataTable(_db.SourceConnectionString, MigrationQueries.FetchDetailedStuClass.Replace("@academicYear", academicYear));
                int count = 0;
                int total = classMappings.Rows.Count;

                foreach (DataRow row in classMappings.Rows)
                {
                    TotalProcessed++;
                    try
                    {
                        string studentUuid = GetOrInsertLookupId("stu_personal_info", "admission_no", "student_id", row["admission_no"]);
                        string yearUuid = GetOrInsertLookupId("academic_year", "ac_year", "academic_year_id", row["ac_year"]);
                        string classUuid = GetClassSettingId(row["class_name"].ToString(), row["section_name"].ToString(), yearUuid);

                        if (string.IsNullOrEmpty(classUuid)) 
                        {
                            TotalSkipped++;
                            continue;
                        }

                        if (CheckExists(MigrationQueries.CheckStuClassExists, 
                            new MySqlParameter("@stu", studentUuid),
                            new MySqlParameter("@year", yearUuid)))
                        {
                            TotalSkipped++;
                            continue;
                        }

                        _db.ExecuteCommand(_db.DestinationConnectionString, MigrationQueries.InsertStuClass,
                            new MySqlParameter[] {
                                new MySqlParameter("@stu_id", studentUuid),
                                new MySqlParameter("@year_id", yearUuid),
                                new MySqlParameter("@class_id", classUuid),
                                new MySqlParameter("@reg", row["register_number"]),
                                new MySqlParameter("@roll", row["roll_number"])
                            });

                        TotalInserted++;
                        count++;
                        if (count % 10 == 0 || count == total)
                            Console.Write($"\rMigrating mappings: {count}/{total} ({(count * 100 / total)}%)");
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError("StuClassMigration", $"Stu: {row["admission_no"]}", ex);
                    }
                }
                _logger.LogSuccess("\nStudent class mapping migration complete.");
            }
            catch (Exception ex)
            {
                _logger.LogError("StuClassMigration", "Batch", ex);
            }
        }

        public string GetClassSettingId(string className, string sectionName, string yearUuid)
        {
            string cacheKey = $"{className}|{sectionName}|{yearUuid}";
            var tableCache = _lookupCache.GetOrAdd("class_setting_map", _ => new ConcurrentDictionary<string, string>());
            if (tableCache.TryGetValue(cacheKey, out string cachedId)) return cachedId;

            string query = @"
                SELECT cs.classes_id 
                FROM class_setting cs
                JOIN sup_class sc ON cs.class_id = sc.class_id
                JOIN sup_section ss ON cs.section_id = ss.section_id
                WHERE sc.class_name = @class AND ss.section_name = @section 
                AND cs.academic_year_id = @year";

            object result = _db.ExecuteScalar(_db.DestinationConnectionString, query, 
                new MySqlParameter[] {
                    new MySqlParameter("@class", className),
                    new MySqlParameter("@section", sectionName),
                    new MySqlParameter("@year", yearUuid)
                });

            if (result != null)
            {
                string id = result.ToString();
                tableCache.TryAdd(cacheKey, id);
                return id;
            }

            return null;
        }
    }
}
