using System;
using System.IO;

namespace ВМФ_Мазина
{
    // Дополнения к классам модели лежат здесь, а не в Ships.cs и др.:
    // файлы модели создаются заново при обновлении из базы, этот файл остаётся.

    public partial class NavyFleetEntities
    {
        // Все роли — Подключение: новый контекст базы NavyFleet на каждую операцию
        public static NavyFleetEntities GetContext()
        {
            return new NavyFleetEntities();
        }
    }

    public partial class Personnel
    {
        // Все роли — ФИО сотрудника одной строкой (отчества может не быть)
        public string FullName => $"{LastName} {FirstName} {MiddleName}".Trim();
    }

    public partial class Ships
    {
        // Папка с фотографиями — ВМФ_Мазина\img в самом проекте (туда же копируются новые фото).
        // Путь ОТНОСИТЕЛЬНЫЙ: от bin\Debug на два уровня вверх, поэтому фото хранятся вместе с проектом,
        // попадают в git и не теряются при переносе папки проекта на другой компьютер.
        public static string ImageFolder =>
            Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\img"));

        // Все роли — Просмотр: полный путь к фото корабля или к заглушке, если фото нет
        public string FullImagePath
        {
            get
            {
                if (!string.IsNullOrEmpty(ImagePath))
                {
                    string path = Path.Combine(ImageFolder, ImagePath);
                    if (File.Exists(path))
                        return path;
                }
                return Path.Combine(ImageFolder, "defaultShip.jpg");
            }
        }

        // Все роли — Просмотр: срок службы в полных годах от даты ввода в строй (не хранится в БД)
        public int ServiceYears => CalcServiceYears(CommissionDate, DateTime.Today);

        // Все роли — Расчёт срока службы: полные годы между датой ввода в строй и указанным днём
        public static int CalcServiceYears(DateTime commissionDate, DateTime today)
        {
            int years = today.Year - commissionDate.Year;
            if (commissionDate.Date > today.AddYears(-years))
                years--;
            return Math.Max(0, years);
        }
    }
}
