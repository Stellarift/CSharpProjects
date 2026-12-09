using System;
using System.IO;
using System.Net;
using System.Text;

namespace FtpLab
{
    class Program
    {
        // Настройки публичного тестового сервера
        static string ftpServer = "ftp://ftp.dlptest.com";
        static string user = "dlpuser";
        static string pass = "rNrKYTX9g7z3RgJRmxWu";

        static void Main(string[] args)
        {
            while (true)
            {
                Console.WriteLine("\nFTP Менеджер");
                Console.WriteLine("1. Список файлов");
                Console.WriteLine("2. Загрузить файл (backup.txt)");
                Console.WriteLine("3. Скачать файл (test.txt)");
                Console.WriteLine("4. Удалить файл (test.txt) [Бонус]");
                Console.WriteLine("5. Выход");
                Console.Write("Выберите действие: ");
                
                string? choice = Console.ReadLine();

                if (choice == "5") break;

                try
                {
                    switch (choice)
                    {
                        case "1": ShowFileList();
                         break;
                        case "2": UploadFile();
                         break;
                        case "3": DownloadFile();
                         break;
                        case "4": DeleteFile();
                         break;
                        default: Console.WriteLine("Неверный выбор.");
                         break;
                    }
                }
                catch (WebException ex)
                {
                    // Обработка именно FTP-ошибок
                    if (ex.Response is FtpWebResponse ftpResp)
                    {
                        Console.WriteLine($"[Ошибка FTP]: {ftpResp.StatusCode} - {ftpResp.StatusDescription}");
                    }
                    else
                    {
                        Console.WriteLine($"[Сетевая ошибка]: {ex.Message}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[Общая ошибка]: {ex.Message}");
                }
            }
        }

        // 1)список файлов
        static void ShowFileList()
        {
            FtpWebRequest request = (FtpWebRequest)WebRequest.Create(ftpServer + "/");
            request.Method = WebRequestMethods.Ftp.ListDirectory;
            request.Credentials = new NetworkCredential(user, pass);
            request.UsePassive = true; // Важно для обхода файрволов

            using (FtpWebResponse response = (FtpWebResponse)request.GetResponse())
            using (StreamReader reader = new StreamReader(response.GetResponseStream()))
            {
                string line;
                Console.WriteLine("\nФайлы на сервере:");
                while ((line = reader.ReadLine()) != null)
                {
                    Console.WriteLine(line);
                }
                Console.WriteLine($"Статус: {response.StatusDescription}");
            }
        }

        // 2) загрузка файла
        static void UploadFile()
        {
            // 1. Создаем локальный файл для отправки
            string localFile = "backup.txt";
            File.WriteAllText(localFile, $"Резервная копия создана: {DateTime.Now}");
            Console.WriteLine($"Локальный файл '{localFile}' создан.");

            // 2. Формируем запрос
            FtpWebRequest request = (FtpWebRequest)WebRequest.Create(ftpServer + "/backup.txt");
            request.Method = WebRequestMethods.Ftp.UploadFile;
            request.Credentials = new NetworkCredential(user, pass);
            request.UsePassive = true;

            // 3. Читаем файл в массив байтов
            byte[] fileContents = File.ReadAllBytes(localFile);
            request.ContentLength = fileContents.Length;

            // 4. Записываем байты в поток запроса
            using (Stream requestStream = request.GetRequestStream())
            {
                requestStream.Write(fileContents, 0, fileContents.Length);
            }

            // 5. Получаем ответ
            using (FtpWebResponse response = (FtpWebResponse)request.GetResponse())
            {
                Console.WriteLine($"Загрузка завершена. Статус: {response.StatusDescription}");
            }
        }

        // 3) скачивание файла
        static void DownloadFile()
        {
            // Пытаемся скачать test.txt
            string remoteFile = ftpServer + "/test.txt";
            string localFile = "downloaded_test.txt";

            FtpWebRequest request = (FtpWebRequest)WebRequest.Create(remoteFile);
            request.Method = WebRequestMethods.Ftp.DownloadFile;
            request.Credentials = new NetworkCredential(user, pass);
            request.UsePassive = true;

            using (FtpWebResponse response = (FtpWebResponse)request.GetResponse())
            using (Stream responseStream = response.GetResponseStream())
            using (FileStream fileStream = File.Create(localFile))
            {
                responseStream.CopyTo(fileStream);
                Console.WriteLine($"Файл скачан в '{localFile}'. Статус: {response.StatusDescription}");
            }
        }

        // 4)удаление файла
        static void DeleteFile()
        {
            string remoteFile = ftpServer + "/test.txt"; // удалить test.txt

            FtpWebRequest request = (FtpWebRequest)WebRequest.Create(remoteFile);
            request.Method = WebRequestMethods.Ftp.DeleteFile;
            request.Credentials = new NetworkCredential(user, pass);
            request.UsePassive = true;

            using (FtpWebResponse response = (FtpWebResponse)request.GetResponse())
            {
                Console.WriteLine($"Файл удален. Статус: {response.StatusDescription}");
            }
        }
    }
}
