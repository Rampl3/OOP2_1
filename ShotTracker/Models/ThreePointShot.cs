using System.Text.Json.Serialization;

namespace ShotTracker.Models
{
    /// <summary>
    /// Трёхочковый бросок — бросок с игры из-за трёхочковой линии.
    /// </summary>
    public class ThreePointShot : Shot
    {
        /// <summary>
        /// Создаёт трёхочковый бросок.
        /// </summary>
        /// <param name="position">Точка броска.</param>
        /// <param name="isMade">Попал ли игрок.</param>
        [JsonConstructor]
        public ThreePointShot(CourtPoint position, bool isMade)
            : base(position, isMade)
        {
        }

        /// <summary>Трёхочковый бросок стоит 3 очка.</summary>
        [JsonIgnore]
        public override int Points => 3;

        /// <summary>Зона трёхочкового: угол, фланг, центр или дальний бросок.</summary>
        [JsonIgnore]
        public override CourtZone Zone => CourtGeometry.GetThreePointZone(Position);
    }
}
