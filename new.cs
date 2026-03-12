using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace ExamNetworkProject
{
    class DownloadItem
    {
        public string Url { get; set; }
        public string FilePath { get; set; }
        public string Status { get; set; } = "⏳ Очікування";
        public string Tags { get; set; } = "";
        public CancellationTokenSource Cts { get; set; } = new CancellationTokenSource();
    }

    class Program
    {
        static List<DownloadItem> downloads = new List<DownloadItem>();
        static HttpClient httpClient = new HttpClient();

        static async Task Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0");

            while (true)
            {
                Console.Clear();
                DrawHeader();
                Console.WriteLine(" 1. 📥 Швидке завантаження");
                Console.WriteLine(" 2. 🔍 Пошук та список завантажень");
                Console.WriteLine(" 3. ⚙️  Керування активними файлами");
                Console.WriteLine(" 4. 📂 Файловий менеджер (Disk)");
                Console.WriteLine(" 0. ❌ Вихід");
                Console.WriteLine(new string('─', 40));
                Console.Write(" Выберіть дію: ");

                string choice = Console.ReadLine();
                switch (choice)
                {
                    case "1": await QuickAdd(); break;
                    case "2": ShowDownloads(); break;
                    case "3": ControlDownloads(); break;
                    case "4": FileOperations(); break;
                    case "0": return;
                }
                Console.WriteLine("\n Натисніть Enter для меню...");
                Console.ReadLine();
            }
        }

        static void DrawHeader()
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("╔" + new string('═', 38) + "╗");
            Console.WriteLine("║      STEP IT: SMART DOWNLOADER       ║");
            Console.WriteLine("╚" + new string('═', 38) + "╝");
            Console.ResetColor();
        }

        // СПРОЩЕНЕ ДОДАВАННЯ
        static async Task QuickAdd()
        {
            try
            {
                Console.Write("\n 🔗 Вставте URL: ");
                string url = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(url)) return;

                // Автоматичне ім'я файлу, якщо порожньо
                string defaultName = Path.GetFileName(new Uri(url).LocalPath);
                if (string.IsNullOrEmpty(defaultName)) defaultName = "downloaded_file.dat";

                Console.Write($" 📄 Назва файлу [{defaultName}]: ");
                string path = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(path)) path = defaultName;

                Console.Write(" 🏷️  Теги (через пробіл): ");
                string tags = Console.ReadLine();

                var item = new DownloadItem { Url = url, FilePath = path, Tags = tags, Status = "🚀 Завантаження" };
                downloads.Add(item);

                // Автоматично 4 потоки для швидкості
                _ = Task.Run(() => StartThreadedDownload(item, 4));

                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine(" ✅ Завантаження розпочато у фоні!");
                Console.ResetColor();
            }
            catch (Exception ex) { Console.WriteLine(" ❌ Помилка: " + ex.Message); }
        }

        static async Task StartThreadedDownload(DownloadItem item, int threadCount)
        {
            try
            {
                var head = await httpClient.SendAsync(new HttpRequestMessage(HttpMethod.Head, item.Url));
                long totalSize = head.Content.Headers.ContentLength ?? 0;

                if (totalSize < 1024 * 1024) // Якщо файл менше 1МБ - качаємо в один потік
                {
                    var data = await httpClient.GetByteArrayAsync(item.Url, item.Cts.Token);
                    await File.WriteAllBytesAsync(item.FilePath, data, item.Cts.Token);
                }
                else
                {
                    using (var fs = new FileStream(item.FilePath, FileMode.Create, FileAccess.Write, FileShare.Write))
                        fs.SetLength(totalSize);

                    long chunkSize = totalSize / threadCount;
                    var tasks = Enumerable.Range(0, threadCount).Select(i =>
                    {
                        long start = i * chunkSize;
                        long end = (i == threadCount - 1) ? totalSize - 1 : start + chunkSize - 1;
                        return DownloadRange(item, start, end);
                    });
                    await Task.WhenAll(tasks);
                }
                item.Status = "✅ Готово";
            }
            catch (OperationCanceledException) { item.Status = "🛑 Зупинено"; }
            catch { item.Status = "❌ Помилка"; }
        }

        static async Task DownloadRange(DownloadItem item, long start, long end)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, item.Url);
            request.Headers.Range = new System.Net.Http.Headers.RangeHeaderValue(start, end);
            var response = await httpClient.SendAsync(request, item.Cts.Token);
            using (var stream = await response.Content.ReadAsStreamAsync(item.Cts.Token))
            using (var fs = new FileStream(item.FilePath, FileMode.Open, FileAccess.Write, FileShare.Write))
            {
                fs.Seek(start, SeekOrigin.Begin);
                await stream.CopyToAsync(fs, item.Cts.Token);
            }
        }

        static void ShowDownloads()
        {
            Console.Write("\n 🔍 Пошук за тегом (або Enter): ");
            string search = Console.ReadLine();
            var list = string.IsNullOrEmpty(search) ? downloads : downloads.Where(d => d.Tags.Contains(search)).ToList();

            Console.WriteLine("\n" + new string('-', 40));
            foreach (var d in list)
            {
                if (d.Status.Contains("✅")) Console.ForegroundColor = ConsoleColor.Green;
                else if (d.Status.Contains("🚀")) Console.ForegroundColor = ConsoleColor.Yellow;

                Console.WriteLine($" {d.Status} | {d.FilePath}");
                Console.ResetColor();
                Console.WriteLine($"   🏷️ Теги: {d.Tags}\n");
            }
        }

        static void ControlDownloads()
        {
            Console.Write("\n ⚙️ Введіть назву файлу: ");
            string name = Console.ReadLine();
            var item = downloads.FirstOrDefault(d => d.FilePath == name);

            if (item != null)
            {
                Console.WriteLine(" 1. 🛑 Зупинити | 2. 🗑️ Видалити зі списку");
                string op = Console.ReadLine();
                if (op == "1") { item.Cts.Cancel(); Console.WriteLine(" 🛑 Запит на зупинку надіслано."); }
                if (op == "2") { downloads.Remove(item); Console.WriteLine(" 🗑️ Видалено."); }
            }
            else Console.WriteLine(" ❌ Файл не знайдено у списку.");
        }

        static void FileOperations()
        {
            Console.Write("\n 📂 Ім'я файлу на диску: ");
            string name = Console.ReadLine();
            if (!File.Exists(name)) { Console.WriteLine(" ❌ Файл не знайдено!"); return; }

            Console.WriteLine(" 1. ✏️ Перейменувати | 2. 🗑️ Видалити з диску");
            string op = Console.ReadLine();
            try
            {
                if (op == "1")
                {
                    Console.Write(" 🆕 Нова назва: ");
                    string newPath = Console.ReadLine();
                    File.Move(name, newPath);
                    Console.WriteLine(" ✅ Успішно.");
                }
                else if (op == "2")
                {
                    File.Delete(name);
                    Console.WriteLine(" 🗑️ Файл видалено.");
                }
            }
            catch (Exception ex) { Console.WriteLine(" ❌ Помилка: " + ex.Message); }
        }
    }
}