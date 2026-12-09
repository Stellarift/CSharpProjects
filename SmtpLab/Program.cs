using System;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SmtpLab
{
    class Program
    {
        static void Main(string[] args)
        {
            // заглушечка
            // настройки подключения
            string smtpServer = "127.0.0.1"; 
            int port = 2525;
            string senderEmail = "student@example.com";
            string senderPassword = "password123"; 
            string recipientEmail = "teacher@example.com"; 

            string filePath = "report.txt";
            File.WriteAllText(filePath, "Этот файл создан программно в рамках задания по SMTP.\nДата: " + DateTime.Now);
            Console.WriteLine($"Файл '{filePath}' создан.");

            // настраиваем SmtpClient
            SmtpClient client = new SmtpClient(smtpServer, port);
            client.EnableSsl = false; // Для локальной заглушки SSL не нужен
            client.Credentials = new NetworkCredential(senderEmail, senderPassword);
            client.Timeout = 5000;

            // Формируем письмо
            MailMessage message = new MailMessage();
            message.From = new MailAddress(senderEmail, "Студент");
            message.To.Add(new MailAddress(recipientEmail));
            message.Subject = "Практическая работа по SMTP";
            
            message.Body = @"
                <h2>Привет!</h2>
                <p>Это письмо отправлено из C# приложения.</p>
                <p>Мои навыки:</p>
                <ul>
                    <li>Работа с SmtpClient</li>
                    <li>HTML-верстка в письме</li>
                    <li>Отправка вложений</li>
                </ul>";
            message.IsBodyHtml = true;

            // Добавляем вложение
            Attachment attachment = new Attachment(filePath);
            message.Attachments.Add(attachment);

            // Отправка
            try
            {
                Console.WriteLine("Отправка письма на локальный тестовый сервер...");
                client.Send(message);
                Console.WriteLine("Письмо успешно отправлено (симуляция)!");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка при отправке: " + ex.Message);
            }
            finally
            {
                attachment.Dispose();
                message.Dispose();
                client.Dispose();
                Console.WriteLine("Ресурсы освобождены.");
            }

            // Ждем немного, чтобы фоновый сервер успел вывести результат
            Thread.Sleep(1000);
        }

        // фейковый SMTP-сервер
        static void StartFakeSmtpServer(int port)
        {
            Task.Run(async () =>
            {
                var listener = new TcpListener(IPAddress.Loopback, port);
                listener.Start();
                try
                {
                    using var client = await listener.AcceptTcpClientAsync();
                    using var stream = client.GetStream();
                    var buffer = new byte[8192];
                    var sb = new StringBuilder();

                    int bytesRead;
                    while ((bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length)) > 0)
                    {
                        sb.Append(Encoding.UTF8.GetString(buffer, 0, bytesRead));
                        // Отправляем 250 OK на все команды, чтобы SmtpClient думал, что все хорошо
                        byte[] response = Encoding.UTF8.GetBytes("250 OK\r\n");
                        await stream.WriteAsync(response, 0, response.Length);
                        if (sb.ToString().Contains("\r\n.\r\n")) break;
                    }

                    Console.WriteLine("\nперехвачено тестовым сервером");
                    Console.WriteLine(sb.ToString());
                    Console.WriteLine("------------------------------------\n");
                }
                catch { }
                finally { listener.Stop(); }
            });
        }
    }
}
