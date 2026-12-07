using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ВМФ_Мазина
{
    public partial class ShipsPage : Page
    {
        private const string AllTypes = "Все типы";
        private const string AllStatuses = "Все статусы";
        private const string AllBases = "Все базы";

        // Все роли — Открытие страницы: кнопки по правам роли, списки фильтров из справочников БД
        public ShipsPage()
        {
            InitializeComponent();
            BtnAddShip.Visibility = Manager.CanAddEditShips ? Visibility.Visible : Visibility.Collapsed;
            BtnUsers.Visibility = Manager.CanManageUsers ? Visibility.Visible : Visibility.Collapsed;
            BtnPersonnel.Visibility = Manager.CanViewPersonnel ? Visibility.Visible : Visibility.Collapsed;

            try
            {
                var db = NavyFleetEntities.GetContext();
                var types = new List<string> { AllTypes };
                types.AddRange(db.ShipTypes.OrderBy(t => t.TypeName).Select(t => t.TypeName).ToList());
                ComboTypeFilter.ItemsSource = types;

                var statuses = new List<string> { AllStatuses };
                statuses.AddRange(db.ShipStatuses.OrderBy(s => s.StatusName).Select(s => s.StatusName).ToList());
                ComboStatusFilter.ItemsSource = statuses;

                var bases = new List<string> { AllBases };
                bases.AddRange(db.Bases.OrderBy(b => b.BaseName).Select(b => b.BaseName).ToList());
                ComboBaseFilter.ItemsSource = bases;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить справочники: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            ComboTypeFilter.SelectedIndex = 0;
            ComboStatusFilter.SelectedIndex = 0;
            ComboBaseFilter.SelectedIndex = 0;
            ComboSort.SelectedIndex = 0;
        }

        // Все роли — Отображение: поиск, фильтры и сортировка по выбранным условиям, счётчик записей
        private void LoadShips()
        {
            if (!IsLoaded) return; // до показа страницы элементы ещё не готовы

            try
            {
                var db = NavyFleetEntities.GetContext();
                var query = db.Ships
                    .Include(s => s.Bases)
                    .Include(s => s.ShipTypes)
                    .Include(s => s.ShipStatuses)
                    .AsQueryable();
                int total = db.Ships.Count();

                // фильтр по типу
                string type = ComboTypeFilter.SelectedItem as string;
                if (!string.IsNullOrEmpty(type) && type != AllTypes)
                    query = query.Where(s => s.ShipTypes.TypeName == type);

                // фильтр по статусу
                string status = ComboStatusFilter.SelectedItem as string;
                if (!string.IsNullOrEmpty(status) && status != AllStatuses)
                    query = query.Where(s => s.ShipStatuses.StatusName == status);

                // фильтр по базе
                string baseName = ComboBaseFilter.SelectedItem as string;
                if (!string.IsNullOrEmpty(baseName) && baseName != AllBases)
                    query = query.Where(s => s.Bases.BaseName == baseName);

                // поиск по названию и бортовому номеру
                string search = TBSearch.Text.Trim().ToLower();
                if (search != "")
                    query = query.Where(s => s.ShipName.ToLower().Contains(search)
                                          || s.ShipNumber.Contains(search));

                // сортировка
                switch (ComboSort.SelectedIndex)
                {
                    case 1: query = query.OrderBy(s => s.ShipName); break;
                    case 2: query = query.OrderByDescending(s => s.ShipName); break;
                    case 3: query = query.OrderByDescending(s => s.CommissionDate); break;
                    case 4: query = query.OrderBy(s => s.CommissionDate); break;
                }

                var ships = query.ToList();
                ShipsDataGrid.ItemsSource = ships;
                TxtCount.Text = $"Показано: {ships.Count} из {total}";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Все роли — Возврат на страницу: список перечитывается (наработка могла измениться после учений)
        private void Page_IsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            if ((bool)e.NewValue)
                Dispatcher.BeginInvoke(new Action(LoadShips)); // окно ещё перестраивается — грузим чуть позже
        }

        // Все роли — Поиск: список обновляется при каждом изменении текста
        private void TBSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            LoadShips();
        }

        // Все роли — Фильтр и сортировка: список обновляется при выборе в любом из списков
        private void Filter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            LoadShips();
        }

        // Все роли — Правый клик: выделяет строку под курсором перед открытием меню
        private void ShipsDataGrid_PreviewMouseRightButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            Manager.SelectRowUnderCursor(e.OriginalSource);
        }

        // Командир базы, Администратор — Меню строки: пункты по правам роли; без прав меню не открывается
        private void ShipsDataGrid_ContextMenuOpening(object sender, ContextMenuEventArgs e)
        {
            MenuEdit.Visibility = Manager.CanAddEditShips ? Visibility.Visible : Visibility.Collapsed;
            MenuDelete.Visibility = Manager.CanDeleteShips ? Visibility.Visible : Visibility.Collapsed;

            if (ShipsDataGrid.SelectedItem == null || (!Manager.CanAddEditShips && !Manager.CanDeleteShips))
                e.Handled = true;
        }

        // Администратор — Удаление по условию: удаляется только корабль, не участвовавший в учениях
        private void BtnDeleteSelected_Click(object sender, RoutedEventArgs e)
        {
            var selected = ShipsDataGrid.SelectedItem as Ships;
            if (selected == null)
            {
                MessageBox.Show("Выберите корабль для удаления!", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                using (var db = NavyFleetEntities.GetContext())
                {
                    var ship = db.Ships.Include(s => s.Exercises).FirstOrDefault(s => s.ShipID == selected.ShipID);
                    if (ship == null)
                    {
                        MessageBox.Show("Корабль уже удалён из базы.", "Удаление",
                            MessageBoxButton.OK, MessageBoxImage.Information);
                        LoadShips();
                        return;
                    }

                    // УСЛОВИЕ: история учений не должна теряться
                    int exercises = ship.Exercises.Count;
                    if (exercises > 0)
                    {
                        MessageBox.Show($"Корабль «{ship.ShipName}» нельзя удалить: он участвовал в учениях ({exercises}).\n\n" +
                            "Удалить можно только ошибочно внесённый корабль без учений.",
                            "Удаление запрещено", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    var answer = MessageBox.Show($"Удалить корабль «{ship.ShipName}» (борт. № {ship.ShipNumber})?\n\n" +
                        "Это действие нельзя отменить.", "Подтверждение удаления",
                        MessageBoxButton.YesNo, MessageBoxImage.Warning);
                    if (answer != MessageBoxResult.Yes)
                        return;

                    db.Ships.Remove(ship);
                    db.SaveChanges();
                }
                LoadShips();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при удалении: " + (ex.InnerException?.InnerException?.Message
                    ?? ex.InnerException?.Message ?? ex.Message), "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Все роли — Переход: страница учений
        private void BtnExercises_Click(object sender, RoutedEventArgs e)
        {
            Manager.MainFrame.Navigate(new ExercisesPage());
        }

        // Администратор — Переход: страница личного состава
        private void BtnPersonnel_Click(object sender, RoutedEventArgs e)
        {
            Manager.MainFrame.Navigate(new PersonnelPage());
        }

        // Все роли — Переход: страница статистики
        private void BtnStatistics_Click(object sender, RoutedEventArgs e)
        {
            Manager.MainFrame.Navigate(new StatisticsPage());
        }

        // Все роли — Выгрузка в Excel: показанный список кораблей сохраняется в файл .xlsx (ExcelExport.cs)
        private void BtnExport_Click(object sender, RoutedEventArgs e)
        {
            var ships = ShipsDataGrid.ItemsSource as List<Ships>;
            if (ships == null || ships.Count == 0)
            {
                MessageBox.Show("Список пуст — выгружать нечего.", "Выгрузка",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Книга Excel (*.xlsx)|*.xlsx",
                FileName = $"Корабли_{DateTime.Now:yyyy-MM-dd_HH-mm}.xlsx",
                // по умолчанию — папка «Выгрузки» в корне проекта (относительный путь, см. Manager.ExportFolder)
                InitialDirectory = Manager.ExportFolder
            };
            if (dialog.ShowDialog() != true)
                return;

            try
            {
                var headers = new[] { "Бортовой номер", "Название", "Тип", "База", "Дата ввода в строй",
                                      "Срок службы, лет", "Наработка, ч", "Экипаж", "Статус" };
                var rows = ships.Select(s => new object[] { s.ShipNumber, s.ShipName, s.ShipTypes.TypeName,
                    s.Bases.BaseName, s.CommissionDate.ToString("dd.MM.yyyy"), s.ServiceYears,
                    s.OperatingHours, s.CrewCapacity, s.ShipStatuses.StatusName });
                var widths = new double[] { 16, 26, 34, 42, 20, 17, 15, 10, 22 };

                ExcelExport.Save(dialog.FileName, "Корабли", headers, rows, widths);
                MessageBox.Show($"Выгружено кораблей: {ships.Count}.\n{dialog.FileName}", "Выгрузка",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить файл (возможно, он открыт в Excel): " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Администратор — Переход: страница пользователей
        private void BtnUsers_Click(object sender, RoutedEventArgs e)
        {
            Manager.MainFrame.Navigate(new UsersPage());
        }

        // Командир базы, Администратор — Добавление: окно нового корабля, затем обновление списка
        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            var window = new AddEditShipWindow(null) { Owner = Window.GetWindow(this) };
            if (window.ShowDialog() == true)
                LoadShips();
        }

        // Командир базы, Администратор — Редактирование: окно выбранного корабля, затем обновление списка
        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            var selected = ShipsDataGrid.SelectedItem as Ships;
            if (selected == null)
            {
                MessageBox.Show("Выберите корабль для редактирования!", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var window = new AddEditShipWindow(selected.ShipID) { Owner = Window.GetWindow(this) };
            if (window.ShowDialog() == true)
                LoadShips();
        }
    }
}
