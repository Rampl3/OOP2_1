using System;
using System.Text.Json.Serialization;

namespace ShotTracker.Models
{
    /// <summary>
    /// Игрок. Наследуется от EntityBase и получает от него Id и метод Validate.
    /// Пример инкапсуляции: данные лежат в закрытых (private) полях,
    /// а снаружи доступны только через свойства, которые проверяют значения.
    /// </summary>
    public class Player : EntityBase
    {
        /// <summary>Минимальный допустимый рост, см.</summary>
        public const int MinHeight = 140;

        /// <summary>Максимальный допустимый рост, см.</summary>
        public const int MaxHeight = 240;

        /// <summary>Минимальный допустимый вес, кг.</summary>
        public const int MinWeight = 40;

        /// <summary>Максимальный допустимый вес, кг.</summary>
        public const int MaxWeight = 160;

        private string _name = string.Empty;
        private int _number;
        private int _heightCm = 180;
        private int _weightKg = 80;

        /// <summary>
        /// Пустой конструктор. Нужен сериализатору JSON при загрузке данных из файла.
        /// </summary>
        public Player()
        {
        }

        /// <summary>
        /// Создаёт игрока с заданными данными. Все значения проверяются в свойствах.
        /// </summary>
        /// <exception cref="ArgumentException">Если какое-то значение некорректно.</exception>
        public Player(string name, int number, PlayerPosition position, int heightCm, int weightKg)
        {
            Name = name;
            Number = number;
            Position = position;
            HeightCm = heightCm;
            WeightKg = weightKg;
        }

        /// <summary>Имя и фамилия игрока. Не может быть пустым.</summary>
        public string Name
        {
            get => _name;
            set => _name = CheckName(value);
        }

        /// <summary>Игровой номер (от 0 до 99).</summary>
        public int Number
        {
            get => _number;
            set => _number = CheckNumber(value);
        }

        /// <summary>Игровая позиция.</summary>
        public PlayerPosition Position { get; set; }

        /// <summary>
        /// Русское название позиции — для вывода в списке игроков.
        /// Вычисляемое свойство: не хранится в файле (JsonIgnore).
        /// </summary>
        [JsonIgnore]
        public string PositionName => Position.ToRussian();

        /// <summary>Рост в сантиметрах.</summary>
        public int HeightCm
        {
            get => _heightCm;
            set => _heightCm = CheckHeight(value);
        }

        /// <summary>Вес в килограммах.</summary>
        public int WeightKg
        {
            get => _weightKg;
            set => _weightKg = CheckWeight(value);
        }

        /// <summary>
        /// Копирует данные из другого игрока (кроме Id).
        /// Используется при редактировании.
        /// </summary>
        /// <param name="other">Игрок, из которого берутся данные.</param>
        public void CopyFrom(Player other)
        {
            if (other == null)
            {
                throw new ArgumentNullException(nameof(other));
            }

            Name = other.Name;
            Number = other.Number;
            Position = other.Position;
            HeightCm = other.HeightCm;
            WeightKg = other.WeightKg;
        }

        /// <summary>
        /// Переопределённая проверка: сначала проверки базового класса,
        /// затем проверки, специфичные для игрока.
        /// </summary>
        public override void Validate()
        {
            base.Validate();
            CheckName(_name);
            CheckNumber(_number);
            CheckHeight(_heightCm);
            CheckWeight(_weightKg);
        }

        /// <summary>
        /// Строка для списка игроков, например «#7 Иван Петров (SG)».
        /// </summary>
        public override string ToString()
        {
            return $"#{Number} {Name} ({Position.ToShortName()})";
        }

        private static string CheckName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Имя игрока не может быть пустым.");
            }

            string trimmed = value.Trim();
            if (trimmed.Length > 50)
            {
                throw new ArgumentException("Имя игрока не может быть длиннее 50 символов.");
            }

            return trimmed;
        }

        private static int CheckNumber(int value)
        {
            if (value < 0 || value > 99)
            {
                throw new ArgumentException("Номер игрока должен быть от 0 до 99.");
            }

            return value;
        }

        private static int CheckHeight(int value)
        {
            if (value < MinHeight || value > MaxHeight)
            {
                throw new ArgumentException($"Рост должен быть от {MinHeight} до {MaxHeight} см.");
            }

            return value;
        }
        private static int CheckWeight(int value)
        {
            if (value < MinWeight || value > MaxWeight)
            {
                throw new ArgumentException($"Вес должен быть от {MinWeight} до {MaxWeight} кг.");
            }

            return value;
        }
    }
}
