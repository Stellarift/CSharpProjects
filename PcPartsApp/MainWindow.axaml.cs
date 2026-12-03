using Avalonia.Controls;
using Avalonia.Interactivity;
using System;

namespace PcPartsApp
{
    public partial class MainWindow : Window
    {
        private PcPartsServer? _server;
        private PcPartsClient _client = new();

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Log(string msg)
        {
            Dispatcher.Post(() => TxtLog.Text += msg + "\n");
        }

        // --- СЕРВЕР ---
        private async void BtnStartServer_Click(object? sender, RoutedEventArgs e)
        {
            if (!int.TryParse(TxtServerPort.Text, out int port)) { Log("Неверный порт."); return; }

            _server = new PcPartsServer
            {
                MaxRequestsPerHour = int.TryParse(TxtMaxReq.Text, out int r) ? r : 10,
                InactivityTimeoutMinutes = int.TryParse(TxtTimeout.Text, out int t) ? t : 10,
                LogFilePath = "server_log.txt"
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

        // --- КЛИЕНТ ---
        private async void BtnRequest_Click(object? sender, RoutedEventArgs e)
        {
            string ip = TxtClientIp.Text ?? "127.0.0.1";
            if (!int.TryParse(TxtServerPort.Text, out int port))
            {
                Log("Клиент: Неверный порт сервера.");
                return;
            }

            string part = (CmbPart.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "CPU";
            
            BtnRequest.IsEnabled = false;
            TxtClientResult.Text = "Загрузка...";

            string result = await _client.SendRequestAsync(ip, port, part);

            TxtClientResult.Text = result;
            Log($"[Клиент] Запрос '{part}' -> Ответ: {result}");
            
            BtnRequest.IsEnabled = true;
        }
    }
}