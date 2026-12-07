using System;
using System.Windows;
using System.Windows.Controls;

namespace ВМФ_Мазина
{
    public partial class LoginPage : Page
    {
        // Все роли — Открытие страницы: курсор в поле логина
        public LoginPage()
        {
            InitializeComponent();
            Loaded += (s, e) => TBLogin.Focus();
        }

        // Все роли — Вход: проверяет логин и пароль, сохраняет роль и открывает список кораблей
        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string login = TBLogin.Text.Trim();
            string password = PBPassword.Password.Trim(); // пробелы по краям пароля не учитываются

            if (login.Length == 0 || password.Length == 0)
            {
                TxtError.Text = "Введите логин и пароль.";
                return;
            }

            try
            {
                var user = Auth.Authenticate(login, password);
                if (user == null)
                {
                    // одно общее сообщение: не подсказываем, что именно неверно — логин или пароль
                    TxtError.Text = "Неверный логин или пароль.";
                    PBPassword.Clear();
                    PBPassword.Focus();
                    return;
                }

                Manager.UserLogin = user.Login;
                Manager.UserRole = user.Roles.RoleName;
                Manager.UserFullName = user.Personnel?.FullName; // null — учётная запись не привязана к сотруднику
                NavigationService.Navigate(new ShipsPage());
            }
            catch (Exception ex)
            {
                TxtError.Text = "Ошибка подключения к БД: " + ex.Message;
            }
        }

        // Гость — Вход без логина: только просмотр
        private void BtnGuest_Click(object sender, RoutedEventArgs e)
        {
            Manager.UserLogin = Manager.RoleGuest;
            Manager.UserRole = Manager.RoleGuest;
            Manager.UserFullName = null;
            NavigationService.Navigate(new ShipsPage());
        }
    }
}
