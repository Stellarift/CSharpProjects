using Avalonia.Controls;
using Avalonia.Interactivity;
using System;
using System.Threading.Tasks;

namespace QuoteApp
{
    public partial class MainWindow : Window
    {
        private QuoteServer? _server;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Log(string msg)
        {
            Dispatcher.Post(() => TxtLog.Text += msg + "\n");
        }

        // сервер
        private async void BtnStartServer_Click(object? sender, RoutedEventArgs e)
        {
            if (!int.TryParse(TxtServerPort.Text, out int port)) { Log("Неверный порт"); return; }

            _server = new QuoteServer();
            _server.OnLog += Log; // Привязываем лог сервера к нашему текстовому полю

            BtnStartServer.IsEnabled = false;
            BtnStopServer.IsEnabled = true;

            // Запускаем сервер в фоне, чтобы не вешать окно
            _ = _server.StartAsync(port);
        }

        private void BtnStopServer_Click(object? sender, RoutedEventArgs e)
        {
            _server?.Stop();
            BtnStartServer.IsEnabled = true;
            BtnStopServer.IsEnabled = false;
        }

        // клиент
        private async void BtnGetQuote_Click(object? sender, RoutedEventArgs e)
        {
            string ip = TxtClientIp.Text ?? "127.0.0.1";
            string login = TxtLogin.Text ?? "admin";
            string password = TxtPassword.Text ?? "123";
            
            if (!int.TryParse(TxtServerPort.Text, out int port))
            {
                Log("Ошибка: укажите порт сервера.");
                return;
            }

            TxtCurrentQuote.Text = "Загрузка...";
            BtnGetQuote.IsEnabled = false;

            QuoteClient client = new QuoteClient();
            client.OnLog += Log;

            string result = await client.ConnectAndGetQuoteAsync(ip, port, login, password);

            if (result.StartsWith("ОШИБКА"))
            {
                TxtCurrentQuote.Text = result;
                Log($"[Клиент] Ошибка: {result}");
            }
            else
            {
                TxtCurrentQuote.Text = result;
                Log($"[Клиент] Получена цитата: {result}");
            }

            BtnGetQuote.IsEnabled = true;
        }
    }
}