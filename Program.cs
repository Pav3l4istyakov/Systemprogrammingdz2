using System.Net.Sockets;
using System.Net;
using System.Text;

namespace Systemprogrammingdz2
{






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

