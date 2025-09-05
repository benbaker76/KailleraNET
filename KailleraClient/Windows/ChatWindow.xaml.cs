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
using System.Windows.Shapes;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Threading;
using System.Windows.Threading;
using System.Net;

using KailleraClient.Util;

using KailleraNET;

namespace KailleraClient
{
    /// <summary>
    /// Interaction logic for Window1.xaml
    /// </summary>
    public partial class ChatWindow : Window
    {
        //Delegate to update the users - stupid implementation
        public delegate void UserUpDelegate(List<User> u);
        public UserUpDelegate UserUp;
        private FlowDocument _flowDocument = new FlowDocument();

        //UI delegate that calls UI method
        public delegate void UpdateGUIDelegate(GUIBundle bundle);
        public UpdateGUIDelegate UpdateGUI;

        /// <summary>
        /// Adds the user to the buddy list
        /// </summary>
        /// <param name="user"></param>
        public delegate void AddBuddyListDelegate(User user);
        public AddBuddyListDelegate AddBuddyList;

        public delegate void SendPMDelegate(User user, string text);
        public SendPMDelegate SendPM;

        private ObservableCollection<User> _displayUsers = new ObservableCollection<User>();
        //private IPAddress _ipAddress;
        //private int _port;
        //private string _username;

        //zero for main chat
        public int GameNumber;

        public ChatLogger Logger;

        private ObservableCollection<User> DisplayUsers
        {
            get
            {
                return _displayUsers;
            }
            set
            {
                value = _displayUsers;
            }
        }

        public ChatWindow()
        {

            UpdateGUI += WindowUpdate;
            InitializeComponent();
            Closing += Window_Closing;

            ChatTextBox.IsDocumentEnabled = true;
        }

