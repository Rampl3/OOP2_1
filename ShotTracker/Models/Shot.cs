using System;
using System.Text.Json.Serialization;

namespace ShotTracker.Models
{
    /// <summary>
    /// Абстрактный базовый класс броска.
    /// Создать объект просто «броска» нельзя — только конкретного вида:
    /// двухочкового, трёхочкового или штрафного.
    /// Атрибуты JsonPolymorphic/JsonDerivedType нужны, чтобы при сохранении в JSON
    /// записывался тип броска, а при загрузке создавался объект нужного класса-наследника.
    /// </summary>
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
    [JsonDerivedType(typeof(TwoPointShot), "two")]
    [JsonDerivedType(typeof(ThreePointShot), "three")]
    [JsonDerivedType(typeof(FreeThrow), "free")]
    public abstract class Shot
    {
        /// <summary>
        /// Конструктор доступен только наследникам (protected).
        /// </summary>
        /// <param name="position">Точка, откуда выполнен бросок.</param>
        /// <param name="isMade">Попал ли игрок.</param>
        protected Shot(CourtPoint position, bool isMade)
        {
            Position = position;
            IsMade = isMade;
        }

        /// <summary>Точка на площадке, откуда выполнен бросок.</summary>
        public CourtPoint Position { get; }

        /// <summary>Результат броска: true — попадание, false — промах.</summary>
        public bool IsMade { get; }

        /// <summary>Время, когда бросок был отмечен.</summary>
        public DateTime CreatedAt { get; init; } = DateTime.Now;

        /// <summary>
        /// Сколько очков стоит бросок. Абстрактное свойство:
        /// каждый наследник обязан дать свою реализацию.
        /// </summary>
        [JsonIgnore]
        public abstract int Points { get; }

        /// <summary>
        /// Зона площадки, к которой относится бросок.
        /// Каждый наследник определяет зону по-своему.
        /// </summary>
        [JsonIgnore]
        public abstract CourtZone Zone { get; }

        /// <summary>
        /// Возвращает реально набранные очки: стоимость броска, если попал, иначе 0.
        /// </summary>
        public int GetScoredPoints()
        {
            return IsMade ? Points : 0;
        }

        /// <summary>
        /// Текстовое описание броска. Виртуальный метод:
        /// наследник может переопределить его (так делает FreeThrow).
        /// </summary>
        public virtual string GetDescription()
        {
            return $"{Points}-очковый, {Zone.ToRussian().ToLower()}, {Position.DistanceToBasket():F1} м";
        }

        /// <summary>
        /// Строка для отображения в списке бросков.
        /// </summary>
        public override string ToString()
        {
            string result = IsMade ? "попадание" : "промах";
            return $"{CreatedAt:HH:mm:ss}  {GetDescription()} — {result}";
        }
    }
}
