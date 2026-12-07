using Microsoft.VisualStudio.TestTools.UnitTesting;
using System;
using ВМФ_Мазина;

namespace ВМФ_МазинаTests
{
    [TestClass]
    public class ShipValidatorTests
    {
        // поля формы корабля, по умолчанию все значения верные
        private class ShipForm
        {
            public string ShipNumber = "055";
            public string ShipName = "Маршал Устинов";
            public bool IsTypeSelected = true;
            public bool IsBaseSelected = true;
            public DateTime? CommissionDate = new DateTime(1986, 9, 15);
            public bool IsStatusSelected = true;
            public string CrewCapacity = "485";
        }

        // Командир базы, Администратор — Проверка формы корабля: передаёт поля формы в ShipValidator.Validate
        private static string Run(ShipForm f, out int crew)
        {
            return ShipValidator.Validate(f.ShipNumber, f.ShipName, f.IsTypeSelected, f.IsBaseSelected,
                f.CommissionDate, f.IsStatusSelected, f.CrewCapacity, out crew);
        }

        // Командир базы, Администратор — Проверка формы корабля: все поля верны, ошибки нет, экипаж разобран
        [TestMethod]
        public void Validate_AllFieldsValid_NullReturnedAndCrewParsed()
        {
            // Arrange
            ShipForm form = new ShipForm();

            // Act
            string error = Run(form, out int crew);

            // Assert
            Assert.IsNull(error);
            Assert.AreEqual(485, crew);
        }

        // Командир базы, Администратор — Проверка бортового номера: пустой номер даёт ошибку
        [TestMethod]
        public void Validate_ShipNumberEmpty_ErrorReturned()
        {
            // Arrange
            ShipForm form = new ShipForm { ShipNumber = "" };

            // Act
            string error = Run(form, out _);

            // Assert
            Assert.AreEqual("Введите бортовой номер!", error);
        }

        // Командир базы, Администратор — Проверка бортового номера: две цифры не принимаются
        [TestMethod]
        public void Validate_ShipNumberTwoDigits_ErrorReturned()
        {
            // Arrange
            ShipForm form = new ShipForm { ShipNumber = "55" };

            // Act
            string error = Run(form, out _);

            // Assert
            Assert.AreEqual("Бортовой номер — ровно 3 цифры (например, 055)!", error);
        }

        // Командир базы, Администратор — Проверка бортового номера: четыре цифры не принимаются
        [TestMethod]
        public void Validate_ShipNumberFourDigits_ErrorReturned()
        {
            // Arrange
            ShipForm form = new ShipForm { ShipNumber = "0555" };

            // Act
            string error = Run(form, out _);

            // Assert
            Assert.AreEqual("Бортовой номер — ровно 3 цифры (например, 055)!", error);
        }

        // Командир базы, Администратор — Проверка бортового номера: буква в номере не принимается
        [TestMethod]
        public void Validate_ShipNumberWithLetter_ErrorReturned()
        {
            // Arrange
            ShipForm form = new ShipForm { ShipNumber = "05a" };

            // Act
            string error = Run(form, out _);

            // Assert
            Assert.AreEqual("Бортовой номер — ровно 3 цифры (например, 055)!", error);
        }

        // Командир базы, Администратор — Проверка названия: пустое название даёт ошибку
        [TestMethod]
        public void Validate_ShipNameEmpty_ErrorReturned()
        {
            // Arrange
            ShipForm form = new ShipForm { ShipName = "" };

            // Act
            string error = Run(form, out _);

            // Assert
            Assert.AreEqual("Введите название корабля!", error);
        }

        // Командир базы, Администратор — Проверка названия: один символ слишком короткий
        [TestMethod]
        public void Validate_ShipNameOneChar_ErrorReturned()
        {
            // Arrange
            ShipForm form = new ShipForm { ShipName = "М" };

            // Act
            string error = Run(form, out _);

            // Assert
            Assert.AreEqual("Название — от 2 до 100 символов!", error);
        }