        /// <summary>
        /// Updates the window - calls dispatcher so correct thread is invoked
        /// </summary>
        /// <param name="bundle"></param>
        public void WindowUpdate(GUIBundle bundle)
        {
            if (bundle.Users != null)
                UserListBox.Dispatcher.Invoke(UserUp, bundle.Users.Users);

            if (bundle.ChatText != null)
            {
                Dispatcher.BeginInvoke((Action)(() =>
                {
                    //The message will not appear if ignored
                    if (SettingsManager.GetInstance().IsIgnored(bundle.TargetUserString))
                        return;

                    //Stupid text coloring!  Better way to do this using flow documents?

                    Random rand = new Random();

                    var dateText = new TextRange(ChatTextBox.Document.ContentEnd, ChatTextBox.Document.ContentEnd);

                    dateText.Text = $"({DateTime.Now.ToShortTimeString()}) ";

                    dateText.ApplyPropertyValue(TextElement.ForegroundProperty, ColorUtil.TxtColors[0]);
                    dateText.ApplyPropertyValue(TextElement.FontWeightProperty, FontWeights.Normal);

                    TextRange username = new TextRange(ChatTextBox.Document.ContentEnd, ChatTextBox.Document.ContentEnd);

                    username.Text = bundle.TargetUserString;

                    var randColor = ColorUtil.TxtColors[rand.Next(0, ColorUtil.TxtColors.Count)];

                    username.ApplyPropertyValue(TextElement.ForegroundProperty, randColor);
                    username.ApplyPropertyValue(TextElement.FontWeightProperty, FontWeights.Bold);

                    var chatText = new TextRange(ChatTextBox.Document.ContentEnd, ChatTextBox.Document.ContentEnd);

                    chatText.Text = $": {bundle.ChatText}" + Environment.NewLine;

                    chatText.ApplyPropertyValue(TextElement.ForegroundProperty, ColorUtil.TxtColors[0]);
                    chatText.ApplyPropertyValue(TextElement.FontWeightProperty, FontWeights.Normal);

                    Logger.LogChat($"{bundle.TargetUserString} - {bundle.ChatText}");

                    //We only want the textbox to autoscroll when the scrollbar is at the bottom, otherwise no autoscroll
                    //Code adopted from MSDN: http://social.msdn.microsoft.com/Forums/en-AU/wpf/thread/25a08bda-dc5e-4689-a6b0-7d4d78aff06b

                    //Get vertical scroll position
                    double verticalOffset = ChatTextBox.VerticalOffset;

                    //Get vertical size of scrollable content area
                    double viewportHeight = ChatTextBox.ViewportHeight;

                    //Get vertical size of visible content area
                    double extentHeight = ChatTextBox.ExtentHeight;

                    if (verticalOffset != 0)
                    {
                        if (verticalOffset + viewportHeight == extentHeight)
                        {
                            // ChatTextBox.Focus();
                            ChatTextBox.ScrollToEnd();
                            // MessageTextBox.Focus();
                        }
                    }
                }
                ));
            }
            if (bundle.MOTDText != null)
            {
                Dispatcher.BeginInvoke((Action)(() => {

                    var motd = new TextRange(ChatTextBox.Document.ContentEnd, ChatTextBox.Document.ContentEnd);

                    motd.Text = $"({DateTime.Now.ToShortTimeString()}) {bundle.MOTDText}" + Environment.NewLine;

                    motd.ApplyPropertyValue(TextElement.ForegroundProperty, ColorUtil.TxtColors[0]);
                    motd.ApplyPropertyValue(TextElement.FontWeightProperty, FontWeights.Bold);

                    //We only want the textbox to autoscroll when the scrollbar is at the bottom, otherwise no autoscroll
                    //Code adopted from MSDN: http://social.msdn.microsoft.com/Forums/en-AU/wpf/thread/25a08bda-dc5e-4689-a6b0-7d4d78aff06b

                    //Get vertical scroll position
                    double verticalOffset = ChatTextBox.VerticalOffset;

                    //Get vertical size of scrollable content area
                    double viewportHeight = ChatTextBox.ViewportHeight;

                    //Get vertical size of visible content area
                    double extentHeight = ChatTextBox.ExtentHeight;

                    if (verticalOffset != 0)
                    {
                        if (verticalOffset + viewportHeight == extentHeight)
                        {
                            //ChatTextBox.Focus();
                            ChatTextBox.ScrollToEnd();
                            //textBox1.Focus();
                        }
                    }
                }
                    ));
            }
        }

        private void UpdateUsers(List<User> userList)
        {
            DisplayUsers.Clear();

            foreach (User user in userList)
                DisplayUsers.Add(user);
        }

        private void ConnectionClosed()
        {
            this.Close();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
        }

        private void UserListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
        }

        private void ChatTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
        }

        private void MessageTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
        }

        private void AddToBuddyList(object sender, EventArgs e)
        {
            if (AddBuddyList != null && UserListBox.SelectedItems != null)
            {
                foreach (var item in UserListBox.SelectedItems)
                    AddBuddyList((User)item);
            }
        }

        /// <summary>
        /// Sends a private message to a user
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void SendPMs(object sender, EventArgs e)
        {
            if (SendPM != null && UserListBox.SelectedItems != null)
            {
                string text = Microsoft.VisualBasic.Interaction.InputBox("Please Enter Your Message", "Message", "", 100, 100);
                
                if (String.IsNullOrWhiteSpace(text))
                    return;
                
                foreach (var item in UserListBox.SelectedItems)
                    SendPM((User)item, text);
            }
        }

        /// <summary>
        /// Hides the window and does not close it
        /// Code from: http://balajiramesh.wordpress.com/2008/07/24/hide-a-window-instead-of-closing-it-in-wpf/
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            //Do some stuff here 
            //Hide Window
            Application.Current.Dispatcher.BeginInvoke(DispatcherPriority.Background, (DispatcherOperationCallback)delegate (object o)
            {
                Hide();
                return null;
            }, null);

            //Do not close application
            e.Cancel = true;
        }
    }
}
