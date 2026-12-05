using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace MulticastSender
{
    class Program
    {
        static void Main()
        {
            using var udp = new UdpClient();
           udp.Client.SetSocketOption(
           SocketOptionLevel.IP, 
           SocketOptionName.MulticastInterface, 
           IPAddress.Parse("192.168.0.5").GetAddressBytes()
);
            
            // Групповой адрес (диапазон 239.x.x.x для приложений)
            var groupAddress = IPAddress.Parse("239.1.1.1");
            var target = new IPEndPoint(groupAddress, 7200);

            Console.WriteLine("Отправитель запущен. Отправка каждые 2 секунды...");

            int count = 1;
            while (true)
            {
                string message = $"Привет группе! Сообщение №{count}";
                byte[] data = Encoding.UTF8.GetBytes(message);
                
                // Отправляем на групповой адрес
                udp.Send(data, data.Length, target);
                Console.WriteLine($"[Отправлено] {message}");
                
                count++;
                Thread.Sleep(2000); // Ждем 2 секунды
            }
        }
    }
}
