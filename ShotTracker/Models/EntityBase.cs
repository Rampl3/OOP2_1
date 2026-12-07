using System;
using System.Text.Json.Serialization;

namespace ShotTracker.Models
{
    /// <summary>
    /// Базовый абстрактный класс для всех сущностей, которые хранятся в репозитории
    /// (игроки и тренировки). Даёт каждой сущности уникальный идентификатор
    /// и общий метод проверки данных.
    /// </summary>
    public abstract class EntityBase
    {
        /// <summary>
        /// Уникальный идентификатор сущности. Создаётся автоматически.
        /// Изменить его снаружи нельзя (private set), но сериализатор JSON
        /// может его заполнить благодаря атрибуту JsonInclude.
        /// </summary>
        [JsonInclude]
        public Guid Id { get; private set; } = Guid.NewGuid();

        /// <summary>
        /// Проверяет корректность данных сущности.
        /// Наследники переопределяют метод (override) и добавляют свои проверки.
        /// </summary>
        /// <exception cref="ArgumentException">Если данные некорректны.</exception>
        public virtual void Validate()
        {
            if (Id == Guid.Empty)
            {
                throw new ArgumentException("У объекта не задан идентификатор.");
            }
        }
    }
}
