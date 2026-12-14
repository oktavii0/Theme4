using System;
using System.Configuration;
using System.Data;
using MySql.Data.MySqlClient;

namespace GradeApp.Core
{
    /// <summary>Модуль доступа к данным (DAL): подключение к БД и параметризованные запросы CRUD.</summary>
    public class Database
    {
        private readonly string _connectionString;

        public Database()
        {
            var setting = ConfigurationManager.ConnectionStrings["StudentsDb"];
            if (setting == null)
                throw new InvalidOperationException(
                    "В App.config не найдена строка подключения с именем 'StudentsDb'.");
            _connectionString = setting.ConnectionString;
        }

        private MySqlConnection GetConnection()
        {
            return new MySqlConnection(_connectionString);
        }

        /// <summary>Аутентификация пользователя по логину и паролю.</summary>
        public User Authenticate(string login, string password)
        {
            using (var conn = GetConnection())
            {
                conn.Open();
                using (var cmd = new MySqlCommand(
                    "SELECT FullName, Role FROM Users WHERE Login = @login AND Password = @pass", conn))
                {
                    cmd.Parameters.AddWithValue("@login", login);
                    cmd.Parameters.AddWithValue("@pass", password);
                    using (var r = cmd.ExecuteReader())
                        if (r.Read())
                            return new User { FullName = r.GetString(0), Role = r.GetString(1) };
                }
            }
            return null;
        }

        public DataTable GetGroups()
        {
            return ExecuteTable("SELECT Id, Name FROM Groups ORDER BY Name");
        }

        public DataTable GetStudents(int? groupId = null)
        {
            string sql = @"SELECT s.Id, s.LastName, s.FirstName, s.BirthDate,
                                  s.GroupId, gr.Name AS GroupName
                           FROM Students s JOIN Groups gr ON gr.Id = s.GroupId";
            if (groupId.HasValue) sql += " WHERE s.GroupId = @gid";
            sql += " ORDER BY s.LastName";
            if (groupId.HasValue)
                return ExecuteTable(sql, c => c.Parameters.AddWithValue("@gid", groupId.Value));
            return ExecuteTable(sql);
        }

        public int AddStudent(int groupId, string lastName, string firstName, DateTime birthDate)
        {
            using (var conn = GetConnection())
            {
                conn.Open();
                using (var cmd = new MySqlCommand(
                    @"INSERT INTO Students (GroupId, LastName, FirstName, BirthDate)
                      VALUES (@g, @ln, @fn, @bd); 
                      SELECT LAST_INSERT_ID();", conn))
                {
                    cmd.Parameters.AddWithValue("@g", groupId);
                    cmd.Parameters.AddWithValue("@ln", lastName);
                    cmd.Parameters.AddWithValue("@fn", firstName);
                    cmd.Parameters.AddWithValue("@bd", birthDate);
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }

        public void UpdateStudent(int id, int groupId, string lastName, string firstName, DateTime birthDate)
        {
            ExecuteNonQuery(@"UPDATE Students
                              SET GroupId = @g, LastName = @ln, FirstName = @fn, BirthDate = @bd
                              WHERE Id = @id",
                c =>
                {
                    c.Parameters.AddWithValue("@g", groupId);
                    c.Parameters.AddWithValue("@ln", lastName);
                    c.Parameters.AddWithValue("@fn", firstName);
                    c.Parameters.AddWithValue("@bd", birthDate);
                    c.Parameters.AddWithValue("@id", id);
                });
        }

        public void DeleteStudent(int id)
        {
            ExecuteNonQuery("DELETE FROM Students WHERE Id = @id",
                c => c.Parameters.AddWithValue("@id", id));
        }

        public DataTable GetGradesFull()
        {
            return ExecuteTable("SELECT Id, Student, GroupName, Subject, GradeValue, GradeDate FROM vwGradesFull ORDER BY Student");
        }

        public void SetGrade(int studentId, int subjectId, int grade)
        {
            ExecuteNonQuery(@"INSERT INTO Grades (StudentId, SubjectId, GradeValue, GradeDate) 
                              VALUES (@s, @sub, @v, NOW()) 
                              ON DUPLICATE KEY UPDATE GradeValue = @v, GradeDate = NOW()",
                c =>
                {
                    c.Parameters.AddWithValue("@s", studentId);
                    c.Parameters.AddWithValue("@sub", subjectId);
                    c.Parameters.AddWithValue("@v", grade);
                });
        }

        public DataTable GetSubjects()
        {
            return ExecuteTable("SELECT Id, Name FROM Subjects ORDER BY Name");
        }

        public DataTable GetAverageGrades()
        {
            return ExecuteTable(@"SELECT CONCAT(s.LastName, ' ', s.FirstName) AS Student,
                                         AVG(g.GradeValue) AS AverageGrade
                                  FROM Students s JOIN Grades g ON g.StudentId = s.Id
                                  GROUP BY s.LastName, s.FirstName ORDER BY 1");
        }

        private DataTable ExecuteTable(string sql, Action<MySqlCommand> setup = null)
        {
            using (var conn = GetConnection())
            using (var cmd = new MySqlCommand(sql, conn))
            {
                setup?.Invoke(cmd);
                using (var adapter = new MySqlDataAdapter(cmd))
                {
                    var table = new DataTable();
                    adapter.Fill(table);
                    return table;
                }
            }
        }

        private void ExecuteNonQuery(string sql, Action<MySqlCommand> setup = null)
        {
            using (var conn = GetConnection())
            {
                conn.Open();
                using (var cmd = new MySqlCommand(sql, conn))
                {
                    setup?.Invoke(cmd);
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}