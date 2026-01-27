using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace Systemprogrammingdz2
{
    public class TcpServer
    {
        private int TcpPort = 8080;
        private int UdpPort = 8081;
        private  List<(string Address, NetworkStream Stream)> Clients;
        private UdpHandler UdpHandler;

        public TcpServer()
        {
            Clients = new List<(string, NetworkStream)>();
            UdpHandler = new UdpHandler(UdpPort);
            UdpHandler.OnUserEventReceived += HandleUserEvent;
        }

        public async Task StartAsync()
        {
            await UdpHandler.StartAsync();

            var Listener = new TcpListener(IPAddress.Any, TcpPort);
            Listener.Start();
            Console.WriteLine("Сервер запущен. Ожидание клиентов...");

            while (true)
            {
                using var Client = await Listener.AcceptTcpClientAsync();
                Console.WriteLine("Клиент подключился.");
                var Stream = Client.GetStream();
                var RemoteEndpoint = (IPEndPoint)
                Client.Client.RemoteEndPoint;
                AddClient(RemoteEndpoint, Stream);
                Task.Run(() => ProcessClient(Stream));
            }
        }

        private void ProcessClient(NetworkStream Stream)
        {
            try
            {
                while (true)
                {
                    string Message = ReceiveMessage(Stream);
                    if (string.IsNullOrEmpty(Message))
                    {
                        break;
                    }

                    string Response = $"Сервер получил: {Message}";
                    SendMessageToAllClients(Response);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }
            finally
            {
                RemoveClient(Stream);
            }
        }

        private void HandleUserEvent(object Sender, string EventData)
        {
            lock (Clients)
            {
                foreach (var Client in Clients)
                {
                    SendMessage(Client.Stream, EventData);
                }
            }
        }

        private void AddClient(IPEndPoint Endpoint, NetworkStream Stream)
        {
            lock (Clients)
            {
                Clients.Add((Endpoint.Address.ToString(), Stream));
            }
        }

        private void RemoveClient(NetworkStream Stream)
        {
            lock (Clients)
            {
                Clients.RemoveAll(c => ReferenceEquals(c.Stream, Stream));
            }
        }

        private void SendMessageToAllClients(string Message)
        {
            lock (Clients)
            {
                foreach (var Client in Clients)
                {
                    SendMessage(Client.Stream, Message);
                }
            }
        }

        private string ReceiveMessage(NetworkStream stream)
        {
            byte[] LengthBuffer = new byte[4];
            int BytesRead = 0;
            while (BytesRead < 4)
            {
                int Result = stream.Read(LengthBuffer, BytesRead, 4 - ytesRead);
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

        private void SendMessage(NetworkStream stream, string message)
        {
            byte[] messageBytes = Encoding.UTF8.GetBytes(message);
            byte[] lengthPrefix = BitConverter.GetBytes(messageBytes.Length);

            stream.Write(lengthPrefix, 0, 4);
            stream.Write(messageBytes, 0, messageBytes.Length);
        }
    }

    internal class UdpHandler : IDisposable
    {
        private readonly int port;
        private UdpClient udpClient;
        public event EventHandler<string> OnUserEventReceived;

        public UdpHandler(int port)
        {
            this.port = port;
        }

        public async Task StartAsync()
        {
            udpClient = new UdpClient(port);
            while (true)
            {
                var receivedResult = await udpClient.ReceiveAsync();
                var data = Encoding.UTF8.GetString(receivedResult.Buffer);
                OnUserEventReceived?.Invoke(this, data);
            }
        }

        public void Dispose()
        {
            udpClient?.Dispose();
        }
    }
}