        // Командир базы, Администратор — Проверка названия: символ «@» не допускается
        [TestMethod]
        public void Validate_ShipNameWithAt_ErrorReturned()
        {
            // Arrange
            ShipForm form = new ShipForm { ShipName = "Маршал@Устинов" };

            // Act
            string error = Run(form, out _);

            // Assert
            Assert.AreEqual("Название может содержать только буквы, цифры, пробел и дефис!", error);
        }

        // Командир базы, Администратор — Проверка названия: дефис допускается
        [TestMethod]
        public void Validate_ShipNameWithHyphen_NullReturned()
        {
            // Arrange
            ShipForm form = new ShipForm { ShipName = "Орехово-Зуево" };

            // Act
            string error = Run(form, out _);

            // Assert
            Assert.IsNull(error);
        }

        // Командир базы, Администратор — Проверка выбора типа: тип не выбран даёт ошибку
        [TestMethod]
        public void Validate_TypeNotSelected_ErrorReturned()
        {
            // Arrange
            ShipForm form = new ShipForm { IsTypeSelected = false };

            // Act
            string error = Run(form, out _);

            // Assert
            Assert.AreEqual("Выберите тип корабля!", error);
        }

        // Командир базы, Администратор — Проверка выбора базы: база не выбрана даёт ошибку
        [TestMethod]
        public void Validate_BaseNotSelected_ErrorReturned()
        {
            // Arrange
            ShipForm form = new ShipForm { IsBaseSelected = false };

            // Act
            string error = Run(form, out _);

            // Assert
            Assert.AreEqual("Выберите базу!", error);
        }

        // Командир базы, Администратор — Проверка выбора статуса: статус не выбран даёт ошибку
        [TestMethod]
        public void Validate_StatusNotSelected_ErrorReturned()
        {
            // Arrange
            ShipForm form = new ShipForm { IsStatusSelected = false };

            // Act
            string error = Run(form, out _);

            // Assert
            Assert.AreEqual("Выберите статус!", error);
        }

        // Командир базы, Администратор — Проверка даты ввода: пустая дата даёт ошибку
        [TestMethod]
        public void Validate_CommissionDateNull_ErrorReturned()
        {
            // Arrange
            ShipForm form = new ShipForm { CommissionDate = null };

            // Act
            string error = Run(form, out _);

            // Assert
            Assert.AreEqual("Выберите дату ввода в строй!", error);
        }

        // Командир базы, Администратор — Проверка даты ввода: завтрашняя дата в будущем не принимается
        [TestMethod]
        public void Validate_CommissionDateTomorrow_ErrorReturned()
        {
            // Arrange
            ShipForm form = new ShipForm { CommissionDate = DateTime.Today.AddDays(1) };

            // Act
            string error = Run(form, out _);

            // Assert
            Assert.AreEqual("Дата ввода в строй не может быть в будущем!", error);
        }

        // Командир базы, Администратор — Проверка даты ввода: сегодняшняя дата допускается
        [TestMethod]
        public void Validate_CommissionDateToday_NullReturned()
        {
            // Arrange
            ShipForm form = new ShipForm { CommissionDate = DateTime.Today };

            // Act
            string error = Run(form, out _);

            // Assert
            Assert.IsNull(error);
        }

        // Командир базы, Администратор — Проверка даты ввода: 31.12.1899 раньше минимальной даты не принимается
        [TestMethod]
        public void Validate_CommissionDate1899_ErrorReturned()
        {
            // Arrange
            ShipForm form = new ShipForm { CommissionDate = new DateTime(1899, 12, 31) };

            // Act
            string error = Run(form, out _);

            // Assert
            Assert.AreEqual("Дата ввода в строй — не раньше 01.01.1900!", error);
        }

        // Командир базы, Администратор — Проверка даты ввода: 01.01.1900 — граница, допускается
        [TestMethod]
        public void Validate_CommissionDate1900_NullReturned()
        {
            // Arrange
            ShipForm form = new ShipForm { CommissionDate = new DateTime(1900, 1, 1) };

            // Act
            string error = Run(form, out _);

            // Assert
            Assert.IsNull(error);
        }

