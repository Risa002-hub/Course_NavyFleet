using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ВМФ_Мазина
{
    public partial class UsersPage : Page
    {
        private readonly bool _ready;

        // Администратор — Открытие страницы: список ролей для фильтра, загрузка пользователей
        public UsersPage()
        {
            InitializeComponent();

            try
            {
                var roles = new List<Auth.RoleItem> { new Auth.RoleItem { RoleID = 0, RoleName = "Все роли" } };
                roles.AddRange(Auth.GetRoles());
                ComboRole.ItemsSource = roles;
                ComboRole.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }

            _ready = true;
            LoadData();
        }

        // Администратор — Отображение: фильтр по роли, поиск по логину и счётчик записей
        private void LoadData()
        {
            if (!_ready) return;

            try
            {
                var rows = Auth.GetUsers();

                int roleId = ComboRole.SelectedValue is int id ? id : 0;
                if (roleId != 0)
                    rows = rows.Where(r => r.RoleID == roleId).ToList();

                string search = TBSearch.Text?.Trim().ToLower();
                if (!string.IsNullOrEmpty(search))
                    rows = rows.Where(r => r.Login.ToLower().Contains(search)).ToList();

                UsersGrid.ItemsSource = rows;
                TxtCount.Text = $"Всего записей: {rows.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Администратор — Фильтр и поиск: список обновляется при изменении условий
        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        // Администратор — Добавление: окно нового пользователя, затем обновление списка
        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            var window = new AddEditUserWindow(null) { Owner = Window.GetWindow(this) };
            if (window.ShowDialog() == true)
                LoadData();
        }

        // Администратор — Редактирование: окно выбранного пользователя, затем обновление списка
        private void MenuEdit_Click(object sender, RoutedEventArgs e)
        {
            if (!(UsersGrid.SelectedItem is Auth.UserRow row)) return;

            var window = new AddEditUserWindow(row) { Owner = Window.GetWindow(this) };
            if (window.ShowDialog() == true)
                LoadData();
        }

        // Администратор — Удаление: нельзя удалить себя и последнего администратора; после подтверждения
        private void MenuDelete_Click(object sender, RoutedEventArgs e)
        {
            if (!(UsersGrid.SelectedItem is Auth.UserRow row)) return;

            try
            {
                if (row.Login == Manager.UserLogin)
                {
                    MessageBox.Show("Нельзя удалить самого себя.", "Удаление невозможно",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                if (row.RoleName == Manager.RoleAdmin && Auth.AdminCount() <= 1)
                {
                    MessageBox.Show("Нельзя удалить последнего администратора.", "Удаление невозможно",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var answer = MessageBox.Show($"Удалить пользователя «{row.Login}»?", "Подтверждение удаления",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning);
                if (answer != MessageBoxResult.Yes) return;

                Auth.DeleteUser(row.UserID);
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при удалении: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Администратор — Правый клик: выделяет строку под курсором перед открытием меню
        private void Grid_PreviewMouseRightButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            Manager.SelectRowUnderCursor(e.OriginalSource);
        }

        // Администратор — Меню строки: открывается только при выбранной строке
        private void Grid_ContextMenuOpening(object sender, ContextMenuEventArgs e)
        {
            if (UsersGrid.SelectedItem == null)
                e.Handled = true;
        }
    }
}
