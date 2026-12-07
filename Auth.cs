using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Data.Entity;

namespace ВМФ_Мазина
{
    // Работа с пользователями (таблицы Users, Roles). Вход — через Entity Framework, как в образце MazinaShoes;
    // список и сохранение пользователей — через ADO.NET. Пароли хранятся обычным текстом (учебный проект).
    public static class Auth
    {
        public const int MinPasswordLength = 6; // то же правило в базе: CK_Users_Password

        public class UserRow
        {
            public int UserID { get; set; }
            public string Login { get; set; }
            public int RoleID { get; set; }
            public string RoleName { get; set; }
            public int? PersonnelID { get; set; }
            public string Employee { get; set; }
        }

        public class RoleItem
        {
            public int RoleID { get; set; }
            public string RoleName { get; set; }
        }

        public class EmployeeItem
        {
            public int? PersonnelID { get; set; }
            public string Text { get; set; }
        }

        // Все роли — Подключение: строка подключения к базе NavyFleet из модели Entity Framework
        private static string ConnectionString()
        {
            using (var ctx = new NavyFleetEntities())
                return ctx.Database.Connection.ConnectionString;
        }

        // Все роли — Вход: проверяет логин и пароль, возвращает пользователя с ролью и сотрудником или null
        public static Users Authenticate(string login, string password)
        {
            // пробелы по краям не считаются; логин и пароль — С УЧЁТОМ регистра:
            // «ADMIN» и «admin» — разные логины, «admin123» и «Admin123» — разные пароли
            login = (login ?? "").Trim();
            password = (password ?? "").Trim();

            using (var db = NavyFleetEntities.GetContext())
            {
                // SQL Server сравнивает строки без учёта регистра, поэтому найденную запись
                // проверяем ещё раз точным сравнением (Ordinal) уже в C#
                var user = db.Users.Include(u => u.Roles).Include(u => u.Personnel) // роль и сотрудник — для шапки
                    .FirstOrDefault(u => u.Login == login);
                if (user == null
                    || !string.Equals(user.Login, login, StringComparison.Ordinal)
                    || !string.Equals(user.Password, password, StringComparison.Ordinal))
                    return null;
                return user;
            }
        }

        // Администратор — Список пользователей: логин, роль и привязанный сотрудник для таблицы
        public static List<UserRow> GetUsers()
        {
            var list = new List<UserRow>();
            using (var conn = new SqlConnection(ConnectionString()))
            using (var cmd = new SqlCommand(
                "SELECT u.UserID, u.Login, u.RoleID, r.RoleName, u.PersonnelID, " +
                "p.LastName + N' ' + p.FirstName AS Employee " +
                "FROM dbo.Users u JOIN dbo.Roles r ON r.RoleID = u.RoleID " +
                "LEFT JOIN dbo.Personnel p ON p.PersonnelID = u.PersonnelID ORDER BY u.Login", conn))
            {
                conn.Open();
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        list.Add(new UserRow
                        {
                            UserID = (int)r["UserID"],
                            Login = (string)r["Login"],
                            RoleID = (int)r["RoleID"],
                            RoleName = (string)r["RoleName"],
                            PersonnelID = r["PersonnelID"] as int?,
                            Employee = r["Employee"] as string
                        });
            }
            return list;
        }

        // Администратор — Список ролей: значения для выбора роли в окне пользователя
        public static List<RoleItem> GetRoles()
        {
            var list = new List<RoleItem>();
            using (var conn = new SqlConnection(ConnectionString()))
            using (var cmd = new SqlCommand("SELECT RoleID, RoleName FROM dbo.Roles ORDER BY RoleID", conn))
            {
                conn.Open();
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        list.Add(new RoleItem { RoleID = (int)r["RoleID"], RoleName = (string)r["RoleName"] });
            }
            return list;
        }

