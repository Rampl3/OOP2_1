using System;
using System.Linq;
using System.Windows;
using ShotTracker.Models;

namespace ShotTracker.Views
{
    /// <summary>
    /// Диалоговое окно добавления и редактирования игрока.
    /// Если передан существующий игрок — окно работает в режиме редактирования.
    /// </summary>
    public partial class PlayerEditWindow : Window
    {
        private readonly Player _existing;

        /// <summary>
        /// Создаёт окно.
        /// </summary>
        /// <param name="existing">Игрок для редактирования или null для нового игрока.</param>
        public PlayerEditWindow(Player existing)
        {
            InitializeComponent();
            _existing = existing;

            // Заполняем выпадающий список позиций: значение из enum + русское название.
            PositionBox.ItemsSource = Enum.GetValues(typeof(PlayerPosition))
                .Cast<PlayerPosition>()
                .Select(position => new { Value = position, Text = position.ToRussian() })
                .ToList();

            if (existing != null)
            {
                HeaderText.Text = "Редактирование игрока";
                NameBox.Text = existing.Name;
                NumberBox.Text = existing.Number.ToString();
                PositionBox.SelectedValue = existing.Position;
                HeightBox.Text = existing.HeightCm.ToString();
                WeightBox.Text = existing.WeightKg.ToString();
            }
            else
            {
                PositionBox.SelectedValue = PlayerPosition.PointGuard;
                HeightBox.Text = "185";
                WeightBox.Text = "80";
            }

            NameBox.Focus();
        }

        /// <summary>
        /// Результат: новый или изменённый игрок. Доступен после закрытия окна с DialogResult = true.
        /// </summary>
        public Player Result { get; private set; }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(NumberBox.Text, out int number))
            {
                ShowError("Номер должен быть целым числом.");
                return;
            }

            if (!int.TryParse(HeightBox.Text, out int height))
            {
                ShowError("Рост должен быть целым числом (в сантиметрах).");
                return;
            }

            if (!int.TryParse(WeightBox.Text, out int weight))
            {
                ShowError("Вес должен быть целым числом (в килограммах).");
                return;
            }

            if (PositionBox.SelectedValue == null)
            {
                ShowError("Выберите позицию.");
                return;
            }

            try
            {
                // Конструктор Player проверяет все значения и бросает ArgumentException,
                // если что-то не так. Существующий игрок меняется только после успешной проверки.
                var edited = new Player(NameBox.Text, number, (PlayerPosition)PositionBox.SelectedValue, height, weight);

                if (_existing != null)
                {
                    _existing.CopyFrom(edited);
                    Result = _existing;
                }
                else
                {
                    Result = edited;
                }

                DialogResult = true;
            }
            catch (ArgumentException ex)
            {
                ShowError(ex.Message);
            }
        }

        private static void ShowError(string message)
        {
            MessageBox.Show(message, "Проверьте данные", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
