using System.Text.Json.Serialization;
using ShotTracker.Exceptions;

namespace ShotTracker.Models
{
    /// <summary>
    /// Ведение: игрок с мячом проходит в точку. Стрелка зигзагом.
    /// </summary>
    public class DribbleAction : CourtAction
    {
        /// <summary>
        /// Создаёт ведение.
        /// </summary>
        /// <param name="playerNumber">Номер игрока с мячом.</param>
        /// <param name="from">Откуда.</param>
        /// <param name="to">Куда.</param>
        [JsonConstructor]
        public DribbleAction(int playerNumber, CourtPoint from, CourtPoint to)
            : base(playerNumber, from, to)
        {
        }

        /// <summary>Вид действия — ведение.</summary>
        [JsonIgnore]
        public override ActionType Type => ActionType.Dribble;

        /// <summary>Название действия.</summary>
        [JsonIgnore]
        public override string DisplayName => "Ведение";

        /// <summary>Зигзаг со стрелкой.</summary>
        [JsonIgnore]
        public override ArrowStyle Style => new ArrowStyle(LineKind.Zigzag, EndKind.Arrow);

        /// <summary>При ведении игрок перемещается вместе с мячом.</summary>
        [JsonIgnore]
        public override bool MovesBall => true;

        /// <summary>
        /// Переопределённая проверка: вести мяч может только игрок с мячом.
        /// </summary>
        /// <param name="ballHolder">Номер игрока, у которого мяч.</param>
        public override void Validate(int ballHolder)
        {
            base.Validate(ballHolder);

            if (PlayerNumber != ballHolder)
            {
                throw new InvalidActionException("Вести мяч может только игрок с мячом.", Type);
            }
        }
    }
}
