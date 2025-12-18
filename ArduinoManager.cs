// ArduinoManager.cs
using System;
using System.IO.Ports;
using System.Threading;
using System.Threading.Tasks;

namespace NoiseLevelApp
{
    public class ArduinoManager
    {
        private SerialPort serialPort;
        private Thread readThread;
        private CancellationTokenSource cancellationTokenSource;
        private bool isReading = false;

        public bool IsConnected => serialPort?.IsOpen ?? false;
        public string PortName => serialPort?.PortName ?? "Не подключено";

        public event Action<double> OnNoiseLevelReceived;
        public event Action<string> OnStatusMessage;
        public event Action<bool> OnConnectionChanged;

        public async Task<bool> ConnectAsync(string portName, int baudRate = 9600)
        {
            try
            {
                if (IsConnected)
                {
                    Disconnect();
                }

                OnStatusMessage?.Invoke($"Подключение к {portName}...");

                serialPort = new SerialPort(portName, baudRate)
                {
                    Parity = Parity.None,
                    DataBits = 8,
                    StopBits = StopBits.One,
                    ReadTimeout = 1000,
                    WriteTimeout = 1000
                };

                await Task.Run(() => serialPort.Open());

                // Ждем инициализации Arduino
                await Task.Delay(1000);

                // Запускаем поток чтения
                isReading = true;
                cancellationTokenSource = new CancellationTokenSource();
                readThread = new Thread(() => ReadFromPort(cancellationTokenSource.Token));
                readThread.Start();

                OnStatusMessage?.Invoke($"Подключено к {portName} ({baudRate} baud)");
                OnConnectionChanged?.Invoke(true);

                return true;
            }
            catch (Exception ex)
            {
                OnStatusMessage?.Invoke($"Ошибка подключения: {ex.Message}");
                return false;
            }
        }

        public void Disconnect()
        {
            try
            {
                isReading = false;
                cancellationTokenSource?.Cancel();

                if (serialPort != null)
                {
                    if (serialPort.IsOpen)
                    {
                        serialPort.Close();
                    }
                    serialPort.Dispose();
                    serialPort = null;
                }

                OnStatusMessage?.Invoke("Отключено от Arduino");
                OnConnectionChanged?.Invoke(false);
            }
            catch (Exception ex)
            {
                OnStatusMessage?.Invoke($"Ошибка отключения: {ex.Message}");
            }
        }

        private void ReadFromPort(CancellationToken cancellationToken)
        {
            while (isReading && !cancellationToken.IsCancellationRequested &&
                   serialPort != null && serialPort.IsOpen)
            {
                try
                {
                    if (serialPort.BytesToRead > 0)
                    {
                        string data = serialPort.ReadLine();
                        ProcessData(data);
                    }
                    Thread.Sleep(10);
                }
                catch (TimeoutException)
                {
                    // Нет данных - нормально
                }
                catch (Exception ex)
                {
                    OnStatusMessage?.Invoke($"Ошибка чтения: {ex.Message}");
                    Thread.Sleep(1000);
                }
            }
        }

        private void ProcessData(string data)
        {
            try
            {
                data = data.Trim();

                if (data.StartsWith("DB:"))
                {
                    string valueStr = data.Substring(3);
                    if (double.TryParse(valueStr, System.Globalization.NumberStyles.Any,
                        System.Globalization.CultureInfo.InvariantCulture, out double noiseLevel))
                    {
                        OnNoiseLevelReceived?.Invoke(noiseLevel);
                    }
                }
                else if (!string.IsNullOrWhiteSpace(data))
                {
                    OnStatusMessage?.Invoke($"Arduino: {data}");
                }
            }
            catch
            {
                // Игнорируем ошибки парсинга
            }
        }

        public void SendCommand(string command)
        {
            try
            {
                if (IsConnected)
                {
                    serialPort.WriteLine(command);
                }
            }
            catch (Exception ex)
            {
                OnStatusMessage?.Invoke($"Ошибка отправки команды: {ex.Message}");
            }
        }
    }
}
