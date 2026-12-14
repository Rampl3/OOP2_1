using System.Text.Json.Serialization;
using ShotTracker.Exceptions;

namespace ShotTracker.Models
{
    /// <summary>
    /// Передача: мяч летит от игрока в точку, игрок остаётся на месте. Пунктирная стрелка.
    /// </summary>
    public class PassAction : CourtAction
    {
        /// <summary>
        /// Создаёт передачу.
        /// </summary>
        /// <param name="playerNumber">Номер игрока, который отдаёт пас.</param>
        /// <param name="from">Откуда.</param>
        /// <param name="to">Куда летит мяч.</param>
        [JsonConstructor]
        public PassAction(int playerNumber, CourtPoint from, CourtPoint to)
            : base(playerNumber, from, to)
        {
        }

        /// <summary>Вид действия — передача.</summary>
        [JsonIgnore]
        public override ActionType Type => ActionType.Pass;

        /// <summary>Название действия.</summary>
        [JsonIgnore]
        public override string DisplayName => "Передача";

        /// <summary>Пунктирная линия со стрелкой.</summary>
        [JsonIgnore]
        public override ArrowStyle Style => new ArrowStyle(LineKind.Dashed, EndKind.Arrow);

        /// <summary>При передаче игрок остаётся на месте.</summary>
        [JsonIgnore]
        public override bool MovesPlayer => false;

        /// <summary>При передаче мяч переходит к другому игроку.</summary>
        [JsonIgnore]
        public override bool MovesBall => true;

        /// <summary>
        /// Переопределённая проверка: сначала общие проверки, затем — пас делает только игрок с мячом.
        /// </summary>
        /// <param name="ballHolder">Номер игрока, у которого мяч.</param>
        public override void Validate(int ballHolder)
        {
            base.Validate(ballHolder);

            if (PlayerNumber != ballHolder)
            {
                throw new InvalidActionException("Передачу делает только игрок с мячом.", Type);
            }
        }
    }
}