        // Командир базы, Администратор — Проверка экипажа: пустое поле даёт ошибку
        [TestMethod]
        public void Validate_CrewEmpty_ErrorReturned()
        {
            // Arrange
            ShipForm form = new ShipForm { CrewCapacity = "" };

            // Act
            string error = Run(form, out _);

            // Assert
            Assert.AreEqual("Введите численность экипажа!", error);
        }

        // Командир базы, Администратор — Проверка экипажа: ноль не принимается
        [TestMethod]
        public void Validate_Crew0_ErrorReturned()
        {
            // Arrange
            ShipForm form = new ShipForm { CrewCapacity = "0" };

            // Act
            string error = Run(form, out _);

            // Assert
            Assert.AreEqual("Экипаж — целое число от 1 до 3000!", error);
        }

        // Командир базы, Администратор — Проверка экипажа: значение выше 3000 не принимается
        [TestMethod]
        public void Validate_Crew3001_ErrorReturned()
        {
            // Arrange
            ShipForm form = new ShipForm { CrewCapacity = "3001" };

            // Act
            string error = Run(form, out _);

            // Assert
            Assert.AreEqual("Экипаж — целое число от 1 до 3000!", error);
        }

        // Командир базы, Администратор — Проверка экипажа: буквы не принимаются
        [TestMethod]
        public void Validate_CrewAbc_ErrorReturned()
        {
            // Arrange
            ShipForm form = new ShipForm { CrewCapacity = "abc" };

            // Act
            string error = Run(form, out _);

            // Assert
            Assert.AreEqual("Экипаж — целое число от 1 до 3000!", error);
        }

        // Командир базы, Администратор — Проверка экипажа: 1 — нижняя граница, допускается
        [TestMethod]
        public void Validate_Crew1_NullReturnedAndCrewIs1()
        {
            // Arrange
            ShipForm form = new ShipForm { CrewCapacity = "1" };

            // Act
            string error = Run(form, out int crew);

            // Assert
            Assert.IsNull(error);
            Assert.AreEqual(1, crew);
        }

        // Командир базы, Администратор — Проверка экипажа: 3000 — верхняя граница, допускается
        [TestMethod]
        public void Validate_Crew3000_NullReturnedAndCrewIs3000()
        {
            // Arrange
            ShipForm form = new ShipForm { CrewCapacity = "3000" };

            // Act
            string error = Run(form, out int crew);

            // Assert
            Assert.IsNull(error);
            Assert.AreEqual(3000, crew);
        }
    }

    [TestClass]
    public class ShipServiceYearsTests
    {
        // Все роли — Проверка срока службы: за день до годовщины полный год ещё не засчитан
        [TestMethod]
        public void CalcServiceYears_DayBeforeAnniversary_25Returned()
        {
            // Arrange
            DateTime commissionDate = new DateTime(2000, 6, 15);
            DateTime today = new DateTime(2026, 6, 14);

            // Act
            int years = Ships.CalcServiceYears(commissionDate, today);

            // Assert
            Assert.AreEqual(25, years);
        }

        // Все роли — Проверка срока службы: в день годовщины засчитывается новый полный год
        [TestMethod]
        public void CalcServiceYears_OnAnniversary_26Returned()
        {
            // Arrange
            DateTime commissionDate = new DateTime(2000, 6, 15);
            DateTime today = new DateTime(2026, 6, 15);

            // Act
            int years = Ships.CalcServiceYears(commissionDate, today);

            // Assert
            Assert.AreEqual(26, years);
        }

        // Все роли — Проверка срока службы: в день ввода в строй срок службы 0 лет
        [TestMethod]
        public void CalcServiceYears_SameDay_0Returned()
        {
            // Arrange
            DateTime commissionDate = new DateTime(2026, 11, 17);
            DateTime today = new DateTime(2026, 11, 17);

            // Act
            int years = Ships.CalcServiceYears(commissionDate, today);

            // Assert
            Assert.AreEqual(0, years);
        }
    }
}
