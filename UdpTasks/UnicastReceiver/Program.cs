using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace UnicastReceiver
{
    class Program
    {
        static void Main()
        {
            // 1. Создаем UdpClient и сразу привязываем его к порту 7000
            using var udp = new UdpClient(7000);
            Console.WriteLine("Сервер слушает порт 7000...");

            // 2. Готовим точку для приема
            IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
            
            // 3. Ждем сообщение 
            byte[] data = udp.Receive(ref remote);
            string message = Encoding.UTF8.GetString(data);
            
            // 4. Выводим полученное сообщение и адрес отправителя
            Console.WriteLine($"Получено от {remote} → {message}");

            // 5. Отправляем ответ обратно по адресу, откуда пришло сообщение
            byte[] response = Encoding.UTF8.GetBytes("Сообщение получено");
            udp.Send(response, response.Length, remote);
            
            Console.WriteLine("Ответ отправлен.Завершение работы");
        }
    }
}
