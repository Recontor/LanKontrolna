using System;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using static System.Console;
namespace ChatClient
{
    class Program
    {
        static async Task Main()
        {
            OutputEncoding = Encoding.UTF8;
            TcpClient client = new TcpClient();

            try
            {
                await client.ConnectAsync("127.0.0.1", 5000);
                NetworkStream stream = client.GetStream();

                Clear();
                ForegroundColor = ConsoleColor.Green;
                WriteLine("========================================");
                WriteLine("      ВІТАЄМО В LOCAL ЧАТІ");
                WriteLine("========================================");
                ResetColor();

                Write("\nВведіть ваш логін: ");
                string name = ReadLine();

                WriteLine($"\nПривіт, {name}! Тринди скіко хоч (це і так локальнно)\n");

                Task.Run(() => ReceiveMessages(stream));

                while (true)
                {
                    string text = ReadLine();

                    string fullMessage = $"{name}: {text}";

                    byte[] data = Encoding.UTF8.GetBytes(fullMessage);
                    await stream.WriteAsync(data, 0, data.Length);
                }
            }
            catch (Exception ex)
            {
                ForegroundColor = ConsoleColor.Red;
                WriteLine("\n[Eror Conect]: " + ex.Message);
                ResetColor();
            }
        }

        static async Task ReceiveMessages(NetworkStream stream)
        {
            byte[] buffer = new byte[1024];
            try
            {
                while (true)
                {
                    int read = await stream.ReadAsync(buffer, 0, buffer.Length);
                    if (read == 0) break;

                    string receivedText = Encoding.UTF8.GetString(buffer, 0, read);

                    ForegroundColor = ConsoleColor.Cyan;
                    WriteLine($"\n>>> {receivedText}");
                    ResetColor();
                    Write("> "); 
                }
            }
            catch { }
        }
    }
}