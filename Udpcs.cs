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
        private  UdpClient UdpClient;
        private bool Running;

        public event EventHandler<string>? OnUserEventReceived;

        public Udps(int port)
        {
            UdpClient = new UdpClient(port);
            Running = true;
        }

        public async Task StartAsync()
        {
            await Task.Run(() =>
            {
                while (Running)
                {
                    try
                    {
                        IPEndPoint RemoteEP = new IPEndPoint(IPAddress.Any, 0);
                        var receivedData = UdpClient.Receive(ref RemoteEP);
                        var message = Encoding.UTF8.GetString(receivedData);
                        OnUserEventReceived?.Invoke(this, message);
                    }
                    catch (SocketException se)
                    {
                        Console.WriteLine($"UDP ошибка: {se.Message}");
                    }
                }
            });
        }

        public void Stop()
        {
            Running = false;
            UdpClient.Close();
        }

        public void Dispose()
        {
           Stop();
        }
    }
}
