using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace UnicastSender
{
    class Program
    {
        static void Main()
        {
            // 1. Создаем UdpClient 
            using var udp = new UdpClient();
            
            // Устанавливаем таймаут 5 секунд, чтобы программа не зависла, если сервер не ответит
            udp.Client.ReceiveTimeout = 5000;

            // 2. адрес получателя (localhost:7000)
            var remote = new IPEndPoint(IPAddress.Parse("127.0.0.1"), 7000);

            // 3. Готовим сообщение
            string text = "Привет!";
            byte[] data = Encoding.UTF8.GetBytes(text);

            // 4. Отправляем пакет
            udp.Send(data, data.Length, remote);
            Console.WriteLine($"Отправлено на {remote}: {text}");

            // 5. Ждем ответ
            IPEndPoint serverEndPoint = new IPEndPoint(IPAddress.Any, 0);
            try
            {
                byte[] responseData = udp.Receive(ref serverEndPoint);
                string response = Encoding.UTF8.GetString(responseData);
                Console.WriteLine($"Ответ сервера: {response}");
            }
            catch (SocketException)
            {
                Console.WriteLine("Ошибка: сервер не ответил за 5 секунд.");
            }
        }
    }
}
