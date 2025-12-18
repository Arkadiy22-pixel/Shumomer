using System;
using System.IO.Ports;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace Измеритель_уровня_шума
{
    public partial class WindowArduino : Window
    {
        private SerialPort testPort;
        private bool isConnected = false;

        public bool ConnectionSuccessful { get; private set; }
        public string SelectedPort { get; private set; }

        public event Action<bool, string> OnConnectionComplete;

        public WindowArduino()
        {
            InitializeComponent();

            // Загрузка доступных портов
            RefreshPortsList();

            // Настройка начального состояния
            UpdateConnectionStatus(false);
        }

        private void RefreshPortsList()
        {
            Dispatcher.Invoke(() =>
            {
                PortsComboBox.Items.Clear();
                string[] ports = SerialPort.GetPortNames();

                if (ports.Length > 0)
                {
                    foreach (string port in ports)
                    {
                        PortsComboBox.Items.Add(port);
                    }
                    PortsComboBox.SelectedIndex = 0;
                    PortStatusText.Text = $"Найдено {ports.Length} порт(ов)";
                    ConnectButton.IsEnabled = true;
                }
                else
                {
                    PortsComboBox.Items.Add("Порты не найдены");
                    PortsComboBox.SelectedIndex = 0;
                    PortStatusText.Text = "COM-порты не обнаружены";
                    ConnectButton.IsEnabled = false;
                }
            });
        }

        private void RefreshPortsButton_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show("Обновление списка портов...");
            RefreshPortsList();
            MessageBox.Show("Список портов обновлен");
        }

        private async void TestConnectionButton_Click(object sender, RoutedEventArgs e)
        {
            if (PortsComboBox.SelectedItem == null ||
                PortsComboBox.SelectedItem.ToString() == "Порты не найдены")
            {
                MessageBox.Show("Выберите COM-порт для тестирования", "Ошибка",
                              MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string portName = PortsComboBox.SelectedItem.ToString();

            MessageBox.Show($"Тестирование подключения к {portName}...");

            if (await TestArduinoConnection(portName))
            {
                MessageBox.Show("✓ Arduino обнаружен и отвечает");
                PortStatusText.Text = "Arduino готов к подключению";
                PortStatusText.Foreground = Brushes.Green;
                ConnectButton.IsEnabled = true;
            }
            else
            {
                MessageBox.Show("✗ Не удалось подключиться к Arduino");
                PortStatusText.Text = "Arduino не отвечает";
                PortStatusText.Foreground = Brushes.Red;
                ConnectButton.IsEnabled = false;
            }
        }

        private async Task<bool> TestArduinoConnection(string portName)
        {
            try
            {
                using (testPort = new SerialPort(portName, 9600))
                {
                    testPort.ReadTimeout = 1500;
                    testPort.WriteTimeout = 1500;

                    testPort.Open();

                    // Очищаем буфер
                    testPort.DiscardInBuffer();
                    testPort.DiscardOutBuffer();

                    // Ждем инициализации
                    await Task.Delay(1000);

                    // Читаем данные, которые Arduino отправляет автоматически
                    await Task.Delay(500);

                    if (testPort.BytesToRead > 0)
                    {
                        string response = testPort.ReadLine().Trim();

                        // Проверяем, что данные в правильном формате
                        if (response.StartsWith("DB:"))
                        {
                            Console.WriteLine($"Тест: получены данные {response}");
                            return true;
                        }
                    }

                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка тестирования: {ex.Message}");
                return false;
            }
        }

        private void ConnectButton_Click(object sender, RoutedEventArgs e)
        {
            if (PortsComboBox.SelectedItem == null ||
        PortsComboBox.SelectedItem.ToString() == "Порты не найдены")
            {
                MessageBox.Show("Выберите COM-порт для подключения", "Ошибка",
                              MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SelectedPort = PortsComboBox.SelectedItem.ToString();

            // Сообщаем главному окну о выбранном порте
            ConnectionSuccessful = true;

            // Обновляем статус
            UpdateConnectionStatus(true);

            // Сообщаем о завершении подключения
            OnConnectionComplete?.Invoke(true, SelectedPort);

            // Устанавливаем DialogResult и ЗАКРЫВАЕМ окно
            this.DialogResult = true;
            this.Close(); // ДОБАВЬТЕ ЭТУ СТРОЧКУ!
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            // Сообщаем, что подключение не выполнено
            OnConnectionComplete?.Invoke(false, null);
            this.DialogResult = false;
            this.Close();
        }

        private void UpdateConnectionStatus(bool isConnected)
        {
            this.isConnected = isConnected;

            if (isConnected)
            {
                ConnectionStatusLed.Fill = Brushes.Green;
                PortStatusText.Text = $"Подключено: {SelectedPort}";
                ConnectButton.Content = "ПОДКЛЮЧЕНО";
                ConnectButton.Background = Brushes.Gray;
                ConnectButton.IsEnabled = false;
            }
            else
            {
                ConnectionStatusLed.Fill = Brushes.Red;
                PortStatusText.Text = "Arduino не подключен";
                PortStatusText.Foreground = Brushes.Black;
                ConnectButton.Content = "ПОДКЛЮЧИТЬ";
                ConnectButton.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4CAF50"));
                ConnectButton.IsEnabled = true;
            }
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            // Если окно закрывается кнопкой X
            if (!ConnectionSuccessful && OnConnectionComplete != null)
            {
                OnConnectionComplete?.Invoke(false, null);
            }
        }
        protected override void OnClosed(EventArgs e)
        {
            OnConnectionComplete?.Invoke(false, null);
            base.OnClosed(e);
        }
    }
}