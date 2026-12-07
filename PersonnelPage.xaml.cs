using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ВМФ_Мазина
{
    public partial class PersonnelPage : Page
    {
        public class PersonRow
        {
            public string FullName { get; set; }
            public string Position { get; set; }
            public int UnitID { get; set; }
            public string UnitText { get; set; }
            public string BaseName { get; set; }
            public DateTime BirthDate { get; set; }
            public DateTime EnlistmentDate { get; set; }
            public int? YearsOfService { get; set; }
        }

        public class UnitFilterItem
        {
            public int? UnitID { get; set; }
            public string Text { get; set; }
        }

        private readonly bool _ready;

        // Администратор — Открытие страницы: список подразделений для фильтра и загрузка личного состава
        public PersonnelPage()
        {
            InitializeComponent();
            using (var db = NavyFleetEntities.GetContext())
            {
                var items = new List<UnitFilterItem> { new UnitFilterItem { UnitID = null, Text = "Все подразделения" } };
                items.AddRange(db.Units.OrderBy(u => u.UnitNumber).ToList()
                    .Select(u => new UnitFilterItem { UnitID = u.UnitID, Text = $"{u.UnitNumber} ({u.Branch})" }));
                ComboUnit.ItemsSource = items;
            }
            ComboUnit.SelectedIndex = 0;
            _ready = true;
            LoadData();
        }

        // Администратор — Отображение: фильтр по подразделению, поиск, сортировка и счётчик; выслугу считает БД
        private void LoadData()
        {
            if (!_ready) return;
            try
            {
                List<PersonRow> rows;
                using (var db = NavyFleetEntities.GetContext())
                {
                    rows = db.Personnel.Select(p => new PersonRow
                    {
                        FullName = p.LastName + " " + p.FirstName + " " + (p.MiddleName ?? ""),
                        Position = p.Position,
                        UnitID = p.UnitID,
                        UnitText = p.Units.UnitNumber + " (" + p.Units.Branch + ")",
                        BaseName = p.Units.Bases.BaseName,
                        BirthDate = p.BirthDate,
                        EnlistmentDate = p.EnlistmentDate,
                        YearsOfService = p.YearsOfService
                    }).ToList();
                }
                int total = rows.Count;

                int? unitId = ComboUnit.SelectedValue as int?;
                if (unitId != null)
                    rows = rows.Where(r => r.UnitID == unitId.Value).ToList();

                string search = TBSearch.Text.Trim().ToLower();
                if (search != "")
                    rows = rows.Where(r => r.FullName.ToLower().Contains(search)
                                        || r.Position.ToLower().Contains(search)).ToList();

                switch (ComboSort.SelectedIndex)
                {
                    case 1: rows = rows.OrderByDescending(r => r.FullName).ToList(); break;
                    case 2: rows = rows.OrderByDescending(r => r.YearsOfService).ToList(); break;
                    case 3: rows = rows.OrderBy(r => r.YearsOfService).ToList(); break;
                    default: rows = rows.OrderBy(r => r.FullName).ToList(); break;
                }

                PersonnelGrid.ItemsSource = rows;
                TxtCount.Text = $"Показано: {rows.Count} из {total}";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при загрузке: " + ex.Message, "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Администратор — Поиск, фильтр и сортировка: список обновляется при изменении условий
        private void Filter_Changed(object sender, RoutedEventArgs e)
        {
            LoadData();
        }
    }
}
