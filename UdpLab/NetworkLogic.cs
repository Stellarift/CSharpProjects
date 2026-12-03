using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace UdpLab
{
    public class UdpManager
    {
        public event Action<string>? OnLog;
        private void Log(string msg) => OnLog?.Invoke(msg);

        // 1. UNICAST (Один к одному)
        public async Task SendUnicastAsync(string ip, int port, string message)
        {
            try
            {
                using var udp = new UdpClient();
                var remote = new IPEndPoint(IPAddress.Parse(ip), port);
                byte[] data = Encoding.UTF8.GetBytes(message);
                await udp.SendAsync(data, data.Length, remote);
                Log($"[Unicast] Отправлено на {remote}: {message}");
            }
            catch (Exception ex) { Log($"[Unicast] Ошибка: {ex.Message}"); }
        }

        public async Task StartUnicastReceiverAsync(int port)
        {
            try
            {
                using var udp = new UdpClient(port);
                Log($"[Unicast] Слушаем порт {port}...");
                while (true)
                {
                    var result = await udp.ReceiveAsync();
                    string text = Encoding.UTF8.GetString(result.Buffer);
                    Log($"[Unicast] Получено от {result.RemoteEndPoint}: {text}");
                }
            }
            catch (Exception ex) { Log($"[Unicast] Ошибка приема: {ex.Message}"); }
        }

        // 2. BROADCAST (Один ко всем в подсети)
        public async Task SendBroadcastAsync(int port, string message)
        {
            try
            {
                using var udp = new UdpClient();
                udp.EnableBroadcast = true; // Обязательно!
                var target = new IPEndPoint(IPAddress.Broadcast, port);
                byte[] data = Encoding.UTF8.GetBytes(message);
                await udp.SendAsync(data, data.Length, target);
                Log($"[Broadcast] Отправлено на 255.255.255.255:{port}: {message}");
            }
            catch (Exception ex) { Log($"[Broadcast] Ошибка: {ex.Message}"); }
        }

        public async Task StartBroadcastReceiverAsync(int port)
        {
            try
            {
                using var udp = new UdpClient();
                // Разрешаем нескольким программам слушать один порт
                udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                udp.Client.Bind(new IPEndPoint(IPAddress.Any, port));
                Log($"[Broadcast] Слушаем порт {port}...");
                
                while (true)
                {
                    var result = await udp.ReceiveAsync();
                    string text = Encoding.UTF8.GetString(result.Buffer);
                    Log($"[Broadcast] Получено от {result.RemoteEndPoint}: {text}");
                }
            }
            catch (Exception ex) { Log($"[Broadcast] Ошибка приема: {ex.Message}"); }
        }

        // 3. MULTICAST (Один к группе)
        public async Task SendMulticastAsync(string groupIp, int port, string message)
        {
            try
            {
                using var udp = new UdpClient();
                var target = new IPEndPoint(IPAddress.Parse(groupIp), port);
                byte[] data = Encoding.UTF8.GetBytes(message);
                await udp.SendAsync(data, data.Length, target);
                Log($"[Multicast] Отправлено в группу {groupIp}:{port}: {message}");
            }
            catch (Exception ex) { Log($"[Multicast] Ошибка: {ex.Message}"); }
        }

        public async Task StartMulticastReceiverAsync(string groupIp, int port)
        {
            try
            {
                using var udp = new UdpClient();
                udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                udp.Client.Bind(new IPEndPoint(IPAddress.Any, port));
                
                // Вступаем в группу
                udp.JoinMulticastGroup(IPAddress.Parse(groupIp));
                Log($"[Multicast] Слушаем группу {groupIp} на порту {port}...");
                
                while (true)
                {
                    var result = await udp.ReceiveAsync();
                    string text = Encoding.UTF8.GetString(result.Buffer);
                    Log($"[Multicast] Получено от {result.RemoteEndPoint}: {text}");
                }
            }
            catch (Exception ex) { Log($"[Multicast] Ошибка приема: {ex.Message}"); }
        }
    }
}