using ShotTracker.Exceptions;

namespace ShotTracker.Models
{
    /// <summary>
    /// «Фабрика» действий (как ShotFactory для бросков): по выбранному инструменту
    /// создаёт объект нужного класса и сразу проверяет его.
    /// Окно доски не знает, какие бывают классы действий, — это знает фабрика.
    /// </summary>
    public static class CourtActionFactory
    {
        /// <summary>
        /// Создаёт и проверяет действие.
        /// </summary>
        /// <param name="type">Вид действия (выбранный инструмент).</param>
        /// <param name="playerNumber">Номер игрока нападения.</param>
        /// <param name="from">Начало стрелки.</param>
        /// <param name="to">Конец стрелки.</param>
        /// <param name="ballHolder">Номер игрока, у которого сейчас мяч.</param>
        /// <returns>MoveAction, PassAction, ScreenAction или DribbleAction (как базовый тип CourtAction).</returns>
        /// <exception cref="InvalidActionException">Если действие нарисовать нельзя.</exception>
        public static CourtAction Create(ActionType type, int playerNumber, CourtPoint from, CourtPoint to, int ballHolder)
        {
            CourtAction action;
            switch (type)
            {
                case ActionType.Move:
                    action = new MoveAction(playerNumber, from, to);
                    break;
                case ActionType.Pass:
                    action = new PassAction(playerNumber, from, to);
                    break;
                case ActionType.Screen:
                    action = new ScreenAction(playerNumber, from, to);
                    break;
                case ActionType.Dribble:
                    action = new DribbleAction(playerNumber, from, to);
                    break;
                default:
                    throw new InvalidActionException("Неизвестный вид действия.", type);
            }

            action.Validate(ballHolder);
            return action;
        }
    }
}
