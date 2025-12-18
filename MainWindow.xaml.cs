using Microsoft.Win32;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading;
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
using Измеритель_уровня_шума;

namespace NoiseLevelApp
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private ObservableCollection<Measurement> measurements;
        private Random random;
        private ArduinoConnector arduinoConnector;
        private bool isArduinoConnected = false;
        private double currentArduinoValue = 0; // Хранит текущее значение от Arduino

        public MainWindow()
        {
            InitializeComponent();
            measurements = new ObservableCollection<Measurement>();
            HistoryListView.ItemsSource = measurements;
            random = new Random();

            // Инициализация Arduino Connector
            arduinoConnector = new ArduinoConnector();
            arduinoConnector.OnDataReceived += Arduino_OnDataReceived;

            // Инициализация начальных значений
            UpdateAverageValue();
        }

        private void Arduino_OnDataReceived(double noiseLevel)
        {
            // Вызывается при получении данных от Arduino
            Dispatcher.Invoke(() =>
            {
                // Сохраняем текущее значение от Arduino
                currentArduinoValue = noiseLevel;

                // Обновляем отображение в реальном времени
                UpdateDisplayInRealTime(noiseLevel);
            });
        }

        private void UpdateDisplayInRealTime(double noiseLevel)
        {
            // Обновляем отображение значения в реальном времени
            NoiseLevelText.Text = $"{noiseLevel:0.0} дБ";

            // Обновляем статус в реальном времени
            if (noiseLevel < 40)
            {
                StatusText.Text = "НИЗКИЙ";
                StatusText.Foreground = Brushes.Green;
            }
            else if (noiseLevel < 60)
            {
                StatusText.Text = "НОРМА";
                StatusText.Foreground = Brushes.Green;
            }
            else if (noiseLevel < 80)
            {
                StatusText.Text = "ВЫСОКИЙ";
                StatusText.Foreground = Brushes.Orange;
            }
            else
            {
                StatusText.Text = "ОПАСНО";
                StatusText.Foreground = Brushes.Red;
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            arduinoConnector?.Disconnect();
        }

        private void MeasureButton_Click(object sender, RoutedEventArgs e)
        {
            if (isArduinoConnected)
            {
                // Если Arduino подключен, используем текущее значение от Arduino
                AddMeasurementToHistory(currentArduinoValue);
            }
            else
            {
                MessageBox.Show("данных нет");
            }
        }

        private void AddMeasurementToHistory(double noiseLevel)
        {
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
            NoiseLevelText.Text = "00,0 дБ";
            StatusText.Text = "---";
            StatusText.Foreground = Brushes.Black;
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            NoiseLevelText.Text = "00,0 дБ";
            StatusText.Text = "---";
            StatusText.Foreground = Brushes.Black;
            measurements.Clear();
            UpdateAverageValue();
        }

        private void ConnectDevice_Click(object sender, RoutedEventArgs e)
        {
            WindowArduino windowArduino = new WindowArduino();
            windowArduino.Owner = this;
            windowArduino.WindowStartupLocation = WindowStartupLocation.CenterOwner;

            // Подписываемся на событие подключения
            windowArduino.OnConnectionComplete += (success, portName) =>
            {
                if (success && !string.IsNullOrEmpty(portName))
                {
                    // Подключаемся к Arduino через выбранный порт
                    ConnectToArduino(portName);
                }
            };

            windowArduino.ShowDialog();
        }

        private void ConnectToArduino(string portName)
        {
            try
            {
                bool connected = arduinoConnector.Connect(portName);

                if (connected)
                {
                    isArduinoConnected = true;
                    // Можно добавить индикацию подключения в UI
                }
                else
                {
                    MessageBox.Show("Не удалось подключиться к Arduino", "Ошибка",
                                  MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка подключения: {ex.Message}", "Ошибка",
                              MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void Export_Click(object sender, RoutedEventArgs e)
        {
            if (measurements.Count == 0)
            {
                MessageBox.Show("Нет данных для экспорта", "Экспорт в JSON",
                              MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Создание объекта для экспорта
            var exportData = new
            {
                ExportDate = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                Device = "Измеритель уровня шума",
                Measurements = measurements.ToList(),
                Statistics = new
                {
                    TotalMeasurements = measurements.Count,
                    Average = measurements.Average(m => double.Parse(m.Value)),
                    Max = measurements.Max(m => double.Parse(m.Value)),
                    Min = measurements.Min(m => double.Parse(m.Value))
                }
            };

            var saveFileDialog = new SaveFileDialog
            {
                Filter = "JSON файлы (*.json)|*.json|Все файлы (*.*)|*.*",
                DefaultExt = ".json",
                FileName = $"История_измерений_шумомера_{DateTime.Now:yyyyMMdd_HHmmss}"
            };

            if (saveFileDialog.ShowDialog() == true)
            {
                try
                {
                    // Настройки сериализации Newtonsoft.Json
                    var settings = new JsonSerializerSettings
                    {
                        Formatting = Formatting.Indented, // Красивый формат с отступами
                        DateFormatString = "yyyy-MM-ddTHH:mm:ss",
                        NullValueHandling = NullValueHandling.Ignore,
                        Converters = new List<JsonConverter> { new StringEnumConverter() }
                    };

                    // Сериализация в JSON
                    string json = JsonConvert.SerializeObject(exportData, settings);

                    // Сохранение в файл
                    File.WriteAllText(saveFileDialog.FileName, json);

                    MessageBox.Show($"Данные успешно экспортированы в JSON файл:\n{saveFileDialog.FileName}",
                                  "Экспорт завершен",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Information);

                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при экспорте в JSON: {ex.Message}",
                                  "Ошибка",
                                  MessageBoxButton.OK,
                                  MessageBoxImage.Error);
                }
            }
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
            BackgroundGrid.Background = new SolidColorBrush(Color.FromRgb(22, 50, 58));
            NoiseLevel.Foreground = new SolidColorBrush(Colors.White);
            NoiseLevelText.Foreground = new SolidColorBrush(Colors.White);
            History.Foreground = new SolidColorBrush(Colors.White);
            AverageValue.Foreground = new SolidColorBrush(Colors.White);
            AverageValueText.Foreground = new SolidColorBrush(Colors.White);
            BorderNoiseLevel.BorderBrush = new SolidColorBrush(Colors.White);
            BorderAverageValue.BorderBrush = new SolidColorBrush(Colors.White);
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

        public class ArduinoConnector
        {
            private SerialPort serialPort;
            private Thread readThread;
            private bool isReading = false;

            public bool IsConnected => serialPort?.IsOpen ?? false;
            public string PortName => serialPort?.PortName ?? "Не подключено";

            public event Action<double> OnDataReceived;
            public event Action<string> OnStatusChanged;

            public bool Connect(string portName)
            {
                try
                {
                    if (IsConnected)
                    {
                        Disconnect();
                    }

                    serialPort = new SerialPort(portName, 9600)
                    {
                        Parity = Parity.None,
                        DataBits = 8,
                        StopBits = StopBits.One,
                        ReadTimeout = 1000,
                        WriteTimeout = 1000
                    };

                    serialPort.Open();

                    // Запускаем поток чтения
                    isReading = true;
                    readThread = new Thread(ReadFromPort);
                    readThread.Start();

                    OnStatusChanged?.Invoke($"Подключено к {portName}");
                    Console.WriteLine($"Подключено к Arduino на порту {portName}");
                    return true;
                }
                catch (Exception ex)
                {
                    OnStatusChanged?.Invoke($"Ошибка подключения: {ex.Message}");
                    Console.WriteLine($"Ошибка подключения: {ex.Message}");
                    return false;
                }
            }

            public void Disconnect()
            {
                try
                {
                    isReading = false;

                    if (serialPort != null)
                    {
                        if (serialPort.IsOpen)
                        {
                            serialPort.Close();
                        }
                        serialPort.Dispose();
                        serialPort = null;
                    }

                    OnStatusChanged?.Invoke("Отключено от Arduino");
                    Console.WriteLine("Отключено от Arduino");
                }
                catch (Exception ex)
                {
                    OnStatusChanged?.Invoke($"Ошибка отключения: {ex.Message}");
                    Console.WriteLine($"Ошибка отключения: {ex.Message}");
                }
            }

            private void ReadFromPort()
            {
                Console.WriteLine("Поток чтения данных от Arduino запущен");

                while (isReading && serialPort != null && serialPort.IsOpen)
                {
                    try
                    {
                        if (serialPort.BytesToRead > 0)
                        {
                            string data = serialPort.ReadLine().Trim();
                            Console.WriteLine($"Получено от Arduino: {data}");
                            ProcessData(data);
                        }
                        Thread.Sleep(50);
                    }
                    catch (TimeoutException)
                    {
                        // Нет данных - это нормально
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Ошибка чтения: {ex.Message}");
                        Thread.Sleep(1000);
                    }
                }

                Console.WriteLine("Поток чтения данных от Arduino остановлен");
            }

            private void ProcessData(string data)
            {
                try
                {
                    if (data.StartsWith("DB:"))
                    {
                        string valueStr = data.Substring(3);
                        if (double.TryParse(valueStr, System.Globalization.NumberStyles.Any,
                            System.Globalization.CultureInfo.InvariantCulture, out double noiseLevel))
                        {
                            Console.WriteLine($"Распознано значение: {noiseLevel} дБ");
                            OnDataReceived?.Invoke(noiseLevel);
                        }
                        else
                        {
                            Console.WriteLine($"Не удалось распознать значение: {valueStr}");
                        }
                    }
                    else
                    {
                        Console.WriteLine($"Прочие данные от Arduino: {data}");
                    }
                }
                catch
                {
                    Console.WriteLine("Ошибка при обработке данных от Arduino");
                }
            }
        }




        public class Measurement
        {
            public string Date { get; set; }
            public string Time { get; set; }
            public string Value { get; set; }
        }

    }
}


