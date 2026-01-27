using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace Systemprogrammingdz2
{
    public class TcpClient
    {
        private string ServerIp = "127.0.0.1";
        private int TcpPort = 8080;
        private int UdpPort = 8081;
        private UdpClient UdpClient;

        public void Connect()
        {
            UdpClient = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));
            using (var TcpClient = new System.Net.Sockets.TcpClient(ServerIp, TcpPort))
            {
                try
                {
                    var Stream = TcpClient.GetStream();
                    NotifyServer("ONLINE");

                    Console.WriteLine("Подключено к серверу. Введите сообщение (или 'exit' для выхода):");

                    while (true)
                    {
                        string input = Console.ReadLine();
                        if (input.Equals("exit", StringComparison.OrdinalIgnoreCase))

                        SendMessage(Stream, input);
                        string response = ReceiveMessage(Stream);
                        if (string.IsNullOrEmpty(response))
                        {
                            break;
                        }
                        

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
                    TcpClient.Close();
                    UdpClient.Dispose();
                    Console.WriteLine("Соединение закрыто.");
                }
            }
        }

       
        private void NotifyServer(string Status)
        {
            var Username = Environment.UserName;
            var Notification = $"{Username}: {Status}";
            var Data = Encoding.UTF8.GetBytes(Notification);
            UdpClient.Send(Data, Data.Length, new IPEndPoint(IPAddress.Parse(ServerIp), UdpPort));
        }

        
        private void SendMessage(NetworkStream Stream, string Message)
        {
            byte[] MessageBytes = Encoding.UTF8.GetBytes(Message);
            byte[] LengthPrefix = BitConverter.GetBytes(MessageBytes.Length);

            Stream.Write(LengthPrefix, 0, 4); 
            Stream.Write(MessageBytes, 0, MessageBytes.Length); 
        }

        
        private string ReceiveMessage(NetworkStream Stream)
        {
            byte[] LengthBuffer = new byte[4]; 
            int BytesRead = 0;
            while (BytesRead < 4)
            {
                int Result = Stream.Read(LengthBuffer, BytesRead, 4 - BytesRead);
                if (Result == 0)
                {
                    return null;
                } 
                BytesRead += Result;
            }

            int MessageLength = BitConverter.ToInt32(LengthBuffer, 0);
            if (MessageLength <= 0 || MessageLength > 10 * 1024 * 1024)
            {
                throw new InvalidOperationException("Некорректная длина сообщения.");
            }

            byte[] MessageBuffer = new byte[MessageLength];
            BytesRead = 0;
            while (BytesRead < MessageLength)
            {
                int Result = Stream.Read(MessageBuffer, BytesRead, MessageLength - BytesRead);
                if (Result == 0) {
                    return null;
                }
                BytesRead += Result;
            }

            return Encoding.UTF8.GetString(MessageBuffer);
        }
    }
}

