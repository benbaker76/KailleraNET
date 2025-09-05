using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Collections.ObjectModel;
using System.Windows;
using KailleraClient.Util;
using KailleraClient.Windows;

using KailleraNET;

namespace KailleraClient.Views
{
    /// <summary>
    /// View model for the server list 
    /// </summary>
    public class ServerListView
    {
        /// <summary>
        /// Delegate that executes when a server is chosen
        /// </summary>
        /// <param name="e"></param>
        public delegate void serverChosen(Server e);

        public serverChosen ChooseServer;

        private ObservableCollection<Server> _servers = new ObservableCollection<Server>();

        public ObservableCollection<Server> Servers
        {
            get
            {
                return _servers;
            }
        }

        private ServerListWindow _serverListWindow { get; set; }
        private MasterServerList _masterServerList { get; set; }

        /// <summary>
        /// Creates and fetches master server list and shows window
        /// </summary>
        public ServerListView()
        {
            _serverListWindow = new ServerListWindow();
            _serverListWindow.DataContext = _servers;
            _serverListWindow.ServerListGrid.ItemsSource = Servers;
            _serverListWindow.SelectButton.Click += SelectButton_Clicked;
            _serverListWindow.CloseButton.Click += CloseButton_Clicked;
        }

        public void Begin()
        {
            _masterServerList = new MasterServerList();

            _masterServerList.AddServers += (sender, server) =>
            {
                _servers.Add(server);
            };

            _masterServerList.FetchServers();
            _serverListWindow.ShowDialog();
        }

        /// <summary>
        /// Event handler for button click - fires server chosen event
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void SelectButton_Clicked(object sender, RoutedEventArgs e)
        {
            Server selected = (Server)_serverListWindow.ServerListGrid.SelectedItem;

            if (selected == null)
                return;

            ChooseServer(selected);
        }

        private void CloseButton_Clicked(object sender, RoutedEventArgs e)
        {
            _serverListWindow.Close();
        }

    }
}
