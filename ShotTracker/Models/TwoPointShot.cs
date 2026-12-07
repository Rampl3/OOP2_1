using System.Text.Json.Serialization;

namespace ShotTracker.Models
{
    /// <summary>
    /// Двухочковый бросок — любой бросок с игры из-под трёхочковой линии.
    /// </summary>
    public class TwoPointShot : Shot
    {
        /// <summary>
        /// Создаёт двухочковый бросок. Вызывает конструктор базового класса через base(...).
        /// </summary>
        /// <param name="position">Точка броска.</param>
        /// <param name="isMade">Попал ли игрок.</param>
        [JsonConstructor]
        public TwoPointShot(CourtPoint position, bool isMade)
            : base(position, isMade)
        {
        }

        /// <summary>Двухочковый бросок стоит 2 очка.</summary>
        [JsonIgnore]
        public override int Points => 2;

        /// <summary>Зона двухочкового: под кольцом или одна из зон средней дистанции.</summary>
        [JsonIgnore]
        public override CourtZone Zone => CourtGeometry.GetTwoPointZone(Position);
    }
}
