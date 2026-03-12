using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using static System.Console;
namespace ChatServer
{
    class Program
    {
        static TcpClient[] clients = new TcpClient[10];

        static async Task Main()
        {
            OutputEncoding = Encoding.UTF8;
            TcpListener listener = new TcpListener(IPAddress.Any, 5000);
            listener.Start();

            ForegroundColor = ConsoleColor.Cyan;
            WriteLine("========================================");
            WriteLine("🚀 СЕРВЕР ЧАТУ ЗАПУЩЕНО");
            WriteLine("Очікування підключень...");
            WriteLine("========================================\n");
            ResetColor();

            while (true)
            {
                TcpClient client = await listener.AcceptTcpClientAsync();

                for (int i = 0; i < clients.Length; i++)
                {
                    if (clients[i] == null)
                    {
                        clients[i] = client;
                        Task.Run(() => HandleClient(client, i));
                        break;
                    }
                }
            }
        }

        static async Task HandleClient(TcpClient client, int index)
        {
            NetworkStream stream = client.GetStream();
            byte[] buffer = new byte[1024];

            try
            {
                while (true)
                {
                    int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length);
                    if (bytesRead == 0) break;

                    string message = Encoding.UTF8.GetString(buffer, 0, bytesRead);

                    ForegroundColor = ConsoleColor.Yellow;
                    WriteLine($"[{DateTime.Now:HH:mm}] {message}");
                    ResetColor();

                    byte[] data = Encoding.UTF8.GetBytes(message);
                    for (int i = 0; i < clients.Length; i++)
                    {
                        if (clients[i] != null && clients[i].Connected)
                        {
                            try { clients[i].GetStream().Write(data, 0, data.Length); } catch { }
                        }
                    }
                }
            }
            catch { }
            finally
            {
                clients[index] = null;
                ForegroundColor = ConsoleColor.Red;
                WriteLine($"User dissconect");
                ResetColor();
                client.Close();
            }
        }
    }
}