using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using KailleraClient.Windows;
using KailleraClient.Views;
using System.Net;
using System.IO;
using log4net;
using KailleraNET;

namespace KailleraClient.Util
{
    /// <summary>
    /// Receives information from the master server list
    /// </summary>
    class MasterServerList
    {
        public event EventHandler<Server> AddServers;

        private ServerListView _serverView = new ServerListView();
        public static log4net.ILog Log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        /// <summary>
        /// Fetches the list of servers and adds them to serverView's server collection
        /// </summary>
        public void FetchServers()
        {
            List<Server> servers = Server.GetServers();

            foreach (Server server in servers)
                AddServers?.Invoke(this, server);
        }
    }
}
