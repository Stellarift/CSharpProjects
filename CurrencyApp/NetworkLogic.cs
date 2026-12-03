using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CurrencyApp
{
    public class ClientInfo
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Ip { get; set; } = "";
        public DateTime ConnectedAt { get; set; } = DateTime.Now;
        public int RequestsCount { get; set; } = 0;
    }

    public class CurrencyServer
    {
        private TcpListener? _listener;
        private CancellationTokenSource? _cts;
        private readonly List<ClientInfo> _clients = new();
        private readonly object _lock = new object();
        
        // Настройки, которые можно менять из UI
        public int MaxRequestsPerClient { get; set; } = 5;
        public int MaxClients { get; set; } = 3;
        public int BanMinutes { get; set; } = 1;
        public Dictionary<string, string> Users { get; set; } = new() { { "admin", "123" } };

        // Хранилище для забаненных IP
        private readonly Dictionary<string, DateTime> _bannedIps = new();

        private readonly Dictionary<string, decimal> _rates = new()
        {
            { "USD_EUR", 0.92m },
            { "EUR_USD", 1.08m },
            { "USD_RUB", 95.50m },
            { "RUB_USD", 0.010m },
            { "EUR_RUB", 103.20m },
            { "RUB_EUR", 0.0096m }
        };

        public event Action<string>? OnLog;
        private void Log(string msg) => OnLog?.Invoke(msg);

        public async Task StartAsync(int port)
        {
            _listener = new TcpListener(IPAddress.Any, port);
            _listener.Start();
            _cts = new CancellationTokenSource();
            Log($"Сервер запущен на порту {port}. Лимит клиентов: {MaxClients}");

            while (!_cts.Token.IsCancellationRequested)
            {
                try
                {
                    TcpClient client = await _listener.AcceptTcpClientAsync(_cts.Token);
                    
                    lock (_lock)
                    {
                        if (_clients.Count >= MaxClients)
                        {
                            _ = HandleRejectClientAsync(client, "Сервер перегружен. Попробуйте позже.");
                            continue;
                        }
                    }
                    _ = HandleClientAsync(client);
                }
                catch (OperationCanceledException) { break; }
                catch (Exception ex) { Log($"Ошибка сервера: {ex.Message}"); }
            }
        }

        private async Task HandleRejectClientAsync(TcpClient client, string message)
        {
            try
            {
                using (client)
                using (NetworkStream stream = client.GetStream())
                {
                    byte[] data = Encoding.UTF8.GetBytes(message);
                    await stream.WriteAsync(data, 0, data.Length);
                }
            }
            catch { }
        }

        private async Task HandleClientAsync(TcpClient client)
        {
            string ip = client.Client.RemoteEndPoint?.ToString() ?? "Unknown";
            
            // Проверка бана
            lock (_lock)
            {
                if (_bannedIps.TryGetValue(ip, out DateTime banEnd))
                {
                    if (DateTime.Now < banEnd)
                    {
                        _ = HandleRejectClientAsync(client, $"Вы забанены. Следующая сессия через {BanMinutes} мин.");
                        return;
                    }
                    else
                    {
                        _bannedIps.Remove(ip);
                    }
                }
            }

            var info = new ClientInfo { Ip = ip };
            lock (_lock) { _clients.Add(info); }
            Log($"Клиент {ip} подключился в {info.ConnectedAt:HH:mm:ss}");

            using (client)
            using (NetworkStream stream = client.GetStream())
            {
                try
                {
                    // Авторизация
                    byte[] buffer = new byte[1024];
                    int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                    string[] authParts = Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim().Split(':');
                    
                    if (authParts.Length != 2 || !Users.ContainsKey(authParts[0]) || Users[authParts[0]] != authParts[1])
                    {
                        byte[] fail = Encoding.UTF8.GetBytes("Ошибка авторизации.");
                        await stream.WriteAsync(fail, 0, fail.Length);
                        Log($"Клиент {ip} не прошел авторизацию.");
                        return;
                    }

                    byte[] ok = Encoding.UTF8.GetBytes("OK");
                    await stream.WriteAsync(ok, 0, ok.Length);
                    Log($"Клиент {ip} успешно авторизован.");

                    // Основной цикл запросов
                    while (true)
                    {
                        bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                        if (bytesRead == 0) break;

                        string request = Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim().ToUpper();
                        if (request == "EXIT") break;

                        // Лимит запросов
                        if (info.RequestsCount >= MaxRequestsPerClient)
                        {
                            byte[] limitMsg = Encoding.UTF8.GetBytes($"Достигнут лимит запросов. Ждите {BanMinutes} мин.");
                            await stream.WriteAsync(limitMsg, 0, limitMsg.Length);
                            
                            lock (_lock) { _bannedIps[ip] = DateTime.Now.AddMinutes(BanMinutes); }
                            Log($"Клиент {ip} исчерпал лимит. Забанен на {BanMinutes} мин.");
                            break;
                        }

                        // Обработка валют
                        string[] currencies = request.Split(' ');
                        string response = "Неизвестная пара валют.";
                        if (currencies.Length == 2)
                        {
                            string pair = $"{currencies[0]}_{currencies[1]}";
                            if (_rates.TryGetValue(pair, out decimal rate))
                            {
                                response = $"1 {currencies[0]} = {rate} {currencies[1]}";
                                info.RequestsCount++;
                                Log($"Клиенту {ip} отправлен курс {pair} ({info.RequestsCount}/{MaxRequestsPerClient}).");
                            }
                        }
                        
                        byte[] responseBytes = Encoding.UTF8.GetBytes(response);
                        await stream.WriteAsync(responseBytes, 0, responseBytes.Length);
                    }
                }
                catch (Exception ex) { Log($"Ошибка клиента {ip}: {ex.Message}"); }
                finally
                {
                    lock (_lock) { _clients.Remove(info); }
                    Log($"Клиент {ip} отключился в {DateTime.Now:HH:mm:ss}. Всего запросов: {info.RequestsCount}");
                }
            }
        }

        public void Stop()
        {
            _cts?.Cancel();
            _listener?.Stop();
            lock (_lock) { _clients.Clear(); }
            Log("Сервер остановлен.");
        }
    }

    public class CurrencyClient
    {
        private TcpClient? _tcpClient;
        private NetworkStream? _stream;

        public async Task<string> ConnectAsync(string ip, int port, string login, string password)
        {
            try
            {
                _tcpClient = new TcpClient();
                await _tcpClient.ConnectAsync(ip, port);
                _stream = _tcpClient.GetStream();

                // Авторизация
                byte[] authData = Encoding.UTF8.GetBytes($"{login}:{password}");
                await _stream.WriteAsync(authData, 0, authData.Length);

                byte[] buffer = new byte[1024];
                int bytesRead = await _stream.ReadAsync(buffer, 0, buffer.Length);
                string authResponse = Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim();

                return authResponse; // "OK" или "Ошибка авторизации."
            }
            catch (Exception ex)
            {
                return $"ОШИБКА ПОДКЛЮЧЕНИЯ: {ex.Message}";
            }
        }

        public async Task<string> SendRequestAsync(string request)
        {
            if (_stream == null) return "ОШИБКА: Нет соединения.";

            try
            {
                byte[] req = Encoding.UTF8.GetBytes(request);
                await _stream.WriteAsync(req, 0, req.Length);

                byte[] buffer = new byte[1024];
                int bytesRead = await _stream.ReadAsync(buffer, 0, buffer.Length);
                if (bytesRead == 0) return "ОШИБКА: Сервер закрыл соединение.";

                return Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim();
            }
            catch (Exception ex)
            {
                return $"ОШИБКА: {ex.Message}";
            }
        }

        public void Disconnect()
        {
            _stream?.Close();
            _tcpClient?.Close();
            _stream = null;
            _tcpClient = null;
        }
    }
}