using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace BroadcastClient
{
    class Program
    {
        static void Main()
        {
            using var udp = new UdpClient();
            
            // включаем режим broadcast
            udp.EnableBroadcast = true; 
            
            // Таймаут ожидания 3 секунды
            udp.Client.ReceiveTimeout = 3000; 

            // Отправляем запрос на 255.255.255.255
            var target = new IPEndPoint(IPAddress.Parse("192.168.0.255"), 7100);
            byte[] data = Encoding.UTF8.GetBytes("ГДЕ_СЕРВЕР?");
            
            Console.WriteLine("Отправка broadcast-запроса...");
            udp.Send(data, data.Length, target);

            // Ждем ответы
            Console.WriteLine("Ожидание ответов (3 секунды)...");
            int foundCount = 0;

            try
            {
                while (true)
                {
                    IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                    byte[] responseData = udp.Receive(ref remote);
                    string response = Encoding.UTF8.GetString(responseData);

                    if (response == "я_СЕРВЕР")
                    {
                        Console.WriteLine($"Найден сервер по адресу {remote.Address}!");
                        foundCount++;
                    }
                }
            }
            catch (SocketException)
            {
                // Это нормально, когда истекает таймаут
                if (foundCount == 0)
                {
                    Console.WriteLine("Сервер не найден.");
                }
                else
                {
                    Console.WriteLine($"Поиск завершен. Найдено серверов: {foundCount}");
                }
            }
        }
    }
}
