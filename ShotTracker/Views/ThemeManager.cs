using System;
using System.IO;
using System.Windows;
using ShotTracker.Exceptions;

namespace ShotTracker.Views
{
    /// <summary>
    /// Переключает тему интерфейса (дневную и ночную) и запоминает выбор в файле theme.txt.
    /// Все цвета лежат в двух словарях ресурсов — Themes/LightTheme.xaml и Themes/DarkTheme.xaml —
    /// с одинаковыми ключами. Менеджер подменяет подключённый словарь, а окна берут цвета
    /// через DynamicResource и поэтому сразу перекрашиваются.
    /// </summary>
    public static class ThemeManager
    {
        private const string SettingsFileName = "theme.txt";

        /// <summary>Тема, которая сейчас включена.</summary>
        public static AppTheme CurrentTheme { get; private set; } = AppTheme.Light;

        /// <summary>
        /// Включает тему: загружает словарь цветов темы и записывает каждый цвет
        /// в ресурсы приложения под тем же ключом. Элементы с DynamicResource
        /// замечают замену и перекрашиваются.
        /// </summary>
        /// <param name="theme">Какую тему включить.</param>
        public static void Apply(AppTheme theme)
        {
            string fileName = theme == AppTheme.Dark ? "DarkTheme.xaml" : "LightTheme.xaml";
            var colors = new ResourceDictionary
            {
                Source = new Uri($"pack://application:,,,/ShotTracker;component/Themes/{fileName}", UriKind.Absolute)
            };

            foreach (object key in colors.Keys)
            {
                Application.Current.Resources[key] = colors[key];
            }

            CurrentTheme = theme;
        }

        /// <summary>
        /// Переключает тему на противоположную.
        /// </summary>
        public static void Toggle()
        {
            Apply(CurrentTheme == AppTheme.Light ? AppTheme.Dark : AppTheme.Light);
        }

        /// <summary>
        /// Читает сохранённую тему. Если файла нет или он испорчен — дневная тема.
        /// </summary>
        /// <param name="dataFolder">Папка с данными приложения.</param>
        public static AppTheme Load(string dataFolder)
        {
            try
            {
                string path = Path.Combine(dataFolder, SettingsFileName);
                if (File.Exists(path) && Enum.TryParse(File.ReadAllText(path).Trim(), out AppTheme theme))
                {
                    return theme;
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }

            return AppTheme.Light;
        }

        /// <summary>
        /// Сохраняет текущую тему, чтобы при следующем запуске она включилась сама.
        /// </summary>
        /// <param name="dataFolder">Папка с данными приложения.</param>
        /// <exception cref="DataStorageException">Если файл не удалось записать.</exception>
        public static void Save(string dataFolder)
        {
            string path = Path.Combine(dataFolder, SettingsFileName);
            try
            {
                Directory.CreateDirectory(dataFolder);
                File.WriteAllText(path, CurrentTheme.ToString());
            }
            catch (IOException ex)
            {
                throw new DataStorageException($"Не удалось сохранить тему в файл {path}.", path, ex);
            }
            catch (UnauthorizedAccessException ex)
            {
                throw new DataStorageException($"Нет доступа к файлу {path}.", path, ex);
            }
        }
    }
}
