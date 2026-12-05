using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace MulticastSpy
{
    class Program
    {
        static void Main()
        {
            int port = 7200;

            using var udp = new UdpClient();
            
            // Привязываемся к тому же порту 
            udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            udp.Client.Bind(new IPEndPoint(IPAddress.Any, port));
 
            // не должны получать multicast-пакеты.

            Console.WriteLine("Посторонний запущен. Ожидаю...");
            Console.WriteLine("(Если пакеты приходят — значит что-то не так)");

            while (true)
            {
                IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                byte[] data = udp.Receive(ref remote);
                string message = Encoding.UTF8.GetString(data);
                
                Console.WriteLine($"[Посторонний] Поймал пакет: {message}");
            }
        }
    }
}
