using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ВМФ_Мазина
{
    public partial class ExercisesPage : Page
    {
        public class ExerciseRow
        {
            public int ExerciseID { get; set; }
            public DateTime Date { get; set; }
            public bool IsConducted { get; set; }
            public string StateText => IsConducted ? "Проведено" : "Запланировано";
            public string Location { get; set; }
            public string UnitText { get; set; }
            public string ShipsText { get; set; }
            public int? Hours { get; set; }
            public int? Score { get; set; }
        }

        private readonly bool _ready;

        // Все роли — Открытие страницы: кнопка добавления по правам роли, загрузка списка учений
        public ExercisesPage()
        {
            InitializeComponent();
            BtnAddExercise.Visibility = Manager.CanEditExercises ? Visibility.Visible : Visibility.Collapsed;
            _ready = true;
            LoadData();
        }

        // Все роли — Отображение: поиск, фильтр по состоянию, сортировка и счётчик записей
        private void LoadData()
        {
            if (!_ready) return;

            try
            {
                List<ExerciseRow> rows;
                int total;
                using (var db = NavyFleetEntities.GetContext())
                {
                    rows = db.Exercises.Include(e => e.Ships).Include(e => e.Units).ToList()
                        .Select(e => new ExerciseRow
                        {
                            ExerciseID = e.ExerciseID,
                            Date = e.ExerciseDate,
                            IsConducted = e.IsConducted,
                            Location = e.Location,
                            UnitText = $"{e.Units.UnitNumber} ({e.Units.Branch})",
                            ShipsText = string.Join(", ", e.Ships.Select(s => s.ShipName).OrderBy(n => n)),
                            Hours = e.DurationHours,
                            Score = e.Score
                        }).ToList();
                    total = rows.Count;
                }

                if (ComboState.SelectedIndex == 1) rows = rows.Where(r => r.IsConducted).ToList();
                if (ComboState.SelectedIndex == 2) rows = rows.Where(r => !r.IsConducted).ToList();

                string search = TBSearch.Text?.Trim().ToLower();
                if (!string.IsNullOrEmpty(search))
                    rows = rows.Where(r => (r.Location ?? "").ToLower().Contains(search)
                                        || (r.ShipsText ?? "").ToLower().Contains(search)).ToList();

                switch (ComboSort.SelectedIndex)
                {
                    case 1: rows = rows.OrderBy(r => r.Date).ToList(); break;
                    case 2: rows = rows.OrderByDescending(r => r.Hours ?? 0).ToList(); break;
                    case 3: rows = rows.OrderByDescending(r => r.Score ?? 0).ToList(); break;
                    default: rows = rows.OrderByDescending(r => r.Date).ToList(); break;
                }

                ExercisesGrid.ItemsSource = rows;
                TxtCount.Text = $"Показано: {rows.Count} из {total}";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Все роли — Поиск, фильтр и сортировка: список обновляется при изменении условий
        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        // Администратор, Офицер учений — Добавление: окно нового (проведённого или запланированного) учения
        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            var window = new AddEditExerciseWindow(null) { Owner = Window.GetWindow(this) };
            if (window.ShowDialog() == true)
                LoadData();
        }

        // Администратор, Офицер учений — Проведение: запланированное учение отмечается проведённым, вводятся часы и оценка
        private void MenuConduct_Click(object sender, RoutedEventArgs e)
        {
            if (!(ExercisesGrid.SelectedItem is ExerciseRow row)) return;

            var window = new AddEditExerciseWindow(row.ExerciseID, conduct: true) { Owner = Window.GetWindow(this) };
            if (window.ShowDialog() == true)
                LoadData();
        }

        // Администратор, Офицер учений — Редактирование: окно выбранного учения, затем обновление списка
        private void MenuEdit_Click(object sender, RoutedEventArgs e)
        {
            if (!(ExercisesGrid.SelectedItem is ExerciseRow row)) return;

            var window = new AddEditExerciseWindow(row.ExerciseID) { Owner = Window.GetWindow(this) };
            if (window.ShowDialog() == true)
                LoadData();
        }

        // Администратор, Офицер учений — Удаление: часы проведённого учения возвращаются кораблям
        private void MenuDelete_Click(object sender, RoutedEventArgs e)
        {
            if (!(ExercisesGrid.SelectedItem is ExerciseRow row)) return;

            string hoursNote = row.IsConducted ? $"\n\nНаработка кораблей уменьшится на {row.Hours} ч." : "";
            var answer = MessageBox.Show($"Удалить учение от {row.Date:dd.MM.yyyy} ({row.Location})?" + hoursNote,
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer != MessageBoxResult.Yes) return;

            try
            {
                using (var db = NavyFleetEntities.GetContext())
                {
                    var exercise = db.Exercises.Include(x => x.Ships)
                        .FirstOrDefault(x => x.ExerciseID == row.ExerciseID);
                    if (exercise == null) return;

                    if (exercise.IsConducted)
                        foreach (var ship in exercise.Ships)
                            ship.OperatingHours = Math.Max(0, ship.OperatingHours - (exercise.DurationHours ?? 0));

                    exercise.Ships.Clear();
                    db.Exercises.Remove(exercise);
                    db.SaveChanges();
                }
                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при удалении: " + (ex.InnerException?.Message ?? ex.Message),
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Все роли — Правый клик: выделяет строку под курсором перед открытием меню
        private void Grid_PreviewMouseRightButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            Manager.SelectRowUnderCursor(e.OriginalSource);
        }

        // Администратор, Офицер учений — Меню строки: только с правом; «Провести» — только для запланированных
        private void Grid_ContextMenuOpening(object sender, ContextMenuEventArgs e)
        {
            var row = ExercisesGrid.SelectedItem as ExerciseRow;
            if (row == null || !Manager.CanEditExercises)
            {
                e.Handled = true;
                return;
            }
            MenuConduct.Visibility = row.IsConducted ? Visibility.Collapsed : Visibility.Visible;
        }
    }
}
