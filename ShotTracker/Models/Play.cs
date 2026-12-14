using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace ShotTracker.Models
{
    /// <summary>
    /// Розыгрыш на тактической доске: название, вид, описание и последовательность шагов.
    /// Наследуется от EntityBase, поэтому хранится тем же JsonRepository&lt;T&gt;, что игроки и тренировки.
    /// </summary>
    public class Play : EntityBase
    {
        /// <summary>Максимальная длина названия.</summary>
        public const int MaxNameLength = 60;

        private string _name = string.Empty;
        private string _description = string.Empty;
        private List<PlayStep> _steps = new List<PlayStep>();

        /// <summary>
        /// Пустой конструктор. Нужен сериализатору JSON при загрузке данных из файла.
        /// </summary>
        public Play()
        {
        }

        /// <summary>
        /// Создаёт новый розыгрыш с одним шагом — начальной расстановкой.
        /// </summary>
        /// <param name="name">Название.</param>
        /// <param name="category">Вид розыгрыша.</param>
        /// <param name="description">Описание.</param>
        /// <exception cref="ArgumentException">Если название пустое или слишком длинное.</exception>
        public Play(string name, PlayCategory category, string description)
            : this(name, category, description, PlayStep.CreateStarting())
        {
        }

        /// <summary>
        /// Создаёт розыгрыш с заданным первым шагом (так строятся готовые шаблоны).
        /// </summary>
        /// <param name="name">Название.</param>
        /// <param name="category">Вид розыгрыша.</param>
        /// <param name="description">Описание.</param>
        /// <param name="firstStep">Первый шаг: начальная расстановка.</param>
        /// <exception cref="ArgumentException">Если название пустое или слишком длинное.</exception>
        public Play(string name, PlayCategory category, string description, PlayStep firstStep)
        {
            if (firstStep == null)
            {
                throw new ArgumentNullException(nameof(firstStep));
            }

            Name = name;
            Category = category;
            Description = description;
            _steps.Add(firstStep);
        }

        /// <summary>Название розыгрыша. Не может быть пустым.</summary>
        public string Name
        {
            get => _name;
            set => _name = CheckName(value);
        }

        /// <summary>Вид розыгрыша.</summary>
        public PlayCategory Category { get; set; }

        /// <summary>Описание розыгрыша.</summary>
        public string Description
        {
            get => _description;
            set => _description = value?.Trim() ?? string.Empty;
        }

        /// <summary>Русское название вида — для списка розыгрышей. В файл не пишется.</summary>
        [JsonIgnore]
        public string CategoryName => Category.ToRussian();

        /// <summary>Шаги розыгрыша только для чтения.</summary>
        [JsonIgnore]
        public IReadOnlyList<PlayStep> Steps => _steps;

        /// <summary>Закрытое свойство только для JSON.</summary>
        [JsonInclude]
        [JsonPropertyName("Steps")]
        private List<PlayStep> StepsData
        {
            get => _steps;
            set => _steps = value ?? new List<PlayStep>();
        }

        /// <summary>
        /// Вставляет шаг в указанное место.
        /// </summary>
        /// <param name="index">Номер места (с нуля).</param>
        /// <param name="step">Шаг.</param>
        public void InsertStep(int index, PlayStep step)
        {
            if (step == null)
            {
                throw new ArgumentNullException(nameof(step));
            }

            _steps.Insert(index, step);
        }

        /// <summary>
        /// Удаляет шаг. Единственный шаг удалить нельзя.
        /// </summary>
        /// <param name="index">Номер шага (с нуля).</param>
        /// <exception cref="InvalidOperationException">Если шаг остался один.</exception>
        public void RemoveStepAt(int index)
        {
            if (_steps.Count <= 1)
            {
                throw new InvalidOperationException("Нельзя удалить единственный шаг розыгрыша.");
            }

            _steps.RemoveAt(index);
        }

        /// <summary>
        /// Копирует название, вид и описание из другого розыгрыша (шаги и Id не трогает).
        /// Используется при редактировании.
        /// </summary>
        public void CopyFrom(Play other)
        {
            if (other == null)
            {
                throw new ArgumentNullException(nameof(other));
            }

            Name = other.Name;
            Category = other.Category;
            Description = other.Description;
        }

        /// <summary>
        /// Создаёт копию розыгрыша с новым Id и названием «… (копия)».
        /// </summary>
        public Play Duplicate()
        {
            const string suffix = " (копия)";
            string baseName = Name.Length + suffix.Length > MaxNameLength
                ? Name.Substring(0, MaxNameLength - suffix.Length)
                : Name;

            var copy = new Play
            {
                Name = baseName + suffix,
                Category = Category,
                Description = Description
            };

            foreach (PlayStep step in _steps)
            {
                copy._steps.Add(step.Clone());
            }

            return copy;
        }

        /// <summary>
        /// Переопределённая проверка: название не пустое и есть хотя бы один шаг.
        /// </summary>
        public override void Validate()
        {
            base.Validate();
            CheckName(_name);

            if (_steps.Count == 0)
            {
                throw new ArgumentException("В розыгрыше должен быть хотя бы один шаг.");
            }
        }

        /// <summary>
        /// Строка для списка — название розыгрыша.
        /// </summary>
        public override string ToString()
        {
            return Name;
        }

        private static string CheckName(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Название розыгрыша не может быть пустым.");
            }

            string trimmed = value.Trim();
            if (trimmed.Length > MaxNameLength)
            {
                throw new ArgumentException($"Название не может быть длиннее {MaxNameLength} символов.");
            }

            return trimmed;
        }
    }
}
