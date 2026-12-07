using System.Windows.Controls;

namespace ВМФ_Мазина
{
    internal class Manager
    {
        public static Frame MainFrame { get; set; }

        // Все роли — Папка выгрузок: «Выгрузки» в корне проекта (рядом с папкой ВМФ_Мазина и скриптом базы).
        // Путь ОТНОСИТЕЛЬНЫЙ: от папки программы bin\Debug на три уровня вверх, поэтому работает
        // и после переноса всей папки проекта (NavyFleetProj) на другой компьютер.
        public static string ExportFolder
        {
            get
            {
                string folder = System.IO.Path.GetFullPath(System.IO.Path.Combine(
                    System.AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\Выгрузки"));
                try
                {
                    System.IO.Directory.CreateDirectory(folder); // создаётся при первой выгрузке
                    return folder;
                }
                catch (System.Exception)
                {
                    // программа запущена отдельно от проекта и здесь нельзя создать папку — берём «Документы»
                    return System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments);
                }
            }
        }

        // Текущий пользователь (заполняется после входа на странице LoginPage)
        public static string UserLogin { get; set; }
        public static string UserRole { get; set; }
        public static string UserFullName { get; set; } // ФИО привязанного сотрудника (Personnel) или null

        public const string RoleAdmin = "Администратор";
        public const string RoleBaseCommander = "Командир базы";
        public const string RoleExerciseOfficer = "Офицер учений";
        public const string RoleGuest = "Гость"; // вход без логина, только просмотр

        // Корабли: добавлять и изменять (в т.ч. приписывать к базе)
        public static bool CanAddEditShips =>
            UserRole == RoleAdmin || UserRole == RoleBaseCommander;

        // Корабли: удалять (только без учений — см. ShipsPage)
        public static bool CanDeleteShips => UserRole == RoleAdmin;

        // Учения: записывать, изменять, удалять
        public static bool CanEditExercises =>
            UserRole == RoleAdmin || UserRole == RoleExerciseOfficer;

        // Пользователи: управлять учётными записями
        public static bool CanManageUsers => UserRole == RoleAdmin;

        // Личный состав: только просмотр и только Администратору — там персональные данные (ФИО, даты рождения)
        public static bool CanViewPersonnel => UserRole == RoleAdmin;

        // Все роли — Выбор строки: правый клик по таблице выделяет строку под курсором
        public static void SelectRowUnderCursor(object originalSource)
        {
            var node = originalSource as System.Windows.DependencyObject;
            while (node != null && !(node is DataGridRow))
                node = System.Windows.Media.VisualTreeHelper.GetParent(node);
            if (node is DataGridRow row)
                row.IsSelected = true;
        }
    }
}
