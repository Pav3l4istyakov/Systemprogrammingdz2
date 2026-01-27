using System.Net.Sockets;
using System.Net;
using System.Text;

namespace Systemprogrammingdz2
{
    public class TcpClient
    {
        private readonly string _serverIp = "127.0.0.1";
        private readonly int _tcpPort = 8080;
        private readonly int _udpPort = 8081;
        private UdpClient _udpClient;

        public void Connect()
        {
            _udpClient = new UdpClient(new IPEndPoint(IPAddress.Loopback, 0));

            using (var tcpClient = new System.Net.Sockets.TcpClient(_serverIp, _tcpPort))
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
                    _udpClient?.Dispose();
                    Console.WriteLine("Соединение закрыто.");
                }
            }
        }

        private void NotifyServer(string status)
        {
            var username = Environment.UserName;
            var notification = $"{username}: {status}";
            var data = Encoding.UTF8.GetBytes(notification);
            _udpClient.Send(data, data.Length, new IPEndPoint(IPAddress.Parse(_serverIp), _udpPort));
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
}

namespace TcpServer
{
    public class TcpServer
    {
        private readonly int _tcpPort = 8080;
        private readonly int _udpPort = 8081;
        private readonly List<Tuple<string, NetworkStream>> _clients;
        private UdpHandler _udpHandler;

        public TcpServer()
        {
            _clients = new List<Tuple<string, NetworkStream>>();
            _udpHandler = new UdpHandler(_udpPort);
            _udpHandler.OnUserEventReceived += HandleUserEvent;
        }

        public void Start()
        {
            var listener = new TcpListener(IPAddress.Any, _tcpPort);
            listener.Start();
            Console.WriteLine("Сервер запущен. Ожидание клиента...");

            _udpHandler.StartAsync().Wait();

            while (true)
            {
                using var client = listener.AcceptTcpClient();
                Console.WriteLine("Клиент подключён.");

                var stream = client.GetStream();
                AddClient(client.Client.RemoteEndPoint.Address.ToString(), stream);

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

        private void HandleUserEvent(object sender, string e)
        {
            lock (_clients)
            {
                foreach (var tuple in _clients)
                {
                    SendMessage(tuple.Item2, e);
                }
            }
        }

        private void AddClient(string address, NetworkStream stream)
        {
            lock (_clients)
            {
                _clients.Add(Tuple.Create(address, stream));
            }
        }

        private void RemoveClient(NetworkStream stream)
        {
            lock (_clients)
            {
                _clients.RemoveAll(c => ReferenceEquals(c.Item2, stream));
            }
        }

        private void SendMessageToAllClients(string message)
        {
            lock (_clients)
            {
                foreach (var tuple in _clients)
                {
                    SendMessage(tuple.Item2, message);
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
}

internal sealed class UdpHandler : IDisposable
{
    private readonly UdpClient _udpClient;
    private bool _isRunning;

    public event EventHandler<string>? OnUserEventReceived;

    public UdpHandler(int port)
    {
        _udpClient = new UdpClient(port);
        _isRunning = true;
    }

    public async Task StartAsync()
    {
        await Task.Run(() =>
        {
            while (_isRunning)
            {
                try
                {
                    IPEndPoint remoteEP = new IPEndPoint(IPAddress.Any, 0);
                    var receivedData = _udpClient.Receive(ref remoteEP);
                    var message = Encoding.UTF8.GetString(receivedData);
                    OnUserEventReceived?.Invoke(this, message);
                }
                catch (SocketException se)
                {
                    Console.WriteLine($"UDP error: {se.Message}");
                }
            }
        });
    }

    public void Stop()
    {
        _isRunning = false;
        _udpClient.Close();
    }

    public void Dispose() => Stop();
}

internal class Program
{
    static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        if (args.Length > 0 && args[0].Equals("server"))
        {
                var server = new TcpServer();
                server.StartAsync().GetAwaiter().GetResult();
        }
        else
        {
                var client = new TcpClient();
            client.Connect();
        }
    }
}
}

