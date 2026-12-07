using System.Text.Json.Serialization;

namespace ShotTracker.Models
{
    /// <summary>
    /// Штрафной бросок. Всегда выполняется с линии штрафного,
    /// поэтому точку передавать не нужно.
    /// </summary>
    public class FreeThrow : Shot
    {
        /// <summary>
        /// Создаёт штрафной бросок. Точка — всегда линия штрафного броска.
        /// </summary>
        /// <param name="isMade">Попал ли игрок.</param>
        [JsonConstructor]
        public FreeThrow(bool isMade)
            : base(CourtGeometry.FreeThrowSpot, isMade)
        {
        }

        /// <summary>Штрафной стоит 1 очко.</summary>
        [JsonIgnore]
        public override int Points => 1;

        /// <summary>Зона всегда одна — штрафные.</summary>
        [JsonIgnore]
        public override CourtZone Zone => CourtZone.FreeThrow;

        /// <summary>
        /// Переопределённое описание: расстояние у штрафного всегда одно и то же,
        /// поэтому выводим просто «Штрафной бросок».
        /// </summary>
        public override string GetDescription()
        {
            return "Штрафной бросок";
        }
    }
}