        // Администратор — Список сотрудников: значения для привязки в окне пользователя
        public static List<EmployeeItem> GetEmployees()
        {
            var list = new List<EmployeeItem> { new EmployeeItem { PersonnelID = null, Text = "— не привязан —" } };
            using (var conn = new SqlConnection(ConnectionString()))
            using (var cmd = new SqlCommand(
                "SELECT PersonnelID, LastName + N' ' + FirstName + N' (' + Position + N')' AS Txt " +
                "FROM dbo.Personnel ORDER BY LastName, FirstName", conn))
            {
                conn.Open();
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        list.Add(new EmployeeItem { PersonnelID = (int)r["PersonnelID"], Text = (string)r["Txt"] });
            }
            return list;
        }

        // Администратор — Проверка логина: занят ли он другим пользователем
        public static bool LoginExists(string login, int exceptUserId)
        {
            using (var conn = new SqlConnection(ConnectionString()))
            using (var cmd = new SqlCommand(
                "SELECT COUNT(*) FROM dbo.Users WHERE Login = @l AND UserID <> @id", conn))
            {
                cmd.Parameters.AddWithValue("@l", login);
                cmd.Parameters.AddWithValue("@id", exceptUserId);
                conn.Open();
                return (int)cmd.ExecuteScalar() > 0;
            }
        }

        // Администратор — Проверка сотрудника: логин другого пользователя, уже привязанного к нему, или null
        public static string LinkedLogin(int personnelId, int exceptUserId)
        {
            using (var conn = new SqlConnection(ConnectionString()))
            using (var cmd = new SqlCommand(
                "SELECT TOP 1 Login FROM dbo.Users WHERE PersonnelID = @p AND UserID <> @id", conn))
            {
                cmd.Parameters.AddWithValue("@p", personnelId);
                cmd.Parameters.AddWithValue("@id", exceptUserId);
                conn.Open();
                return cmd.ExecuteScalar() as string;
            }
        }

        // Администратор — Подсчёт администраторов: защита от снятия роли или удаления последнего
        public static int AdminCount()
        {
            using (var conn = new SqlConnection(ConnectionString()))
            using (var cmd = new SqlCommand(
                "SELECT COUNT(*) FROM dbo.Users u JOIN dbo.Roles r ON r.RoleID = u.RoleID " +
                "WHERE r.RoleName = @admin", conn))
            {
                cmd.Parameters.AddWithValue("@admin", Manager.RoleAdmin);
                conn.Open();
                return (int)cmd.ExecuteScalar();
            }
        }

        // Администратор — Сохранение: добавляет или меняет пользователя; пустой пароль не меняется
        public static void SaveUser(int? userId, string login, string password, int roleId, int? personnelId)
        {
            using (var conn = new SqlConnection(ConnectionString()))
            {
                conn.Open();
                SqlCommand cmd;
                bool setPassword = !string.IsNullOrEmpty(password);

                if (userId == null)
                {
                    cmd = new SqlCommand(
                        "INSERT dbo.Users (Login, Password, RoleID, PersonnelID) " +
                        "VALUES (@login, @pwd, @role, @pers)", conn);
                }
                else
                {
                    cmd = new SqlCommand(
                        "UPDATE dbo.Users SET Login = @login, RoleID = @role, PersonnelID = @pers" +
                        (setPassword ? ", Password = @pwd" : "") +
                        " WHERE UserID = @id", conn);
                    cmd.Parameters.AddWithValue("@id", userId.Value);
                }

                using (cmd)
                {
                    cmd.Parameters.AddWithValue("@login", login);
                    cmd.Parameters.AddWithValue("@role", roleId);
                    cmd.Parameters.AddWithValue("@pers", (object)personnelId ?? DBNull.Value);
                    if (setPassword)
                        cmd.Parameters.AddWithValue("@pwd", password);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // Администратор — Удаление: удаляет учётную запись по коду пользователя
        public static void DeleteUser(int userId)
        {
            using (var conn = new SqlConnection(ConnectionString()))
            using (var cmd = new SqlCommand("DELETE FROM dbo.Users WHERE UserID = @id", conn))
            {
                cmd.Parameters.AddWithValue("@id", userId);
                conn.Open();
                cmd.ExecuteNonQuery();
            }
        }
    }
}
