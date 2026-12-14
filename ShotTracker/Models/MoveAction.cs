using System.Text.Json.Serialization;

namespace ShotTracker.Models
{
    /// <summary>
    /// Движение (рывок) игрока без мяча. Сплошная линия со стрелкой.
    /// </summary>
    public class MoveAction : CourtAction
    {
        /// <summary>
        /// Создаёт движение.
        /// </summary>
        /// <param name="playerNumber">Номер игрока.</param>
        /// <param name="from">Откуда.</param>
        /// <param name="to">Куда.</param>
        [JsonConstructor]
        public MoveAction(int playerNumber, CourtPoint from, CourtPoint to)
            : base(playerNumber, from, to)
        {
        }

        /// <summary>Вид действия — движение.</summary>
        [JsonIgnore]
        public override ActionType Type => ActionType.Move;

        /// <summary>Название действия.</summary>
        [JsonIgnore]
        public override string DisplayName => "Движение";

        /// <summary>Сплошная линия со стрелкой.</summary>
        [JsonIgnore]
        public override ArrowStyle Style => new ArrowStyle(LineKind.Solid, EndKind.Arrow);
    }
}
