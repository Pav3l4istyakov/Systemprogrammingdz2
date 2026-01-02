using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace Systemprogrammingdz2
{
    internal sealed class Udps : IDisposable
    {
        private readonly UdpClient _udpClient;
        private bool _isRunning;

        public event EventHandler<string>? OnUserEventReceived;

        public Udps(int port)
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
}
