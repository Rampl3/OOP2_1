using System.Text.Json.Serialization;

namespace ShotTracker.Models
{
    /// <summary>
    /// Заслон: игрок выходит в точку и закрывает путь защитнику.
    /// Сплошная линия, на конце — перпендикулярная черта «⊥».
    /// </summary>
    public class ScreenAction : CourtAction
    {
        /// <summary>
        /// Создаёт заслон.
        /// </summary>
        /// <param name="playerNumber">Номер игрока, который ставит заслон.</param>
        /// <param name="from">Откуда.</param>
        /// <param name="to">Где ставится заслон.</param>
        [JsonConstructor]
        public ScreenAction(int playerNumber, CourtPoint from, CourtPoint to)
            : base(playerNumber, from, to)
        {
        }

        /// <summary>Вид действия — заслон.</summary>
        [JsonIgnore]
        public override ActionType Type => ActionType.Screen;

        /// <summary>Название действия.</summary>
        [JsonIgnore]
        public override string DisplayName => "Заслон";

        /// <summary>Сплошная линия с чертой на конце.</summary>
        [JsonIgnore]
        public override ArrowStyle Style => new ArrowStyle(LineKind.Solid, EndKind.Bar);
    }
}
