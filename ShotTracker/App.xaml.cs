using System;
using System.IO;
using System.Windows;
using System.Windows.Threading;
using ShotTracker.Exceptions;
using ShotTracker.Services;
using ShotTracker.Views;

namespace ShotTracker
{
    /// <summary>
    /// Класс приложения. Отвечает за запуск: загружает данные
    /// и открывает главное окно.
    /// </summary>
    public partial class App : Application
    {
        /// <summary>
        /// Вызывается при запуске приложения.
        /// </summary>
        private void Application_Startup(object sender, StartupEventArgs e)
        {
            DataService data;
            try
            {
                // Данные лежат в папке Data рядом с .exe файлом.
                string dataFolder = Path.Combine(AppContext.BaseDirectory, "Data");
                data = new DataService(dataFolder);
            }
            catch (DataStorageException ex)
            {
                MessageBox.Show(
                    ex.Message + "\n\nИсправьте или удалите файл и перезапустите приложение.",
                    "Ошибка загрузки данных",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                Shutdown();
                return;
            }

            // При первом запуске предлагаем добавить демонстрационные данные.
            if (data.Players.GetAll().Count == 0)
            {
                MessageBoxResult answer = MessageBox.Show(
                    "Данных пока нет. Добавить демонстрационных игроков и тренировки?",
                    "ShotTracker",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (answer == MessageBoxResult.Yes)
                {
                    DemoDataGenerator.Fill(data);
                }
            }

            var mainWindow = new MainWindow(data);
            mainWindow.Show();
        }

        /// <summary>
        /// Последний рубеж обработки ошибок: если где-то возникло
        /// непойманное исключение, показываем сообщение вместо падения программы.
        /// </summary>
        private void Application_DispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            MessageBox.Show(
                "Произошла непредвиденная ошибка:\n" + e.Exception.Message,
                "Ошибка",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            e.Handled = true;
        }
    }
}
