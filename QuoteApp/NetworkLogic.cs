using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace QuoteApp
{
    // Класс для хранения информации о клиенте
    public class ClientInfo
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Ip { get; set; } = "";
        public DateTime ConnectedAt { get; set; } = DateTime.Now;
        public int QuotesReceived { get; set; } = 0;
    }

    public class QuoteServer
    {
        private TcpListener? _listener;
        private CancellationTokenSource? _cts;
        private readonly List<ClientInfo> _clients = new();
        private readonly object _lock = new object();
        
        // Настройки сервера (Задания 2, 3, 4)
        public int MaxQuotesPerClient { get; set; } = 5;
        public int MaxClients { get; set; } = 3;
        public string RequiredLogin { get; set; } = "admin";
        public string RequiredPassword { get; set; } = "123";

        private readonly string[] _quotes = {
            "Будь собой, остальные роли заняты.",
            "Сложнее всего начать действовать, все остальное зависит только от упорства.",
            "Единственный способ сделать выдающуюся работу — искренне любить то, что делаешь.",
            "Не бойтесь отказаться от хорошего ради великого.",
            "Успех — это способность идти от неудачи к неудаче, не теряя энтузиазма."
        };

        private readonly Random _random = new Random();

        // Событие для передачи логов в UI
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
                            // Задание 3: Максимум клиентов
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
            var info = new ClientInfo
            {
                Ip = client.Client.RemoteEndPoint?.ToString() ?? "Unknown"
            };
            
            lock (_lock) { _clients.Add(info); }
            Log($"Подключился клиент {info.Ip} (ID: {info.Id}) в {info.ConnectedAt:HH:mm:ss}");

            using (client)
            using (NetworkStream stream = client.GetStream())
            {
                try
                {
                    // 4) Авторизация
                    byte[] buffer = new byte[1024];
                    int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                    string authRequest = Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim();
                    
                    if (authRequest != $"{RequiredLogin}:{RequiredPassword}")
                    {
                        byte[] fail = Encoding.UTF8.GetBytes("Ошибка авторизации. Неверный логин или пароль.");
                        await stream.WriteAsync(fail, 0, fail.Length);
                        Log($"Клиент {info.Ip} не прошел авторизацию.");
                        return;
                    }

                    byte[] ok = Encoding.UTF8.GetBytes("OK");
                    await stream.WriteAsync(ok, 0, ok.Length);
                    Log($"Клиент {info.Ip} успешно авторизован.");

                    // Основной цикл выдачи цитат
                    while (true)
                    {
                        bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                        if (bytesRead == 0) break;

                        string request = Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim().ToLower();
                        if (request == "exit") break;

                        // 2) Лимит цитат
                        if (info.QuotesReceived >= MaxQuotesPerClient)
                        {
                            byte[] limitMsg = Encoding.UTF8.GetBytes("Достигнут лимит цитат. Соединение закрыто.");
                            await stream.WriteAsync(limitMsg, 0, limitMsg.Length);
                            Log($"Клиент {info.Ip} исчерпал лимит цитат ({MaxQuotesPerClient}).");
                            break;
                        }

                        string quote = _quotes[_random.Next(_quotes.Length)];
                        info.QuotesReceived++;

                        byte[] response = Encoding.UTF8.GetBytes(quote);
                        await stream.WriteAsync(response, 0, response.Length);
                        
                        Log($"Клиенту {info.Ip} отправлена цитата ({info.QuotesReceived}/{MaxQuotesPerClient}).");
                    }
                }
                catch (Exception ex)
                {
                    Log($"Ошибка клиента {info.Ip}: {ex.Message}");
                }
                finally
                {
                    lock (_lock) { _clients.Remove(info); }
                    Log($"Клиент {info.Ip} отключился в {DateTime.Now:HH:mm:ss}. Всего цитат: {info.QuotesReceived}");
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

    public class QuoteClient
    {
        public event Action<string>? OnLog;
        private void Log(string msg) => OnLog?.Invoke(msg);

        public async Task<string> ConnectAndGetQuoteAsync(string ip, int port, string login, string password)
        {
            using TcpClient client = new TcpClient();
            try
            {
                await client.ConnectAsync(ip, port);
                using NetworkStream stream = client.GetStream();

                // Авторизация
                byte[] authData = Encoding.UTF8.GetBytes($"{login}:{password}");
                await stream.WriteAsync(authData, 0, authData.Length);

                byte[] buffer = new byte[1024];
                int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                string response = Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim();

                if (response != "OK")
                {
                    return $"ОШИБКА: {response}";
                }

                // Запрос цитаты
                byte[] req = Encoding.UTF8.GetBytes("quote");
                await stream.WriteAsync(req, 0, req.Length);

                bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                if (bytesRead == 0) return "ОШИБКА: Сервер закрыл соединение.";

                return Encoding.UTF8.GetString(buffer, 0, bytesRead).Trim();
            }
            catch (Exception ex)
            {
                return $"ОШИБКА ПОДКЛЮЧЕНИЯ: {ex.Message}";
            }
        }
    }
}