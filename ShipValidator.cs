using System;
using System.Text.RegularExpressions;

namespace ВМФ_Мазина
{
    public static class ShipValidator
    {
        public const int MaxCrew = 3000;                          // «Адмирал Кузнецов» — около 2000 чел.
        public static readonly DateTime MinCommissionDate = new DateTime(1900, 1, 1); // «Коммуна» в строю с 1915 г.

        // Командир базы, Администратор — Проверка формы корабля: текст ошибки или null, если всё верно
        public static string Validate(
            string shipNumber,
            string shipName,
            bool isTypeSelected,
            bool isBaseSelected,
            DateTime? commissionDate,
            bool isStatusSelected,
            string crewCapacityText,
            out int crewCapacity)
        {
            crewCapacity = 0;
            shipNumber = (shipNumber ?? "").Trim();
            shipName = (shipName ?? "").Trim();

            if (shipNumber.Length == 0)
                return "Введите бортовой номер!";
            if (!Regex.IsMatch(shipNumber, @"^\d{3}$"))
                return "Бортовой номер — ровно 3 цифры (например, 055)!";

            if (shipName.Length == 0)
                return "Введите название корабля!";
            if (shipName.Length < 2 || shipName.Length > 100)
                return "Название — от 2 до 100 символов!";
            if (!Regex.IsMatch(shipName, @"^[А-Яа-яЁёA-Za-z0-9 \-]+$"))
                return "Название может содержать только буквы, цифры, пробел и дефис!";

            if (!isTypeSelected)
                return "Выберите тип корабля!";
            if (!isBaseSelected)
                return "Выберите базу!";

            if (commissionDate == null)
                return "Выберите дату ввода в строй!";
            if (commissionDate.Value.Date > DateTime.Today)
                return "Дата ввода в строй не может быть в будущем!";
            if (commissionDate.Value.Date < MinCommissionDate)
                return "Дата ввода в строй — не раньше 01.01.1900!";

            if (string.IsNullOrWhiteSpace(crewCapacityText))
                return "Введите численность экипажа!";
            if (!int.TryParse(crewCapacityText.Trim(), out crewCapacity) || crewCapacity < 1 || crewCapacity > MaxCrew)
                return $"Экипаж — целое число от 1 до {MaxCrew}!";

            if (!isStatusSelected)
                return "Выберите статус!";

            return null;
        }
    }
}
