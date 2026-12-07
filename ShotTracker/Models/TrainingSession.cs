using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Serialization;
using ShotTracker.Services;

namespace ShotTracker.Models
{
    /// <summary>
    /// Тренировка игрока: дата, место, заметки и список бросков.
    /// Список бросков закрыт (private) — снаружи его можно только читать,
    /// а добавлять и удалять броски — только через методы класса.
    /// </summary>
    public class TrainingSession : EntityBase
    {
        private List<Shot> _shots = new List<Shot>();
        private string _location = string.Empty;
        private string _notes = string.Empty;

        /// <summary>Идентификатор игрока, которому принадлежит тренировка.</summary>
        public Guid PlayerId { get; set; }

        /// <summary>Дата тренировки.</summary>
        public DateTime Date { get; set; } = DateTime.Today;

        /// <summary>Место тренировки (зал, площадка).</summary>
        public string Location
        {
            get => _location;
            set => _location = value?.Trim() ?? string.Empty;
        }

        /// <summary>Заметки к тренировке.</summary>
        public string Notes
        {
            get => _notes;
            set => _notes = value?.Trim() ?? string.Empty;
        }

        /// <summary>
        /// Список бросков только для чтения.
        /// IReadOnlyList не позволяет вызвать Add/Remove снаружи класса.
        /// </summary>
        [JsonIgnore]
        public IReadOnlyList<Shot> Shots => _shots;

        /// <summary>Количество бросков.</summary>
        [JsonIgnore]
        public int Attempts => _shots.Count;

        /// <summary>Количество попаданий.</summary>
        [JsonIgnore]
        public int Made => _shots.Count(shot => shot.IsMade);

        /// <summary>Процент попаданий.</summary>
        [JsonIgnore]
        public double Percentage => ShotStatistics.Percentage(_shots);

        /// <summary>Сумма набранных очков.</summary>
        [JsonIgnore]
        public int Points => _shots.Sum(shot => shot.GetScoredPoints());

        /// <summary>
        /// Закрытое свойство только для сохранения в JSON и загрузки из него.
        /// Атрибут JsonInclude разрешает сериализатору работать с private-свойством.
        /// </summary>
        [JsonInclude]
        [JsonPropertyName("Shots")]
        private List<Shot> ShotsData
        {
            get => _shots;
            set => _shots = value ?? new List<Shot>();
        }

        /// <summary>
        /// Добавляет бросок в тренировку.
        /// </summary>
        /// <param name="shot">Бросок.</param>
        public void AddShot(Shot shot)
        {
            if (shot == null)
            {
                throw new ArgumentNullException(nameof(shot));
            }

            _shots.Add(shot);
        }

        /// <summary>
        /// Удаляет указанный бросок.
        /// </summary>
        /// <returns>true, если бросок был найден и удалён.</returns>
        public bool RemoveShot(Shot shot)
        {
            return _shots.Remove(shot);
        }

        /// <summary>
        /// Удаляет последний добавленный бросок (кнопка «Отменить»).
        /// </summary>
        /// <returns>Удалённый бросок или null, если бросков нет.</returns>
        public Shot RemoveLastShot()
        {
            if (_shots.Count == 0)
            {
                return null;
            }

            Shot last = _shots[_shots.Count - 1];
            _shots.RemoveAt(_shots.Count - 1);
            return last;
        }

        /// <summary>
        /// Переопределённая проверка данных тренировки.
        /// </summary>
        public override void Validate()
        {
            base.Validate();

            if (PlayerId == Guid.Empty)
            {
                throw new ArgumentException("Тренировка не привязана к игроку.");
            }

            if (Date.Date > DateTime.Today)
            {
                throw new ArgumentException("Дата тренировки не может быть в будущем.");
            }

            if (string.IsNullOrWhiteSpace(Location))
            {
                throw new ArgumentException("Укажите место тренировки.");
            }
        }

        /// <summary>
        /// Строка вида «05.12.2026 — Зал университета».
        /// </summary>
        public override string ToString()
        {
            return $"{Date:dd.MM.yyyy} — {Location}";
        }
    }
}
