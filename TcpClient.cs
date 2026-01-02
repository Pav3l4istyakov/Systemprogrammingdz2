using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace Systemprogrammingdz2
{
    internal class TcpClient
    {
        private readonly string ServerIp = "127.0.0.1";
        private readonly int TcpPort = 8080;
        private readonly int UdpPort = 8081;
        private UdpClient udpClient;

        public void Connect()
        {
            udpClient = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));

            using (var tcpClient = new System.Net.Sockets.TcpClient(ServerIp, TcpPort))
            {
                try
                {
                    var stream = tcpClient.GetStream();
                    NotifyServer("ONLINE");

                    Console.WriteLine("Подключено к серверу. Введите сообщение (или 'exit' для выхода):");

                    while (true)
                    {
                        string input = Console.ReadLine();
                        if (input.Equals("exit", StringComparison.OrdinalIgnoreCase)) break;

                        SendMessage(stream, input);
                        string response = ReceiveMessage(stream);
                        if (string.IsNullOrEmpty(response)) break;

                        Console.WriteLine($"Ответ сервера: {response}");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Ошибка: {ex.Message}");
                }
                finally
                {
                    NotifyServer("OFFLINE");
                    tcpClient.Close();
                    udpClient.Dispose();
                    Console.WriteLine("Соединение закрыто.");
                }
            }
        }

       
        private void NotifyServer(string status)
        {
            var username = Environment.UserName;
            var notification = $"{username}: {status}";
            var data = Encoding.UTF8.GetBytes(notification);
            udpClient.Send(data, data.Length, new IPEndPoint(IPAddress.Parse(ServerIp), UdpPort));
        }

        
        private void SendMessage(NetworkStream stream, string message)
        {
            byte[] messageBytes = Encoding.UTF8.GetBytes(message);
            byte[] lengthPrefix = BitConverter.GetBytes(messageBytes.Length);

            stream.Write(lengthPrefix, 0, 4); 
            stream.Write(messageBytes, 0, messageBytes.Length); 
        }

        
        private string ReceiveMessage(NetworkStream stream)
        {
            byte[] lengthBuffer = new byte[4]; 
            int bytesRead = 0;
            while (bytesRead < 4)
            {
                int result = stream.Read(lengthBuffer, bytesRead, 4 - bytesRead);
                if (result == 0) return null;
                bytesRead += result;
            }

            int messageLength = BitConverter.ToInt32(lengthBuffer, 0);
            if (messageLength <= 0 || messageLength > 10 * 1024 * 1024)
            {
                throw new InvalidOperationException("Некорректная длина сообщения.");
            }

            byte[] messageBuffer = new byte[messageLength];
            bytesRead = 0;
            while (bytesRead < messageLength)
            {
                int result = stream.Read(messageBuffer, bytesRead, messageLength - bytesRead);
                if (result == 0) return null;
                bytesRead += result;
            }

            return Encoding.UTF8.GetString(messageBuffer);
        }
    }
}

