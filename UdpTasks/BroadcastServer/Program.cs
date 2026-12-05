using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace BroadcastServer
{
    class Program
    {
        static void Main()
        {
            // 1. Слушаем порт 7100
            using var udp = new UdpClient(7100);
            Console.WriteLine("Сервер запущен. Ожидание broadcast-запросов...");

            while (true)
            {
                IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                byte[] data = udp.Receive(ref remote);
                string message = Encoding.UTF8.GetString(data);

                Console.WriteLine($"Получен запрос от {remote}: {message}");

                if (message == "ГДЕ_СЕРВЕР?")
                {
                    // Отвечаем лично отправителю (unicast-ответ)
                    byte[] response = Encoding.UTF8.GetBytes("я_СЕРВЕР");
                    udp.Send(response, response.Length, remote);
                    Console.WriteLine($"Ответ отправлен на {remote}");
                }
            }
        }
    }
}
