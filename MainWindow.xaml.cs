using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace ВМФ_Мазина
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        // Все роли — Запуск окна: открывает страницу входа
        public MainWindow()
        {
            InitializeComponent();
            Manager.MainFrame = MainFrame;
            MainFrame.Navigate(new LoginPage());
        }

        // Все роли — Выход: сбрасывает пользователя и открывает страницу входа
        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            Manager.UserLogin = null;
            Manager.UserRole = null;
            Manager.UserFullName = null;
            MainFrame.Navigate(new LoginPage());
        }
        // Все роли — Назад: возврат на предыдущую страницу
        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            Manager.MainFrame.GoBack();
        }

        // Все роли — Обновление шапки: имя пользователя, кнопки «Выход» и «Назад» для текущей страницы
        private void MainFrame_ContentRendered(object sender, EventArgs e)
        {
            // Вход и список кораблей — «корневые» страницы: истории «Назад» к ним нет
            if (MainFrame.Content is LoginPage || MainFrame.Content is ShipsPage)
                while (MainFrame.CanGoBack)
                    MainFrame.RemoveBackEntry();

            bool loggedIn = Manager.UserLogin != null;
            TxtUser.Text = !loggedIn ? ""
                : Manager.UserRole == Manager.RoleGuest ? "Гость (только просмотр)"
                : Manager.UserFullName != null ? $"{Manager.UserFullName} — {Manager.UserRole} ({Manager.UserLogin})"
                : $"{Manager.UserLogin} — {Manager.UserRole}"; // учётная запись без привязки к сотруднику
            BtnLogout.Visibility = loggedIn ? Visibility.Visible : Visibility.Hidden;

            if (MainFrame.CanGoBack)
                BtnBack.Visibility = Visibility.Visible;
            else
                BtnBack.Visibility = Visibility.Hidden;
        }
    }
}