using System.Collections.Generic;

namespace ShotTracker.Models
{
    /// <summary>
    /// Готовые розыгрыши для тактической доски (как DemoDataGenerator для бросков).
    /// Каждый шаблон строится так же, как пользователь на доске: первый шаг — расстановка,
    /// в шаг добавляются действия, а следующий шаг получается методом CreateNextStep.
    /// Координаты в метрах: X поперёк площадки, Y от лицевой линии, кольцо в точке (7,5; 1,575).
    /// </summary>
    public static class PlayTemplates
    {
        /// <summary>
        /// Создаёт все готовые розыгрыши.
        /// </summary>
        public static List<Play> CreateAll()
        {
            return new List<Play>
            {
                CreatePickAndRoll(),
                CreatePassAndCut(),
                CreateHorns()
            };
        }

        /// <summary>
        /// Пик-н-ролл: 5 ставит заслон первому, 1 уходит в ведение, 5 ныряет к кольцу и получает пас.
        /// </summary>
        private static Play CreatePickAndRoll()
        {
            PlayStep first = PlayStep.FromPositions(
                1,
                new CourtPoint(7.5, 9.5),
                new CourtPoint(13.0, 6.25),
                new CourtPoint(2.0, 6.25),
                new CourtPoint(1.5, 1.75),
                new CourtPoint(10.0, 6.38));
            first.Note = "5 ставит заслон защитнику первого";
            AddAction(first, ActionType.Screen, 5, new CourtPoint(8.62, 8.75));

            var play = new Play("Пик-н-ролл", PlayCategory.PickAndRoll, "Заслон игроку с мячом и нырок к кольцу", first);

            PlayStep second = AddNextStep(play, "1 уходит под заслон, 5 ныряет к кольцу");
            AddAction(second, ActionType.Dribble, 1, new CourtPoint(11.0, 6.25));
            AddAction(second, ActionType.Move, 5, new CourtPoint(8.0, 3.0));
            AddAction(second, ActionType.Move, 2, new CourtPoint(13.25, 3.0));

            PlayStep third = AddNextStep(play, "Пас ныряющему");
            AddAction(third, ActionType.Pass, 1, new CourtPoint(8.0, 3.0));

            AddNextStep(play, "Бросок из-под кольца");
            return play;
        }

        /// <summary>
        /// «Отдал и открылся»: 1 отдаёт на фланг, делает рывок к кольцу и получает мяч обратно.
        /// </summary>
        private static Play CreatePassAndCut()
        {
            PlayStep first = PlayStep.FromPositions(
                1,
                new CourtPoint(7.5, 9.5),
                new CourtPoint(13.0, 6.5),
                new CourtPoint(2.0, 6.5),
                new CourtPoint(2.25, 1.75),
                new CourtPoint(3.75, 4.25));
            first.Note = "Пас на фланг";
            AddAction(first, ActionType.Pass, 1, new CourtPoint(13.0, 6.5));

            var play = new Play("Отдал и открылся", PlayCategory.Motion, "Передача на фланг и рывок к кольцу", first);

            PlayStep second = AddNextStep(play, "Разрез к кольцу");
            AddAction(second, ActionType.Move, 1, new CourtPoint(8.25, 2.75));

            PlayStep third = AddNextStep(play, "Возврат в разрез");
            AddAction(third, ActionType.Pass, 2, new CourtPoint(8.25, 2.75));

            AddNextStep(play, "Проход и бросок");
            return play;
        }

        /// <summary>
        /// Хорнс: двое высоких на углах штрафной («рога»), пас на 4, заслон без мяча для первого.
        /// </summary>
        private static Play CreateHorns()
        {
            PlayStep first = PlayStep.FromPositions(
                1,
                new CourtPoint(7.5, 10.0),
                new CourtPoint(13.62, 1.25),
                new CourtPoint(1.38, 1.25),
                new CourtPoint(5.38, 6.0),
                new CourtPoint(9.62, 6.0));
            first.Note = "Расстановка «рога», пас на 4";
            AddAction(first, ActionType.Pass, 1, new CourtPoint(5.38, 6.0));

            var play = new Play("Хорнс", PlayCategory.SetPlay, "Расстановка «рога» и заслон без мяча", first);

            PlayStep second = AddNextStep(play, "Заслон без мяча, 1 уходит на фланг");
            AddAction(second, ActionType.Screen, 5, new CourtPoint(8.75, 7.5));
            AddAction(second, ActionType.Move, 1, new CourtPoint(12.25, 4.75));

            PlayStep third = AddNextStep(play, "Пас на открытый бросок");
            AddAction(third, ActionType.Pass, 4, new CourtPoint(12.25, 4.75));

            AddNextStep(play, "Бросок со средней или трёшка");
            return play;
        }

        /// <summary>
        /// Добавляет в шаг действие игрока: стрелка начинается там, где он стоит.
        /// </summary>
        private static void AddAction(PlayStep step, ActionType type, int playerNumber, CourtPoint to)
        {
            CourtPoint from = step.FindPlayer(playerNumber, TeamSide.Offense).Value.Position;
            step.AddAction(CourtActionFactory.Create(type, playerNumber, from, to, step.BallHolder));
        }

        /// <summary>
        /// Создаёт следующий шаг из последнего (CreateNextStep) и добавляет его в конец розыгрыша.
        /// </summary>
        private static PlayStep AddNextStep(Play play, string note)
        {
            PlayStep next = play.Steps[play.Steps.Count - 1].CreateNextStep();
            next.Note = note;
            play.InsertStep(play.Steps.Count, next);
            return next;
        }
    }
}
