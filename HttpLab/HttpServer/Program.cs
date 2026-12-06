using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace HttpServer
{
    class Program
    {
        static async Task Main()
        {
            // TCP-сервер слушает порт 8080
            var listener = new TcpListener(IPAddress.Loopback, 8080);
            listener.Start();
            Console.WriteLine("HTTP server: http://localhost:8080");

            using var client = await listener.AcceptTcpClientAsync(); // принимаем клиента
            using var stream = client.GetStream();

            var requestBuilder = new StringBuilder();
            var buffer = new byte[4096];

            // читаем запрос, пока не встретим \r\n\r\n — конец заголовков
            while (!requestBuilder.ToString().Contains("\r\n\r\n"))
            {
                int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                if (bytesRead == 0) break;
                requestBuilder.Append(Encoding.ASCII.GetString(buffer, 0, bytesRead));
            }

            string request = requestBuilder.ToString();
            
            // Первая строка запроса, например: GET /hello HTTP/1.1
            string requestLine = request.Split("\r\n")[0];
            string[] parts = requestLine.Split(' ');

            string method = parts.Length > 0 ? parts[0] : "";
            string path = parts.Length > 1 ? parts[1] : "";

            Console.WriteLine($"Получен запрос: {method} {path}");

            string status;
            string body;

            // Проверяем метод и путь
            if (method == "GET" && path == "/hello")
            {
                status = "HTTP/1.1 200 OK\r\n"; //статус-строка
                body = "Hello, HTTP!";
            }
            else
            {
                status = "HTTP/1.1 404 Not Found\r\n"; //статус-строка
                body = "Not Found";
            }

            // формируем ответ
            string response =
                status +
                "Content-Type: text/plain; charset=utf-8\r\n" +
                $"Content-Length: {Encoding.UTF8.GetByteCount(body)}\r\n" + // HTTP: длина тела в байтах
                "Connection: close\r\n" +
                "\r\n" + // конец заголовков
                body;

            byte[] responseBytes = Encoding.UTF8.GetBytes(response);
            // отправляем ответ клиенту
            await stream.WriteAsync(responseBytes, 0, responseBytes.Length);
            
            listener.Stop();
        }
    }
}
