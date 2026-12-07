using System;

namespace ВМФ_Мазина
{
    public static class ExerciseValidator
    {
        public const int MaxHours = 720; // 30 суток в море

        // Администратор, Офицер учений — Проверка формы учения: текст ошибки или null, если всё верно.
        // Проведённое учение — дата не в будущем, часы и оценка обязательны.
        // Запланированное — дата не в прошлом, часов и оценки ещё нет.
        public static string Validate(
            DateTime? date,
            string location,
            int shipsSelected,
            bool isConducted,
            string durationHoursText,
            string scoreText,
            out int? durationHours,
            out int? score)
        {
            durationHours = null;
            score = null;

            if (date == null)
                return "Выберите дату учения!";
            if (isConducted && date.Value.Date > DateTime.Today)
                return "Проведённое учение не может быть в будущем! Снимите отметку «проведено», чтобы запланировать.";
            if (!isConducted && date.Value.Date < DateTime.Today)
                return "Запланировать учение можно только на сегодня или позже!";
            if (string.IsNullOrWhiteSpace(location))
                return "Введите место проведения!";
            if (location.Trim().Length > 150)
                return "Место проведения — не более 150 символов!";
            if (shipsSelected < 1)
                return "Отметьте хотя бы один корабль!";

            if (!isConducted)
                return null; // часы и оценка появятся, когда учение проведут

            if (!int.TryParse(durationHoursText, out int hours) || hours <= 0 || hours > MaxHours)
                return $"Часы в море — целое число от 1 до {MaxHours} (не больше 30 суток)!";
            if (!int.TryParse(scoreText, out int s) || s < 1 || s > 5)
                return "Оценка должна быть целым числом от 1 до 5!";

            durationHours = hours;
            score = s;
            return null;
        }
    }
}
