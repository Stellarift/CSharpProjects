using System;
using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace PcPartsApp
{
    public class ClientSession
    {
        public string Ip { get; set; } = "";
        public DateTime FirstRequestTime { get; set; } = DateTime.Now;
        public DateTime LastRequestTime { get; set; } = DateTime.Now;
        public int RequestCount { get; set; } = 0;
        public bool IsBlocked { get; set; } = false;
    }

    public class PcPartsServer
    {
        private UdpClient? _server;
        private CancellationTokenSource? _cts;
        private readonly ConcurrentDictionary<string, ClientSession> _sessions = new();
        private readonly object _fileLock = new object();

        public int MaxRequestsPerHour { get; set; } = 10;
        public int InactivityTimeoutMinutes { get; set; } = 10;
        public string LogFilePath { get; set; } = "server_log.txt";

        private readonly Dictionary<string, decimal> _prices = new()
        {
            { "CPU", 35000m }, { "GPU", 80000m }, { "RAM", 8000m }, 
            { "SSD", 12000m }, { "MOTHERBOARD", 20000m }
        };

        public event Action<string>? OnLog;

        private void Log(string msg)
        {
            string logMsg = $"[{DateTime.Now:HH:mm:ss}] {msg}";
            OnLog?.Invoke(logMsg);
            
            // 5)Сохранение в файл
            lock (_fileLock)
            {
                try { File.AppendAllText(LogFilePath, logMsg + Environment.NewLine); } catch { }
            }
        }

        public async Task StartAsync(int port)
        {
            _server = new UdpClient(port);
            _cts = new CancellationTokenSource();
            Log($"UDP Сервер запущен на порту {port}. Лимит: {MaxRequestsPerHour} зап/час.");

            // Запуск таймера очистки неактивных клиентов (Задание 3)
            _ = Task.Run(CleanupTaskAsync);

            while (!_cts.Token.IsCancellationRequested)
            {
                try
                {
                    var result = await _server.ReceiveAsync(_cts.Token);
                    string request = Encoding.UTF8.GetString(result.Buffer).Trim().ToUpper();
                    string ip = result.RemoteEndPoint.Address.ToString(); 

                    _ = ProcessRequestAsync(ip, request, result.RemoteEndPoint);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex) { Log($"Ошибка сервера: {ex.Message}"); }
            }
        }

        private async Task ProcessRequestAsync(string ip, string request, IPEndPoint endPoint)
        {
            var session = _sessions.GetOrAdd(ip, _ => new ClientSession { Ip = ip });
            
            lock (session)
            {
                // Сброс лимита, если прошел час с первого запроса
                if ((DateTime.Now - session.FirstRequestTime).TotalHours >= 1)
                {
                    session.FirstRequestTime = DateTime.Now;
                    session.RequestCount = 0;
                }

                // 2) Лимит запросов
                if (session.RequestCount >= MaxRequestsPerHour)
                {
                    string limitMsg = "ОШИБКА: Лимит запросов исчерпан. Ждите час.";
                    byte[] data = Encoding.UTF8.GetBytes(limitMsg);
                    _ = _server!.SendAsync(data, data.Length, endPoint);
                    Log($"{ip} попытался превысить лимит запросов.");
                    return;
                }

                session.RequestCount++;
                session.LastRequestTime = DateTime.Now;
            }

            // Поиск цены
            string response = "ОШИБКА: Деталь не найдена.";
            if (_prices.TryGetValue(request, out decimal price))
            {
                response = $"{request}: {price} руб.";
            }

            byte[] responseBytes = Encoding.UTF8.GetBytes(response);
            await _server!.SendAsync(responseBytes, responseBytes.Length, endPoint);
            
            Log($"{ip} запросил {request}. Ответ: {response} ({session.RequestCount}/{MaxRequestsPerHour})");
        }

        // 3) Отключение неактивных
        private async Task CleanupTaskAsync()
        {
            while (_cts != null && !_cts.Token.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromMinutes(1)); // Проверка раз в минуту
                
                var now = DateTime.Now;
                foreach (var session in _sessions.Values)
                {
                    if ((now - session.LastRequestTime).TotalMinutes >= InactivityTimeoutMinutes)
                    {
                        _sessions.TryRemove(session.Ip, out _);
                        Log($"Клиент {session.Ip} отключен из-за неактивности ({InactivityTimeoutMinutes} мин).");
                    }
                }
            }
        }

        public void Stop()
        {
            _cts?.Cancel();
            _server?.Close();
            Log("Сервер остановлен.");
        }
    }

    public class PcPartsClient
    {
        public async Task<string> SendRequestAsync(string ip, int port, string request)
        {
            try
            {
                using var udp = new UdpClient();
                // Таймаут, чтобы не ждать вечно, если сервер упал
                udp.Client.ReceiveTimeout = 3000; 
                
                byte[] data = Encoding.UTF8.GetBytes(request);
                var target = new IPEndPoint(IPAddress.Parse(ip), port);
                
                await udp.SendAsync(data, data.Length, target);
                
                var result = await udp.ReceiveAsync();
                return Encoding.UTF8.GetString(result.Buffer);
            }
            catch (SocketException)
            {
                return "Сервер не отвечает (превышено время ожидания)";
            }
            catch (Exception ex)
            {
                return $"ОШИБКА: {ex.Message}";
            }
        }
    }
}