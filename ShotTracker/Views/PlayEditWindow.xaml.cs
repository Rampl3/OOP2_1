using System;
using System.Linq;
using System.Windows;
using ShotTracker.Models;

namespace ShotTracker.Views
{
    /// <summary>
    /// Диалог добавления и редактирования розыгрыша (название, вид, описание).
    /// Устроен как PlayerEditWindow: сначала создаётся временный объект и проверяется,
    /// и только потом данные переносятся в существующий розыгрыш.
    /// </summary>
    public partial class PlayEditWindow : Window
    {
        private readonly Play _existing;

        /// <summary>
        /// Создаёт окно.
        /// </summary>
        /// <param name="existing">Розыгрыш для редактирования или null для нового.</param>
        public PlayEditWindow(Play existing)
        {
            InitializeComponent();
            _existing = existing;

            CategoryBox.ItemsSource = Enum.GetValues(typeof(PlayCategory))
                .Cast<PlayCategory>()
                .Select(category => new { Value = category, Text = category.ToRussian() })
                .ToList();

            if (existing != null)
            {
                HeaderText.Text = "Изменение розыгрыша";
                NameBox.Text = existing.Name;
                CategoryBox.SelectedValue = existing.Category;
                DescriptionBox.Text = existing.Description;
            }
            else
            {
                CategoryBox.SelectedValue = PlayCategory.SetPlay;
            }

            NameBox.Focus();
        }

        /// <summary>
        /// Результат: новый или изменённый розыгрыш. Доступен после закрытия окна с DialogResult = true.
        /// </summary>
        public Play Result { get; private set; }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (CategoryBox.SelectedValue == null)
            {
                ShowError("Выберите вид розыгрыша.");
                return;
            }

            try
            {
                var edited = new Play(NameBox.Text, (PlayCategory)CategoryBox.SelectedValue, DescriptionBox.Text);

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
