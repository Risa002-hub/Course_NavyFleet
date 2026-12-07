using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace ВМФ_Мазина
{
    public partial class AddEditShipWindow : Window
    {
        private readonly int? _shipId;   // null — добавление нового корабля
        private string _imageName;       // имя файла фото в папке img (или null)
        private string _newImageSource;  // полный путь к выбранному файлу, копируется при сохранении

        // Командир базы, Администратор — Открытие окна: списки из справочников БД, поля корабля при изменении
        public AddEditShipWindow(int? shipId)
        {
            InitializeComponent();
            _shipId = shipId;
            Title = shipId == null ? "Добавление корабля" : "Редактирование корабля";

            DPCommissionDate.DisplayDateStart = ShipValidator.MinCommissionDate;
            DPCommissionDate.DisplayDateEnd = DateTime.Today;

            using (var db = NavyFleetEntities.GetContext())
            {
                ComboType.ItemsSource = db.ShipTypes.OrderBy(t => t.TypeName).ToList();
                ComboBase.ItemsSource = db.Bases.OrderBy(b => b.BaseName).ToList();
                ComboStatus.ItemsSource = db.ShipStatuses.OrderBy(s => s.StatusName).ToList();

                if (shipId != null)
                {
                    var ship = db.Ships.Find(shipId.Value);
                    TBShipNumber.Text = ship.ShipNumber;
                    TBShipName.Text = ship.ShipName;
                    ComboType.SelectedValue = ship.ShipTypeID;
                    ComboBase.SelectedValue = ship.BaseID;
                    DPCommissionDate.SelectedDate = ship.CommissionDate;
                    TBOperatingHours.Text = ship.OperatingHours.ToString();
                    TBCrewCapacity.Text = ship.CrewCapacity.ToString();
                    ComboStatus.SelectedValue = ship.StatusID;
                    _imageName = ship.ImagePath;

                    // история учений: из суммы часов проведённых учений складывается наработка
                    var history = ship.Exercises.OrderByDescending(x => x.ExerciseDate)
                        .Select(x => new ExercisesPage.ExerciseRow
                        {
                            Date = x.ExerciseDate, IsConducted = x.IsConducted, Location = x.Location,
                            Hours = x.DurationHours, Score = x.Score
                        }).ToList();
                    HistoryGrid.ItemsSource = history;
                    TxtHistory.Text = $"История учений ({history.Count(h => h.IsConducted)} проведено, " +
                                      $"{history.Count(h => !h.IsConducted)} запланировано)";
                }
                else
                {
                    DPCommissionDate.SelectedDate = DateTime.Today;
                    TBOperatingHours.Text = "0"; // у нового корабля наработка 0, дальше растёт от учений
                    TxtHistory.Text = "История учений: у нового корабля учений нет";
                }
            }
            ShowPreview();
        }

        // Командир базы, Администратор — Срок службы: пересчитывается при выборе даты, изменить вручную нельзя
        private void DPCommissionDate_SelectedDateChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            var date = DPCommissionDate.SelectedDate;
            TBServiceYears.Text = date == null ? "" : Ships.CalcServiceYears(date.Value, DateTime.Today).ToString();
        }

        // Командир базы, Администратор — Ввод чисел: в поле можно набрать только цифры
        private void DigitsOnly_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            e.Handled = !e.Text.All(char.IsDigit);
        }

        // Командир базы, Администратор — Выбор фото: окно «Открыть», только JPG и PNG
        private void BtnChooseImage_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog { Filter = "Изображения (*.jpg; *.jpeg; *.png)|*.jpg;*.jpeg;*.png" };
            if (dialog.ShowDialog(this) != true)
                return;
            _newImageSource = dialog.FileName;
            ShowPreview();
        }

        // Командир базы, Администратор — Удаление фото: у корабля будет заглушка
        private void BtnClearImage_Click(object sender, RoutedEventArgs e)
        {
            _imageName = null;
            _newImageSource = null;
            ShowPreview();
        }

        // Командир базы, Администратор — Показ фото: выбранный файл, текущее фото корабля или заглушка
        private void ShowPreview()
        {
            string path = _newImageSource ?? new Ships { ImagePath = _imageName }.FullImagePath;
            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad; // файл не блокируется
                bmp.UriSource = new Uri(path);
                bmp.EndInit();
                ImgPreview.Source = bmp;
            }
            catch
            {
                ImgPreview.Source = null; // файл повреждён или не картинка
            }
        }

        // Командир базы, Администратор — Сохранение фото: копирование в папку img под уникальным именем
        private string CopyImage()
        {
            Directory.CreateDirectory(Ships.ImageFolder);
            string name = DateTime.Now.ToString("yyyyMMddHHmmss") + Path.GetExtension(_newImageSource).ToLower();
            File.Copy(_newImageSource, Path.Combine(Ships.ImageFolder, name), true);
            return name;
        }

        // Командир базы, Администратор — Сохранение: проверка полей, уникальность номера, запись в БД
        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            TxtError.Text = "";

            string error = ShipValidator.Validate(
                TBShipNumber.Text, TBShipName.Text,
                ComboType.SelectedItem != null, ComboBase.SelectedItem != null,
                DPCommissionDate.SelectedDate, ComboStatus.SelectedItem != null,
                TBCrewCapacity.Text, out int crew);
            if (error != null)
            {
                TxtError.Text = error;
                return;
            }

            try
            {
                using (var db = NavyFleetEntities.GetContext())
                {
                    string number = TBShipNumber.Text.Trim();
                    int currentId = _shipId ?? 0;
                    if (db.Ships.Any(s => s.ShipNumber == number && s.ShipID != currentId))
                    {
                        TxtError.Text = $"Корабль с бортовым номером {number} уже есть!";
                        return;
                    }

                    Ships ship;
                    if (_shipId == null)
                    {
                        ship = new Ships { OperatingHours = 0 };
                        db.Ships.Add(ship);
                    }
                    else
                    {
                        ship = db.Ships.Find(_shipId.Value);
                        if (ship == null)
                        {
                            TxtError.Text = "Корабль не найден в БД (возможно, удалён)!";
                            return;
                        }
                    }

                    if (_newImageSource != null)
                        _imageName = CopyImage();

                    ship.ShipNumber = number;
                    ship.ShipName = TBShipName.Text.Trim();
                    ship.ShipTypeID = (int)ComboType.SelectedValue;
                    ship.BaseID = (int)ComboBase.SelectedValue;
                    ship.CommissionDate = DPCommissionDate.SelectedDate.Value.Date;
                    ship.CrewCapacity = crew;
                    ship.StatusID = (int)ComboStatus.SelectedValue;
                    ship.ImagePath = _imageName;
                    // OperatingHours здесь не меняется: наработку меняют только учения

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
    }
}
