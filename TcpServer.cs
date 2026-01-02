using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace Systemprogrammingdz2
{
    internal class TcpServer
    {
        private readonly int TcpPort = 8080;
        private readonly int UdpPort = 8081;
        private readonly List<(string Address, NetworkStream Stream)> clients;
        private UdpHandler udpHandler;

        public TcpServer()
        {
            clients = new List<(string, NetworkStream)>();
            udpHandler = new UdpHandler(UdpPort);
            udpHandler.OnUserEventReceived += HandleUserEvent;
        }

        public async Task StartAsync()
        {
            await udpHandler.StartAsync();

            var listener = new TcpListener(IPAddress.Any, TcpPort);
            listener.Start();
            Console.WriteLine("Сервер запущен. Ожидание клиентов...");

            while (true)
            {
                using var client = await listener.AcceptTcpClientAsync();
                Console.WriteLine("Клиент подключился.");

                var stream = client.GetStream();
                var remoteEndpoint = (IPEndPoint)client.Client.RemoteEndPoint;
                AddClient(remoteEndpoint, stream);

                Task.Run(() => ProcessClient(stream));
            }
        }

        private void ProcessClient(NetworkStream stream)
        {
            try
            {
                while (true)
                {
                    string message = ReceiveMessage(stream);
                    if (string.IsNullOrEmpty(message)) break;

                    string response = $"Сервер получил: {message}";
                    SendMessageToAllClients(response);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка: {ex.Message}");
            }
            finally
            {
                RemoveClient(stream);
            }
        }

        private void HandleUserEvent(object sender, string eventData)
        {
            lock (clients)
            {
                foreach (var client in clients)
                {
                    SendMessage(client.Stream, eventData);
                }
            }
        }

        private void AddClient(IPEndPoint endpoint, NetworkStream stream)
        {
            lock (clients)
            {
                clients.Add((endpoint.Address.ToString(), stream));
            }
        }

        private void RemoveClient(NetworkStream stream)
        {
            lock (clients)
            {
                clients.RemoveAll(c => ReferenceEquals(c.Stream, stream));
            }
        }

        private void SendMessageToAllClients(string message)
        {
            lock (clients)
            {
                foreach (var client in clients)
                {
                    SendMessage(client.Stream, message);
                }
            }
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


