using Avalonia.Controls;
using Avalonia.Interactivity;
using System;

namespace UdpLab
{
    public partial class MainWindow : Window
    {
        private UdpManager _udp = new();

        public MainWindow()
        {
            InitializeComponent();
            _udp.OnLog += (msg) => Dispatcher.Post(() => TxtLog.Text += msg + "\n");
        }

        private bool ParseSettings(out string ip, out int port)
        {
            ip = TxtIp.Text ?? "127.0.0.1";
            if (!int.TryParse(TxtPort.Text, out port))
            {
                Log("Ошибка: неверный порт.");
                return false;
            }
            return true;
        }

        private void Log(string msg) => TxtLog.Text += msg + "\n";

        // UNICAST
        private async void BtnSendUnicast_Click(object? sender, RoutedEventArgs e)
        {
            if (!ParseSettings(out string ip, out int port)) return;
            await _udp.SendUnicastAsync(ip, port, TxtMessage.Text ?? "Test");
        }

        private async void BtnListenUnicast_Click(object? sender, RoutedEventArgs e)
        {
            if (!ParseSettings(out _, out int port)) return;
            // Запускаем в фоне, чтобы не вешать окно
            _ = _udp.StartUnicastReceiverAsync(port); 
        }

        // BROADCAST
        private async void BtnSendBroadcast_Click(object? sender, RoutedEventArgs e)
        {
            if (!ParseSettings(out _, out int port)) return;
            await _udp.SendBroadcastAsync(port, TxtMessage.Text ?? "Test");
        }

        private async void BtnListenBroadcast_Click(object? sender, RoutedEventArgs e)
        {
            if (!ParseSettings(out _, out int port)) return;
            _ = _udp.StartBroadcastReceiverAsync(port);
        }

        // MULTICAST
        private async void BtnSendMulticast_Click(object? sender, RoutedEventArgs e)
        {
            string groupIp = TxtMulticastGroup.Text ?? "239.0.0.222";
            if (!ParseSettings(out _, out int port)) return;
            await _udp.SendMulticastAsync(groupIp, port, TxtMessage.Text ?? "Test");
        }

        private async void BtnListenMulticast_Click(object? sender, RoutedEventArgs e)
        {
            string groupIp = TxtMulticastGroup.Text ?? "239.0.0.222";
            if (!ParseSettings(out _, out int port)) return;
            _ = _udp.StartMulticastReceiverAsync(groupIp, port);
        }
    }
}