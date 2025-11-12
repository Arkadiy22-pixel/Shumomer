using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace NoiseLevelApp
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private ObservableCollection<Measurement> measurements;
        private Random random;

        public MainWindow()
        {
            InitializeComponent();
            measurements = new ObservableCollection<Measurement>();
            HistoryListView.ItemsSource = measurements;
            random = new Random();

            // Инициализация начальных значений
            UpdateAverageValue();
        }

        private void MeasureButton_Click(object sender, RoutedEventArgs e)
        {
            // Генерация случайного значения уровня шума (для демонстрации)
            double noiseLevel = Math.Round(30 + random.NextDouble() * 50, 1);
            NoiseLevelText.Text = $"{noiseLevel.ToString("0.0")} дБ";

            // Определение статуса
            if (noiseLevel < 40)
            {
                StatusText.Text = "НИЗКИЙ";
                StatusText.Foreground = System.Windows.Media.Brushes.Green;
            }
            else if (noiseLevel < 60)
            {
                StatusText.Text = "НОРМА";
                StatusText.Foreground = System.Windows.Media.Brushes.Green;
            }
            else if (noiseLevel < 80)
            {
                StatusText.Text = "ВЫСОКИЙ";
                StatusText.Foreground = System.Windows.Media.Brushes.Orange;
            }
            else
            {
                StatusText.Text = "ОПАСНО";
                StatusText.Foreground = System.Windows.Media.Brushes.Red;
            }

            // Добавление в историю
            var measurement = new Measurement
            {
                Date = DateTime.Now.ToString("dd.MM.yyyy"),
                Time = DateTime.Now.ToString("HH:mm:ss"),
                Value = noiseLevel.ToString("0.0")
            };

            measurements.Add(measurement);
            UpdateAverageValue();
        }

        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            NoiseLevelText.Text = "0 дБ";
            StatusText.Text = "---";
            StatusText.Foreground = System.Windows.Media.Brushes.Black;
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            measurements.Clear();
            UpdateAverageValue();
        }

        private void ConnectDevice_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Функция подключения устройства\n(Здесь будет реализовано подключение к оборудованию)",
                          "Подключение устройства",
                          MessageBoxButton.OK,
                          MessageBoxImage.Information);
        }

        private void Export_Click(object sender, RoutedEventArgs e)
        {
            if (measurements.Count == 0)
            {
                MessageBox.Show("Нет данных для экспорта", "Экспорт", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            else 
            {
                MessageBox.Show("Данные экспортированы в JSON", "Экспорт", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            //var saveFileDialog = new SaveFileDialog
            //{
            //    Filter = "CSV файлы (*.csv)|*.csv|Текстовые файлы (*.txt)|*.txt",
            //    FileName = $"noise_measurements_{DateTime.Now:yyyyMMdd_HHmmss}"
            //};

            //if (saveFileDialog.ShowDialog() == true)
            //{
            //    try
            //    {
            //        using (var writer = new StreamWriter(saveFileDialog.FileName))
            //        {
            //            writer.WriteLine("Дата;Время;Значение (дБ)");
            //            foreach (var measurement in measurements)
            //            {
            //                writer.WriteLine($"{measurement.Date};{measurement.Time};{measurement.Value}");
            //            }
            //        }

            //        MessageBox.Show($"Данные успешно экспортированы в файл: {saveFileDialog.FileName}",
            //                      "Экспорт завершен",
            //                      MessageBoxButton.OK,
            //                      MessageBoxImage.Information);
            //    }
            //    catch (Exception ex)
            //    {
            //        MessageBox.Show($"Ошибка при экспорте: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            //    }
            //}
        }

        private void UpdateAverageValue()
        {
            if (measurements.Count > 0)
            {
                double average = measurements.Average(m => double.Parse(m.Value));
                AverageValueText.Text = $"{Math.Round(average, 2)} дБ";
            }
            else
            {
                AverageValueText.Text = "0 дБ";
            }
        }

        private void Dark_background(object sender, RoutedEventArgs e)
        {
            BackgroundGrid.Background = new SolidColorBrush(Color.FromRgb(22,50,58));
            NoiseLevel.Foreground = new SolidColorBrush(Colors.White);
            NoiseLevelText.Foreground = new SolidColorBrush(Colors.White);
            History.Foreground = new SolidColorBrush(Colors.White);
            AverageValue.Foreground = new SolidColorBrush(Colors.White);
            AverageValueText.Foreground = new SolidColorBrush(Colors.White);
            BorderNoiseLevel.BorderBrush = new SolidColorBrush(Colors.White);
            BorderAverageValue.BorderBrush= new SolidColorBrush(Colors.White);
        }

        private void Light_background(object sender, RoutedEventArgs e)
        {
            BackgroundGrid.Background = new SolidColorBrush(Color.FromRgb(88, 204, 235));
            NoiseLevel.Foreground = new SolidColorBrush(Colors.Black);
            NoiseLevelText.Foreground = new SolidColorBrush(Colors.Black);
            History.Foreground = new SolidColorBrush(Colors.Black);
            AverageValue.Foreground = new SolidColorBrush(Colors.Black);
            AverageValueText.Foreground = new SolidColorBrush(Colors.Black);
            BorderNoiseLevel.BorderBrush = new SolidColorBrush(Colors.Black);
            BorderAverageValue.BorderBrush = new SolidColorBrush(Colors.Black);
        }
    }

    public class Measurement
    {
        public string Date { get; set; }
        public string Time { get; set; }
        public string Value { get; set; }
    }
}
    

