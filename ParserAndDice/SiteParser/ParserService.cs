using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using HtmlAgilityPack;

namespace SiteParser
{
    public class ParserService
    {
        public event Action<string>? OnLog;
        public event Action<string, string, string>? OnResultFound; // URL, фрагмент, полный текст

        private HttpClient _httpClient = new HttpClient();
        private CancellationTokenSource? _cts;
        private PauseTokenSource? _pauseSource;
        private SemaphoreSlim? _semaphore;
        private int _currentThreads = 1;

        public bool IsRunning { get; private set; }

        public async Task StartAsync(string startUrl, string searchText, int maxThreads, int timeoutSeconds)
        {
            if (IsRunning) return;
            IsRunning = true;
            
            _cts = new CancellationTokenSource();
            _pauseSource = new PauseTokenSource();
            _semaphore = new SemaphoreSlim(maxThreads);
            _currentThreads = maxThreads;

            var visited = new ConcurrentDictionary<string, bool>();
            var toVisit = new ConcurrentQueue<string>();
            toVisit.Enqueue(startUrl);
            visited[startUrl] = true;

            // Таймаут (Задание 4)
            _cts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

            var tasks = new List<Task>();
            
            try
            {
                while (!_cts.Token.IsCancellationRequested && (!toVisit.IsEmpty || tasks.Count > 0))
                {
                    // Обработка паузы (Задание 5)
                    if (_pauseSource.IsPaused)
                    {
                        await _pauseSource.WaitWhilePausedAsync();
                    }

                    if (toVisit.TryDequeue(out string? url))
                    {
                        await _semaphore.WaitAsync(_cts.Token);
                        
                        var task = Task.Run(async () =>
                        {
                            try
                            {
                                await ProcessPageAsync(url, searchText);
                                // Находим новые ссылки на этой странице
                                var links = await GetLinksAsync(url);
                                foreach (var link in links)
                                {
                                    if (visited.TryAdd(link, true))
                                    {
                                        toVisit.Enqueue(link);
                                    }
                                }
                            }
                            catch (Exception ex)
                            {
                                OnLog?.Invoke($"[Ошибка] {url}: {ex.Message}");
                            }
                            finally
                            {
                                _semaphore.Release();
                            }
                        }, _cts.Token);
                        
                        tasks.Add(task);
                    }
                    
                    // Убираем завершенные задачи
                    tasks.RemoveAll(t => t.IsCompleted);
                    
                    // Небольшая пауза, чтобы не грузить CPU
                    await Task.Delay(100);
                }
            }
            catch (OperationCanceledException)
            {
                OnLog?.Invoke("Поиск остановлен по таймауту или вручную");
            }
            finally
            {
                IsRunning = false;
            }
        }

        private async Task ProcessPageAsync(string url, string searchText)
        {
            OnLog?.Invoke($"Сканирую: {url}");
            string html = await _httpClient.GetStringAsync(url);
            
            if (html.Contains(searchText, StringComparison.OrdinalIgnoreCase))
            {
                // Нашли совпадение (Задание 3)
                int index = html.IndexOf(searchText, StringComparison.OrdinalIgnoreCase);
                int start = Math.Max(0, index - 50);
                int length = Math.Min(200, html.Length - start);
                string fragment = html.Substring(start, length);
                
                OnResultFound?.Invoke(url, fragment, html);
                OnLog?.Invoke($"[НАЙДЕНО] {url}");
            }
        }

               private async Task<List<string>> GetLinksAsync(string url)
        {
            var links = new List<string>();
            try
            {
                string html = await _httpClient.GetStringAsync(url);
                var doc = new HtmlDocument();
                doc.LoadHtml(html);
                
                var baseUri = new Uri(url);
                
                // Безопасно получаем узлы
                var nodes = doc.DocumentNode.SelectNodes("//a[@href]");
                if (nodes != null)
                {
                    foreach (var node in nodes)
                    {
                        string href = node.GetAttributeValue("href", "");
                        if (Uri.TryCreate(baseUri, href, out Uri? absoluteUri))
                        {
                            if (absoluteUri.Host == baseUri.Host) // Только тот же сайт
                            {
                                links.Add(absoluteUri.ToString());
                            }
                        }
                    }
                }
            }
            catch { }
            return links;
        }

        // Управление потоками (Задание 6)
        public void SetThreadCount(int count)
        {
            // просто меняем семафор
            if (_semaphore != null)
            {
                _semaphore.Dispose();
                _semaphore = new SemaphoreSlim(count);
            }
        }

        public void Pause() => _pauseSource?.Pause();
        public void Resume() => _pauseSource?.Resume();
        public void Stop() => _cts?.Cancel();
    }

    // Вспомогательный класс для паузы
    public class PauseTokenSource
    {
        private volatile TaskCompletionSource<bool>? _tcs = new TaskCompletionSource<bool>();
        public bool IsPaused { get; private set; }

        public void Pause()
        {
            IsPaused = true;
            _tcs = new TaskCompletionSource<bool>();
        }

        public void Resume()
        {
            IsPaused = false;
            _tcs?.TrySetResult(true);
        }

        public Task WaitWhilePausedAsync()
        {
            return _tcs?.Task ?? Task.CompletedTask;
        }
    }
}