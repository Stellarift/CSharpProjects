using Avalonia.Controls;
using Avalonia.Interactivity;
using System;
using System.IO;

namespace SiteParser
{
    public partial class MainWindow : Window
    {
        private ParserService _parser = new ParserService();
        private bool _isPaused = false;

        public MainWindow()
        {
            InitializeComponent();
            _parser.OnLog += (msg) => Dispatcher.Post(() => TxtLog.Text += msg + "\n");
            _parser.OnResultFound += (url, fragment, fullHtml) => 
            {
                // Сохраняем в файл (Задание 3)
                string fileName = $"result_{DateTime.Now:yyyyMMdd_HHmmss}.txt";
                File.WriteAllText(fileName, $"URL: {url}\n\nФрагмент:\n{fragment}\n\nПолный HTML:\n{fullHtml}");
                Dispatcher.Post(() => TxtLog.Text += $"[СОХРАНЕНО] {fileName}\n");
            };
        }

        private async void BtnStart_Click(object? sender, RoutedEventArgs e)
        {
            string url = TxtUrl.Text ?? "";
            string search = TxtSearch.Text ?? "";
            if (!int.TryParse(TxtTimeout.Text, out int timeout)) timeout = 30;
            if (!int.TryParse(TxtThreads.Text, out int threads)) threads = 3;

            BtnStart.IsEnabled = false;
            BtnPause.IsEnabled = true;
            BtnStop.IsEnabled = true;
            TxtStatus.Text = "Поиск...";

            await _parser.StartAsync(url, search, threads, timeout);

            BtnStart.IsEnabled = true;
            BtnPause.IsEnabled = false;
            BtnStop.IsEnabled = false;
            TxtStatus.Text = "Завершено";
        }

        private void BtnPause_Click(object? sender, RoutedEventArgs e)
        {
            if (_isPaused)
            {
                _parser.Resume();
                BtnPause.Content = "Пауза";
            }
            else
            {
                _parser.Pause();
                BtnPause.Content = "Продолжить";
            }
            _isPaused = !_isPaused;
        }

        private void BtnStop_Click(object? sender, RoutedEventArgs e)
        {
            _parser.Stop();
            TxtStatus.Text = "Остановлено пользователем";
        }
    }
}