using Avalonia.Controls;
using Avalonia.Interactivity;
using System;
using System.Threading.Tasks;

namespace CurrencyApp
{
    public partial class MainWindow : Window
    {
        private CurrencyServer? _server;
        private CurrencyClient? _client;
        private bool _isConnected = false;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Log(string msg)
        {
            Dispatcher.Post(() => TxtLog.Text += msg + "\n");
        }

        // сервачок
        private async void BtnStartServer_Click(object? sender, RoutedEventArgs e)
        {
            if (!int.TryParse(TxtServerPort.Text, out int port)) { Log("Неверный порт"); return; }

            _server = new CurrencyServer
            {
                MaxRequestsPerClient = int.TryParse(TxtMaxRequests.Text, out int r) ? r : 5,
                MaxClients = int.TryParse(TxtMaxClients.Text, out int c) ? c : 3,
                BanMinutes = int.TryParse(TxtBanMinutes.Text, out int b) ? b : 1
            };
            _server.OnLog += Log;

            BtnStartServer.IsEnabled = false;
            BtnStopServer.IsEnabled = true;

            _ = _server.StartAsync(port);
        }

        private void BtnStopServer_Click(object? sender, RoutedEventArgs e)
        {
            _server?.Stop();
            BtnStartServer.IsEnabled = true;
            BtnStopServer.IsEnabled = false;
        }

        // добавление пользователя
        private void BtnAddUser_Click(object? sender, RoutedEventArgs e)
        {
            string login = TxtNewLogin.Text?.Trim() ?? "";
            string pass = TxtNewPassword.Text?.Trim() ?? "";
            
            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(pass))
            {
                Log("Введите логин и пароль.");
                return;
            }

            if (_server != null)
            {
                _server.Users[login] = pass;
                Log($"Добавлен пользователь: {login}");
                TxtNewLogin.Text = "";
                TxtNewPassword.Text = "";
            }
        }

        // клиент
        private async void BtnConnect_Click(object? sender, RoutedEventArgs e)
        {
            string ip = TxtClientIp.Text ?? "127.0.0.1";
            string login = TxtLogin.Text ?? "admin";
            string pass = TxtPassword.Text ?? "123";
            
            if (!int.TryParse(TxtServerPort.Text, out int port))
            {
                Log("Ошибка: укажите порт.");
                return;
            }

            BtnConnect.IsEnabled = false;
            _client = new CurrencyClient();
            string result = await _client.ConnectAsync(ip, port, login, pass);

            if (result == "OK")
            {
                _isConnected = true;
                Log("[Клиент] Успешно подключено к серверу.");
                BtnGetRate.IsEnabled = true;
            }
            else
            {
                Log($"[Клиент] Ошибка подключения: {result}");
                BtnConnect.IsEnabled = true;
                _client = null;
            }
        }

        private async void BtnGetRate_Click(object? sender, RoutedEventArgs e)
        {
            if (_client == null || !_isConnected) return;

            string fromCurrency = (CmbFrom.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "USD";
            string toCurrency = (CmbTo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "EUR";
            string req = $"{fromCurrency} {toCurrency}";

            TxtCurrentRate.Text = "Загрузка...";
            BtnGetRate.IsEnabled = false;

            string result = await _client.SendRequestAsync(req);
            
            TxtCurrentRate.Text = result;
            Log($"[Клиент] {req} -> {result}");

            // Если сервер закрыл соединение (например, из-за лимита)
            if (result.StartsWith("Достигнут лимит") || result.StartsWith("ОШИБКА") || result.StartsWith("Вы забанены"))
            {
                _isConnected = false;
                BtnGetRate.IsEnabled = false;
                BtnConnect.IsEnabled = true;
                _client.Disconnect();
                _client = null;
                Log("[Клиент] Соединение разорвано сервером.");
            }
            else
            {
                BtnGetRate.IsEnabled = true;
            }
        }
    }
}