namespace SchoolMigrationTool
{
    public static class MigrationQueries
    {
        // Support / Lookup Queries
        public const string SelectAcademicYears = "SELECT ac_year FROM academic_year ORDER BY ac_year DESC";
        
        public static string SelectLookupById(string table, string nameCol, string idCol) => 
            $"SELECT {idCol} FROM {table} WHERE {nameCol} = @name";

        public static string InsertLookup(string table, string nameCol, string idCol) => 
            $"INSERT INTO {table} ({idCol}, {nameCol}) VALUES (UUID(), @name)";

        // Staff Queries
        public const string FetchDetailedStaff = @"
            SELECT SI.*, 
                   SG.GENDER_NAME, 
                   DC.DEPT_CATEGORY_NAME, 
                   DES.DESIGNATION, 
                   SQ.QUALIFICATION_NAME, 
                   BG.BLOODGROUP_NAME, 
                   SC.STF_CATEGORY, 
                   R.RELIGION_NAME, 
                   C.COUNTRY_NAME, 
                   ST.STATE_NAME
            FROM STAFF_INFO SI
            LEFT JOIN SUP_STAFF_CATEGORY SC ON SI.STAFF_CATEGORY_ID = SC.STF_CATEGORY_ID
            LEFT JOIN SUP_DESIGNATION DES ON SI.DESIGNATION_ID = DES.DESIGNATION_ID
            LEFT JOIN SUP_DEPT_CATEGORY DC ON SI.DEPARTMENT_ID = DC.DEPT_CATEGORY_ID
            LEFT JOIN SUP_STATES ST ON SI.STATE_ID = ST.STATE_ID
            LEFT JOIN SUP_RELIGION R ON SI.RELIGION_ID = R.RELIGION_ID
            LEFT JOIN SUP_COUNTRY C ON SI.COUNTRY_ID = C.ID
            LEFT JOIN SUP_QUALIFICATION SQ ON SI.QUALIFICATION_ID = SQ.QUALIFICATION_ID
            LEFT JOIN SUP_GENDER SG ON SG.GENDER_ID = SI.GENDER_ID
            LEFT JOIN SUP_BLOODGROUP BG ON SI.BLOOD_GROUP = BG.BLOODGROUP_ID";

        public const string InsertStaff = @"
            INSERT INTO STAFF_INFO (
                STAFF_ID, FIRST_NAME, LAST_NAME, DOB, GENDER_ID, FATHER_NAME, 
                EMPLOYEE_CODE, DOJ, DEPARTMENT_ID, DESIGNATION_ID, QUALIFICATION_ID, 
                DATE_OF_ISSUE, BLOOD_GROUP, TOTAL_EXPERIENCE, USER_TYPE_ID, 
                PERMANENT_ADDRESS, PRESENT_ADDRESS, CITY, PINCODE, COUNTRY_ID, 
                STATE_ID, PHONE, MOBILE, EMAIL, STAFF_CATEGORY_ID, RELIGION_ID, 
                IS_LEFT, IS_LEFTDATE, MOTHER_TONGUE, MARITAL_STATUS
            ) VALUES (
                UUID(), @fname, @lname, @dob, @gender, @faname, @ecode, @doj, @dept, @desig, 
                @qual, @doi, @bg, @exp, @utype, @paddr, @praddr, @city, @pin, @country, 
                @state, @phone, @mob, @email, @scat, @rel, @left, @ldate, @mt, @mstat
            )";

        // Student Queries
        public const string FetchDetailedStudents = @"
            SELECT spi.*, 
                   sg.gender_name, 
                   bg.bloodgroup_name, 
                   sc.country_name, 
                   ss.state_name, 
                   sr.religion_name
            FROM stu_personal_info spi
            LEFT JOIN sup_gender sg ON sg.gender_id = spi.gender_id
            LEFT JOIN sup_bloodgroup bg ON bg.bloodgroup_id = spi.blood_group_id
            LEFT JOIN sup_country sc ON sc.id = spi.country_id
            LEFT JOIN sup_states ss ON ss.state_id = spi.state_id
            LEFT JOIN sup_religion sr ON sr.religion_id = spi.religion_id where spi.is_deleted !=2";

        public const string FetchDetailedStuClass = @"
            SELECT spi.admission_no, 
                   ay.ac_year, 
                   oc.class_name, 
                   os.section_name, 
                   spi.register_number, 
                   spi.roll_number
            FROM stu_personal_info spi
            JOIN stu_class sc1 ON sc1.student_id = spi.student_id
            JOIN class_setting ocs ON ocs.classes_id = sc1.class_id AND sc1.ACADEMIC_YEAR_ID = ocs.ACADEMIC_YEAR_ID
            JOIN sup_class oc ON oc.class_id = ocs.class_id
            JOIN sup_section os ON os.section_id = ocs.section_id
            JOIN academic_year ay ON ay.academic_year_id = sc1.academic_year_id where spi.is_deleted !=2 and  ay.AC_YEAR= @academicYear";

        public const string InsertStuClass = @"
            INSERT INTO stu_class (
                STU_CLASS_ID, STUDENT_ID, ACADEMIC_YEAR_ID, CLASS_ID, 
                REGISTER_NO, ROLL_NO, STATUS, IS_DELETED, IS_LEFT
            ) VALUES (
                UUID(), @stu_id, @year_id, @class_id, @reg, @roll, 0, 1, 1
            )";

        public const string InsertStudent = @"
            INSERT INTO stu_personal_info (
                student_id, register_number, admission_date, roll_number, EMIS_NO,
                first_name, last_name, gender_id, blood_group_id, place_of_birth,
                mother_tounge, permanent_address, present_address, city, pincode,
                country_id, state_id, phone, mobile, email, father_name,
                father_mobile, mother_name, mother_mobile, admission_no, dob,
                religion_id, IS_DELETED, IS_LEFT, age
            ) VALUES (
                UUID(), @reg, @adm_date, @roll, @emis, @fname, @lname, @gender, @bg, @pob,
                @mt, @paddr, @praddr, @city, @pin, @country, @state, @phone, @mob, @email,
                @fname2, @fmob, @mname, @mmob, @adm_no, @dob, @rel, @del, @left, @age
            )";

        // Duplication Checks
        public const string CheckStaffExists = "SELECT COUNT(*) FROM STAFF_INFO WHERE EMPLOYEE_CODE = @ecode AND FIRST_NAME = @fname AND IFNULL(IS_LEFT, 0) = @del";
        
        public const string CheckStudentExists = "SELECT COUNT(*) FROM stu_personal_info WHERE admission_no = @adm AND IS_DELETED != 2";

        public const string CheckStuClassExists = "SELECT COUNT(*) FROM stu_class WHERE STUDENT_ID = @stu AND ACADEMIC_YEAR_ID = @year AND IS_DELETED != 2";

        public const string CheckClassSettingExists = "SELECT COUNT(*) FROM class_setting WHERE class_id = @class AND section_id = @sec AND academic_year_id = @year AND IS_DELETED != 2";
    }
}
