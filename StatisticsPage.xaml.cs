using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ВМФ_Мазина
{
    public partial class StatisticsPage : Page
    {
        public class NameCount { public string Name { get; set; } public int Count { get; set; } }
        public class BaseRow { public string Name { get; set; } public int Exercises { get; set; } public string AvgText { get; set; } }
        public class TopRow { public string Name { get; set; } public string Type { get; set; } public int Hours { get; set; } }

        private List<BaseRow> _bases = new List<BaseRow>();
        private List<TopRow> _top = new List<TopRow>();
        private List<NameCount> _statuses = new List<NameCount>();

        // Все роли — Открытие страницы: по умолчанию период — с начала года по сегодня
        public StatisticsPage()
        {
            InitializeComponent();
            DPFrom.SelectedDate = new DateTime(DateTime.Today.Year, 1, 1);
            DPTo.SelectedDate = DateTime.Today;
        }

        // Все роли — Смена периода: статистика пересчитывается сразу
        private void Period_Changed(object sender, SelectionChangedEventArgs e)
        {
            Calculate();
        }

        // Все роли — Статистика: флот сейчас; учения за период — количество, часы, оценки, базы, топ кораблей
        private void Calculate()
        {
            if (DPFrom.SelectedDate == null || DPTo.SelectedDate == null)
                return; // вторая дата ещё не выбрана

            DateTime from = DPFrom.SelectedDate.Value.Date;
            DateTime to = DPTo.SelectedDate.Value.Date;
            if (from > to)
            {
                // сообщение показываем после смены даты, а не во время неё
                Dispatcher.BeginInvoke(new Action(() => MessageBox.Show(
                    "Дата начала не может быть позже даты окончания.", "Статистика",
                    MessageBoxButton.OK, MessageBoxImage.Warning)));
                return;
            }

            try
            {
                using (var db = NavyFleetEntities.GetContext())
                {
                    var ships = db.Ships.Include(s => s.ShipStatuses).ToList();
                    int ready = ships.Count(s => s.ShipStatuses.StatusName != "На ремонте"
                                              && s.ShipStatuses.StatusName != "Требует ремонта");
                    TBShips.Text = $"Кораблей всего: {ships.Count}";
                    TBReady.Text = $"Готовы к выходу в море (не на ремонте): {ready}";

                    // учения периода (обе даты включительно)
                    var period = db.Exercises
                        .Include(e => e.Units.Bases).Include(e => e.Ships.Select(s => s.ShipTypes))
                        .Where(e => e.ExerciseDate >= from && e.ExerciseDate <= to).ToList();
                    var done = period.Where(e => e.IsConducted).ToList();

                    TBExercises.Text = $"Проведено: {done.Count}, запланировано: {period.Count - done.Count}";
                    TBHours.Text = $"Часов в море (сумма по учениям): {done.Sum(e => e.DurationHours ?? 0)}";
                    TBAvgScore.Text = "Средняя оценка: " + (done.Count == 0 ? "—" : done.Average(e => e.Score ?? 0).ToString("0.00"));

                    _bases = done.GroupBy(e => e.Units.Bases.BaseName)
                        .Select(g => new BaseRow { Name = g.Key, Exercises = g.Count(), AvgText = g.Average(e => e.Score ?? 0).ToString("0.00") })
                        .OrderByDescending(b => b.Exercises).ThenBy(b => b.Name).ToList();

                    // часы корабля за период = сумма часов проведённых учений, где он участвовал
                    _top = done.SelectMany(e => e.Ships.Select(s => new { s, h = e.DurationHours ?? 0 }))
                        .GroupBy(x => x.s.ShipID)
                        .Select(g => new TopRow { Name = g.First().s.ShipName, Type = g.First().s.ShipTypes.TypeName, Hours = g.Sum(x => x.h) })
                        .OrderByDescending(t => t.Hours).Take(5).ToList();

                    _statuses = ships.GroupBy(s => s.ShipStatuses.StatusName)
                        .Select(g => new NameCount { Name = g.Key, Count = g.Count() })
                        .OrderByDescending(x => x.Count).ToList();
                }

                GridBases.ItemsSource = _bases;
                GridTop.ItemsSource = _top;
                GridStatuses.ItemsSource = _statuses;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при расчёте статистики: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Все роли — Выгрузка в PDF: отчёт за период сохраняется встроенным в Windows принтером «Microsoft Print to PDF»
        // (пакеты не нужны). Файл пишется сразу по выбранному пути, без второго окна печати.
        private void BtnPdf_Click(object sender, RoutedEventArgs e)
        {
            if (DPFrom.SelectedDate == null || DPTo.SelectedDate == null || DPFrom.SelectedDate > DPTo.SelectedDate)
            {
                MessageBox.Show("Сначала выберите правильный период.", "Выгрузка в PDF",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string period = $"{DPFrom.SelectedDate:dd.MM.yyyy} – {DPTo.SelectedDate:dd.MM.yyyy}";
            var dialog = new Microsoft.Win32.SaveFileDialog
            {
                Filter = "Документ PDF (*.pdf)|*.pdf",
                FileName = $"Статистика_{DPFrom.SelectedDate:yyyy-MM-dd}_{DPTo.SelectedDate:yyyy-MM-dd}.pdf",
                // по умолчанию — папка «Выгрузки» в корне проекта (относительный путь, см. Manager.ExportFolder)
                InitialDirectory = Manager.ExportFolder
            };
            if (dialog.ShowDialog() != true)
                return;

            // строки отчёта: (текст, стиль) — 0 обычный, 1 подзаголовок, 2 заголовок; таблицы — через «|»
            var lines = new List<Tuple<string, int>>
            {
                Tuple.Create("ВМФ РФ. Статистика учений", 2),
                Tuple.Create("Период: " + period + $"   (сформировано {DateTime.Now:dd.MM.yyyy HH:mm})", 0),
                Tuple.Create("", 0),
                Tuple.Create("Флот сейчас", 1), Tuple.Create(TBShips.Text, 0), Tuple.Create(TBReady.Text, 0), Tuple.Create("", 0),
                Tuple.Create("Учения за период", 1), Tuple.Create(TBExercises.Text, 0), Tuple.Create(TBHours.Text, 0),
                Tuple.Create(TBAvgScore.Text, 0), Tuple.Create("", 0),
                Tuple.Create("Учения за период по базам", 1), Tuple.Create("База|Учений|Ср. оценка", 3)
            };
            lines.AddRange(_bases.Count == 0 ? new[] { Tuple.Create("За период проведённых учений нет.", 0) }
                : _bases.Select(b => Tuple.Create($"{b.Name}|{b.Exercises}|{b.AvgText}", 4)));
            lines.Add(Tuple.Create("", 0));
            lines.Add(Tuple.Create("Топ-5 кораблей по часам в море за период", 1));
            lines.Add(Tuple.Create("Корабль|Тип|Часов", 3));
            lines.AddRange(_top.Count == 0 ? new[] { Tuple.Create("Нет данных.", 0) }
                : _top.Select(t => Tuple.Create($"{t.Name}|{t.Type}|{t.Hours}", 4)));
            lines.Add(Tuple.Create("", 0));
            lines.Add(Tuple.Create("Корабли по статусам (сейчас)", 1));
            lines.Add(Tuple.Create("Статус|Кораблей|", 3));
            lines.AddRange(_statuses.Select(s => Tuple.Create($"{s.Name}|{s.Count}|", 4)));

            try
            {
                SavePdf(dialog.FileName, lines);
                MessageBox.Show("Отчёт сохранён:\n" + dialog.FileName, "Выгрузка в PDF",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить PDF: " + ex.Message +
                    "\n\nПроверьте, что в Windows есть принтер «Microsoft Print to PDF» и файл не открыт.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Все роли — Печать в PDF: строки рисуются на страницах A4 и сохраняются в файл через «Microsoft Print to PDF»
        private static void SavePdf(string path, List<Tuple<string, int>> lines)
        {
            var fonts = new[]
            {
                new Font("Calibri", 11), new Font("Calibri", 13, System.Drawing.FontStyle.Bold),
                new Font("Calibri", 18, System.Drawing.FontStyle.Bold), new Font("Calibri", 11, System.Drawing.FontStyle.Bold),
                new Font("Calibri", 11)
            };
            int next = 0;

            using (var doc = new PrintDocument())
            {
                doc.PrinterSettings.PrinterName = "Microsoft Print to PDF";
                doc.PrinterSettings.PrintToFile = true;  // печатаем не на бумагу, а в файл
                doc.PrinterSettings.PrintFileName = path;
                doc.DocumentName = "Статистика ВМФ";
                doc.PrintController = new StandardPrintController(); // без окна «Идёт печать…»
                if (!doc.PrinterSettings.IsValid)
                    throw new InvalidOperationException("принтер «Microsoft Print to PDF» не найден");

                doc.PrintPage += (s, e) =>
                {
                    float x = e.MarginBounds.Left, y = e.MarginBounds.Top, width = e.MarginBounds.Width;
                    // столбцы таблицы: название — широкий, два числовых — узкие
                    float[] colX = { x, x + width * 0.6f, x + width * 0.8f };
                    while (next < lines.Count)
                    {
                        var line = lines[next];
                        var font = fonts[line.Item2];
                        float h = font.GetHeight(e.Graphics) + (line.Item2 == 1 ? 6 : 2);
                        if (y + h > e.MarginBounds.Bottom) { e.HasMorePages = true; return; }

                        if (line.Item2 >= 3) // строка таблицы
                        {
                            var cells = line.Item1.Split('|');
                            for (int c = 0; c < cells.Length && c < 3; c++)
                                e.Graphics.DrawString(cells[c], font, Brushes.Black, colX[c], y);
                            if (line.Item2 == 3)
                                e.Graphics.DrawLine(Pens.Gray, x, y + h - 1, x + width, y + h - 1);
                        }
                        else
                            e.Graphics.DrawString(line.Item1, font, Brushes.Black, x, y + (line.Item2 == 1 ? 4 : 0));

                        y += h;
                        next++;
                    }
                    e.HasMorePages = false;
                };
                doc.Print();
            }
            foreach (var f in fonts) f.Dispose();
        }
    }
}
