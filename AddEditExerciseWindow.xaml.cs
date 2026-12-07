using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data.Entity;
using System.Linq;
using System.Windows;

namespace ВМФ_Мазина
{
    public partial class AddEditExerciseWindow : Window
    {
        private class ShipItem : INotifyPropertyChanged
        {
            public int ShipID { get; set; }
            public string Text { get; set; }
            public DateTime CommissionDate { get; set; }
            public string Name { get; set; }

            private bool _isChecked;
            public bool IsChecked
            {
                get => _isChecked;
                set { _isChecked = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsChecked))); }
            }
            public event PropertyChangedEventHandler PropertyChanged;
        }

        private class UnitItem
        {
            public int? UnitID { get; set; }
            public string Text { get; set; }
        }

        private readonly int? _exerciseId;
        private readonly List<ShipItem> _ships;

        // Администратор, Офицер учений — Открытие окна: списки кораблей и подразделений; conduct=true — режим «Провести»
        public AddEditExerciseWindow(int? exerciseId, bool conduct = false)
        {
            InitializeComponent();
            _exerciseId = exerciseId;
            Title = conduct ? "Проведение учения" : exerciseId == null ? "Новое учение" : "Редактирование учения";

            using (var db = NavyFleetEntities.GetContext())
            {
                _ships = db.Ships.OrderBy(s => s.ShipName).ToList()
                    .Select(s => new ShipItem
                    {
                        ShipID = s.ShipID,
                        Name = s.ShipName,
                        CommissionDate = s.CommissionDate,
                        Text = $"{s.ShipNumber} — {s.ShipName}"
                    }).ToList();
                LBShips.ItemsSource = _ships;

                var units = new List<UnitItem> { new UnitItem { UnitID = null, Text = "— не выбрано —" } };
                units.AddRange(db.Units.OrderBy(u => u.UnitNumber).ToList()
                    .Select(u => new UnitItem { UnitID = u.UnitID, Text = $"{u.UnitNumber} ({u.Branch})" }));
                ComboUnit.ItemsSource = units;
                ComboUnit.SelectedIndex = 0;

                if (exerciseId != null)
                {
                    var ex = db.Exercises.Include(x => x.Ships).First(x => x.ExerciseID == exerciseId.Value);
                    CBConducted.IsChecked = ex.IsConducted || conduct;
                    // проводим запланированное раньше срока — дата становится сегодняшней
                    DPDate.SelectedDate = conduct && ex.ExerciseDate > DateTime.Today ? DateTime.Today : ex.ExerciseDate;
                    TBLocation.Text = ex.Location;
                    TBHours.Text = ex.DurationHours?.ToString() ?? "";
                    TBScore.Text = ex.Score?.ToString() ?? "";
                    ComboUnit.SelectedValue = ex.UnitID;
                    var ids = ex.Ships.Select(s => s.ShipID).ToList();
                    foreach (var item in _ships.Where(s => ids.Contains(s.ShipID)))
                        item.IsChecked = true;
                }
                else
                {
                    CBConducted.IsChecked = true;
                    DPDate.SelectedDate = DateTime.Today;
                }
            }
            CBConducted_Changed(null, null);
        }

        // Администратор, Офицер учений — Проведено/запланировано: часы и оценка доступны только проведённому учению
        private void CBConducted_Changed(object sender, RoutedEventArgs e)
        {
            if (TBHours == null) return; // окно ещё строится
            bool conducted = CBConducted.IsChecked == true;
            TBHours.IsEnabled = conducted;
            TBScore.IsEnabled = conducted;
            if (!conducted) { TBHours.Text = ""; TBScore.Text = ""; }
        }

        // Администратор, Офицер учений — Выбор даты: в календаре доступна любая дата;
        // дата в будущем сама делает учение запланированным (провести будущее учение нельзя)
        private void DPDate_SelectedDateChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            bool future = DPDate.SelectedDate != null && DPDate.SelectedDate.Value.Date > DateTime.Today;
            if (future)
                CBConducted.IsChecked = false;
            CBConducted.IsEnabled = !future;
        }

        // Администратор, Офицер учений — Сохранение: проверка, пересчёт наработки (только для проведённых), запись в БД
        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            TxtError.Text = "";
            var chosen = _ships.Where(s => s.IsChecked).ToList();
            bool conducted = CBConducted.IsChecked == true;

            string error = ExerciseValidator.Validate(
                DPDate.SelectedDate, TBLocation.Text, chosen.Count, conducted,
                TBHours.Text, TBScore.Text, out int? hours, out int? score);

            if (error == null && ComboUnit.SelectedValue == null)
                error = "Выберите подразделение, проводящее учение!";

            if (error == null)
            {
                var tooEarly = chosen.FirstOrDefault(s => s.CommissionDate.Date > DPDate.SelectedDate.Value.Date);
                if (tooEarly != null)
                    error = $"Корабль «{tooEarly.Name}» введён в строй {tooEarly.CommissionDate:dd.MM.yyyy} — позже даты учения!";
            }

            if (error != null)
            {
                TxtError.Text = error;
                return;
            }

            try
            {
                using (var db = NavyFleetEntities.GetContext())
                {
                    Exercises exercise;
                    if (_exerciseId == null)
                    {
                        exercise = new Exercises();
                        db.Exercises.Add(exercise);
                    }
                    else
                    {
                        exercise = db.Exercises.Include(x => x.Ships).First(x => x.ExerciseID == _exerciseId.Value);

                        // снимаем старые часы (если учение было проведено), ниже начислим новые
                        if (exercise.IsConducted)
                            foreach (var ship in exercise.Ships)
                                ship.OperatingHours = Math.Max(0, ship.OperatingHours - (exercise.DurationHours ?? 0));
                        exercise.Ships.Clear();
                    }

                    exercise.IsConducted = conducted;
                    exercise.ExerciseDate = DPDate.SelectedDate.Value.Date;
                    exercise.Location = TBLocation.Text.Trim();
                    exercise.UnitID = (int)ComboUnit.SelectedValue;
                    exercise.DurationHours = hours;
                    exercise.Score = score;

                    var ids = chosen.Select(s => s.ShipID).ToList();
                    foreach (var ship in db.Ships.Where(s => ids.Contains(s.ShipID)).ToList())
                    {
                        exercise.Ships.Add(ship);
                        if (conducted)
                            ship.OperatingHours += hours.Value;
                    }

                    db.SaveChanges();
                }
                DialogResult = true;
            }
            catch (Exception ex)
            {
                TxtError.Text = "Ошибка сохранения: " + (ex.InnerException?.InnerException?.Message
                    ?? ex.InnerException?.Message ?? ex.Message);
            }
        }

        // Администратор, Офицер учений — Отмена: закрывает окно без сохранения
        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }
    }
}
