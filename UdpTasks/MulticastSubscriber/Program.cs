using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace MulticastSubscriber
{
    class Program
    {
        static void Main()
        {
            var groupAddress = IPAddress.Parse("239.1.1.1");
            int port = 7200;

            using var udp = new UdpClient();
            
            udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            udp.Client.Bind(new IPEndPoint(IPAddress.Any, port));
            
            // явно указываем интерфейс для приема
            udp.Client.SetSocketOption(
                SocketOptionLevel.IP, 
                SocketOptionName.MulticastInterface, 
                IPAddress.Parse("192.168.0.5").GetAddressBytes()
            );

            udp.JoinMulticastGroup(groupAddress);
            Console.WriteLine($"Вступили в группу {groupAddress}:{port}. Ожидание...");

            try
            {
                while (true)
                {
                    IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                    byte[] data = udp.Receive(ref remote);
                    string message = Encoding.UTF8.GetString(data);
                    
                    Console.WriteLine($"[Multicast] {message} (от {remote.Address})");
                }
            }
            finally
            {
                udp.DropMulticastGroup(groupAddress);
            }
        }
    }
}