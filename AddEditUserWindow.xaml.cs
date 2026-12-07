using System;
using System.Windows;

namespace ВМФ_Мазина
{
    public partial class AddEditUserWindow : Window
    {
        private readonly Auth.UserRow _user; // null — новый пользователь

        // Администратор — Открытие окна: списки ролей и сотрудников, поля пользователя при изменении
        public AddEditUserWindow(Auth.UserRow user)
        {
            InitializeComponent();
            _user = user;
            Title = user == null ? "Добавление пользователя" : "Редактирование пользователя";

            try
            {
                ComboRole.ItemsSource = Auth.GetRoles();
                ComboEmployee.ItemsSource = Auth.GetEmployees();
                ComboEmployee.SelectedIndex = 0;

                if (user != null)
                {
                    TBLogin.Text = user.Login;
                    ComboRole.SelectedValue = user.RoleID;
                    if (user.PersonnelID != null)
                        ComboEmployee.SelectedValue = user.PersonnelID;
                    LblPassword.Text = "Новый пароль:";
                    PBPassword.ToolTip = "Оставьте пустым, чтобы не менять пароль";
                }
            }
            catch (Exception ex)
            {
                TxtError.Text = "Ошибка загрузки: " + ex.Message;
            }
        }

        // Администратор — Сохранение: проверка логина и пароля, защита последнего администратора, запись в БД
        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            TxtError.Text = "";
            string login = TBLogin.Text.Trim();
            string password = PBPassword.Password.Trim(); // пробелы по краям пароля не учитываются

            if (login.Length == 0) { TxtError.Text = "Введите логин!"; return; }
            if (login.Length > 50) { TxtError.Text = "Логин — не более 50 символов!"; return; }
            if (ComboRole.SelectedValue == null) { TxtError.Text = "Выберите роль!"; return; }
            if (_user == null && password.Length == 0) { TxtError.Text = "Введите пароль!"; return; }
            if (password.Length > 50) { TxtError.Text = "Пароль — не более 50 символов!"; return; }
            if (password.Length > 0 && password.Length < Auth.MinPasswordLength)
            {
                TxtError.Text = $"Пароль — не короче {Auth.MinPasswordLength} символов!";
                return;
            }

            int roleId = (int)ComboRole.SelectedValue;
            int? personnelId = ComboEmployee.SelectedValue as int?;

            try
            {
                if (Auth.LoginExists(login, _user?.UserID ?? 0))
                {
                    TxtError.Text = $"Логин «{login}» уже занят!";
                    return;
                }

                // у одного сотрудника — одна учётная запись
                if (personnelId != null)
                {
                    string other = Auth.LinkedLogin(personnelId.Value, _user?.UserID ?? 0);
                    if (other != null)
                    {
                        TxtError.Text = $"Этот сотрудник уже привязан к пользователю «{other}»!";
                        return;
                    }
                }

                // Нельзя оставить систему без администратора
                if (_user != null && _user.RoleName == Manager.RoleAdmin)
                {
                    var newRole = ((System.Collections.Generic.List<Auth.RoleItem>)ComboRole.ItemsSource)
                        .Find(r => r.RoleID == roleId);
                    if (newRole.RoleName != Manager.RoleAdmin && Auth.AdminCount() <= 1)
                    {
                        TxtError.Text = "Нельзя снять роль у последнего администратора!";
                        return;
                    }
                }

                Auth.SaveUser(_user?.UserID, login, password, roleId, personnelId);

                // Если администратор переименовал сам себя, обновляем подпись
                if (_user != null && _user.Login == Manager.UserLogin)
                    Manager.UserLogin = login;

                DialogResult = true;
            }
            catch (Exception ex)
            {
                TxtError.Text = "Ошибка сохранения: " + ex.Message;
            }
        }

        // Администратор — Отмена: закрывает окно без сохранения
        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
