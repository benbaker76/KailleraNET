using log4net;
using log4net;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using static System.Net.WebRequestMethods;

namespace KailleraNET
{
    /// <summary>
    /// Represents a server entry in the master list
    /// </summary>
    public class Server
    {
        public string Name { get; set; }
        public int Users { get; set; }

        [Browsable(false)]
        public string Host { get; set; }
        public IPAddress IpAddress { get; set; }
        public int Port { get; set; }
        public int NumGames { get; set; }
        public string Version { get; set; }
        public string Location { get; set; }

        public override string ToString()
        {
            return Name + " " + Host + " " + IpAddress.ToString() + " " + Users.ToString() + " " + NumGames.ToString() + " " + " " + Version + " " + Location;
        }

        /// <summary>
        /// Resolves the host name to an IP address.
        /// </summary>
        /// <param name="host"></param>
        /// <returns></returns>
        private static IPAddress? ResolveIp(string host)
        {
            if (IPAddress.TryParse(host, out var ipAddress))
                return ipAddress;

            try
            {
                return Dns.GetHostAddresses(host)
                          .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork);
            }
            catch (SocketException)
            {
                return null;
            }
        }

        /// <summary>
        /// Fetches the list of servers and adds them to serverView's server collection
        /// </summary>
        public static List<Server> GetServers()
        {
            HttpClient http = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(10)
            };

            const string url = "http://kaillera.com/raw_server_list2.php?version=0.9";
            var servers = new List<Server>();

            // Synchronous block (beware of calling this on the UI thread)
            var response = http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead)
                                .GetAwaiter().GetResult();
            response.EnsureSuccessStatusCode();

            using var stream = response.Content.ReadAsStream();
            using var reader = new StreamReader(stream);

            while (true)
            {
                string name = reader.ReadLine();

                if (name == null)
                    break;

                string infoLine = reader.ReadLine();
                if (infoLine == null)
                    break;

                try
                {
                    var servInfo = infoLine.Split(';');
                    var ipPort = servInfo[0].Split(':');

                    string host = "";
                    int port = int.Parse(ipPort[1]);
                    IPAddress? ipAddress = null;

                    if (!IPAddress.TryParse(ipPort[0], out ipAddress))
                    {
                        host = ipPort[0];
                        ipAddress = ResolveIp(ipPort[0]);
                    }

                    var server = new Server
                    {
                        Name = name,
                        IpAddress = ipAddress,
                        Host = host,
                        Port = int.Parse(ipPort[1]),
                        Users = int.Parse(servInfo[1].Split('/')[0]),
                        NumGames = int.Parse(servInfo[2]),
                        Version = servInfo[3],
                        Location = servInfo[4]
                    };

                    servers.Add(server);
                }
                catch
                {
                }
            }

            return servers;
        }
    }
}
