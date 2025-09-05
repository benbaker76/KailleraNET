using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Interop;
using System.Net;
using System.Threading;
using System.ComponentModel;

using log4net;

using KailleraClient.Util;
using KailleraClient.Views;
using KailleraClient.Hotkeys;

using KailleraNET;

namespace KailleraClient
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {

        private IPAddress _ipAddress;
        private int _port;
        private bool _selectedServerFromList;
        private static HotKeyHost _hotkeyHost;


        private ServerListView _serverListView;

        private KailleraWindowManager _kailleraWindowManager = KailleraWindowManager.GetInstance();
        private SettingsManager _settingsManager = SettingsManager.GetInstance();

        public static HotKeyHost getHotkey()
        {
            return _hotkeyHost;
        }

        public MainWindow()
        {
            InitializeComponent();
            AddServersToComboBox();
            AddUsernamesToComboBox();
            Loaded += AssignHotkeys;
            Closed += new EventHandler(MainWindow_Closed);
        }

        private void AssignHotkeys(object sender, RoutedEventArgs e)
        {
            _hotkeyHost = new HotKeyHost((HwndSource)HwndSource.FromVisual(this));
            _hotkeyHost.AddHotKey(new ShowUserListHotkey("ShowUserListHotkey", Key.U, ModifierKeys.Control | ModifierKeys.Shift, true));
            _hotkeyHost.AddHotKey(new ShowServerChatHotkey("ShowServerChatHotkey", Key.S, ModifierKeys.Shift | ModifierKeys.Control, true));
            _hotkeyHost.AddHotKey(new ShowGameListHotkey("ShowGameListHotkey", Key.G, ModifierKeys.Shift | ModifierKeys.Control, true));
            _hotkeyHost.AddHotKey(new BeginDisconnectHotkey("BeginDisconnectHotkey", Key.D, ModifierKeys.Control | ModifierKeys.Shift, true));
            _hotkeyHost.AddHotKey(new MinimizeAllWindowsHotkey("MinimizeAllWindowsHotkey", Key.M, ModifierKeys.Shift | ModifierKeys.Control, true));

        }

        private void MainWindow_Closed(object sender, EventArgs e)
        {
            Application.Current.Shutdown(0);
        }

        /// <summary>
        /// Populates the username combobox with usernames
        /// </summary>
        private void AddUsernamesToComboBox()
        {
            foreach (String name in _settingsManager.GetUsernames())
                UsernameBox.Items.Add(name);

            if (!UsernameBox.Items.IsEmpty)
                UsernameBox.Text = UsernameBox.Items[0].ToString();
        }

        /// <summary>
        /// Populates the server combobox with server names
        /// </summary>
        private void AddServersToComboBox()
        {
            foreach (KeyValuePair<string, string> entry in _settingsManager.GetServers())
                ServerBox.Items.Add(entry.Key + "," + entry.Value);

            ServerBox.Text = ServerBox.Items[0].ToString();
        }

        private void ConnectButton_Click(object sender, RoutedEventArgs e)
        {
            string username = UsernameBox.Text;

            if (username.Equals(""))
            {
                MessageBox.Show("Error - You must enter a username.", "Please enter a username.");
                return;
            }

            try
            {
                ParseIPString(ref _ipAddress, ref _port, ServerBox.Text);

                if (_ipAddress == null)
                {
                    throw new ArgumentException();
                }
            }
            catch (Exception)
            {
                MessageBox.Show("Error - cannot read ip address.  Format is <name>,<ip>:<port>.", "IP Error");
                return;
            }

            _settingsManager.AddUsername(username);
            /*
                ChatWindow wind = new ChatWindow();
                wind.Closed += connectionClosed;
                wind.Show();
                wind.Start(ip, port, username);
             */
            this.Visibility = Visibility.Hidden;

            _kailleraWindowManager.BeginNewConnection(_ipAddress, _port, username);
            _kailleraWindowManager.ConnectionFailed += (s, e) => Application.Current.Dispatcher.BeginInvoke(new Action(() => Show()));
            _kailleraWindowManager.ConnectionFailed += (s, e) => Application.Current.Dispatcher.BeginInvoke(new Action(() => _kailleraWindowManager.CloseAllWindows()));

            this.Hide();
        }

        /// <summary>
        /// Sets the correct ip and port - iterates first through saved servers and then tries
        /// to parse text directly
        /// </summary>
        /// <param name="ip">ip to set</param>
        /// <param name="port">port to set</param>
        /// <param name="text">text to parse</param>
        private void ParseIPString(ref IPAddress ip, ref int port, string text)
        {
            bool shouldSplit = false;
            string searchText = text;

            if (text.Contains(','))
            {
                searchText = text.Split(',')[0];
                shouldSplit = true;
            }

            foreach (var entry in _settingsManager.GetServers())
            {
                if (searchText.Equals(entry.Key))
                {
                    string[] ipPort = entry.Value.Split(':');
                    IPAddress.TryParse(ipPort[0], out ip);
                    int.TryParse(ipPort[1], out port);
                    return;
                }
            }

            if (shouldSplit)
                searchText = text.Split(',')[1];

            //Directly entered ip:port
            string[] args = searchText.Split(':');
            IPAddress.TryParse(args[0], out ip);
            int.TryParse(args[1], out port);
            if (!_selectedServerFromList)
                _settingsManager.AddServer("Server", searchText);
            _selectedServerFromList = false;
        }

        private void ConnectionClosed(object sender, EventArgs e)
        {
            this.Visibility = Visibility.Visible;
        }

        private void ServerListButton_Click(object sender, RoutedEventArgs e)
        {
            _serverListView = new ServerListView();
            _serverListView.ChooseServer += AddAndSelectServer;
            _serverListView.Begin();
        }

        public void AddAndSelectServer(Server curr)
        {
            _selectedServerFromList = true;
            _settingsManager.AddServer(curr.Name, curr.IpAddress.ToString() + ":" + curr.Port.ToString());
            ServerBox.Text = curr.Name + "," + curr.IpAddress.ToString() + ":" + curr.Port.ToString();
            _serverListView = null;
        }
    }
}
