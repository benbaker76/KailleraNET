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
using System.Windows.Threading;

using KailleraNET;

namespace KailleraClient.Windows
{
    /// <summary>
    /// Interaction logic for UsersWindow.xaml
    /// </summary>
    public partial class UserListWindow : Window
    {
        public delegate void AddBuddyListDelegate(User user);
        public AddBuddyListDelegate AddBuddyList;

        public delegate void SendPMDelegate(User user, string text);
        public SendPMDelegate SendPM;

        public delegate void DisconnectEventDelegate();
        public DisconnectEventDelegate DisconnectEvent;

        public UserListWindow()
        {
            InitializeComponent();
            Closing += Window_Closing;
        }

        private void BeginDisconnect(object sender, RoutedEventArgs e)
        {
            if (DisconnectEvent != null)
            {
                DisconnectEvent();
            }
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
        }

        private void AddToBuddyList(object sender, EventArgs e)
        {
            if (AddBuddyList != null && UserListBox.SelectedItem != null)
            {
                AddBuddyList((User)UserListBox.SelectedItem);
            }
        }

        /// <summary>
        /// Sends a private message to a user
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        internal void SendPMs(object sender, EventArgs e)
        {
            if (SendPM != null && UserListBox.SelectedItems.Count != 0)
            {
                StringBuilder stringBuilder = new StringBuilder();

                foreach (var user in UserListBox.SelectedItems)
                    stringBuilder.AppendLine(user.ToString() + " ");

                string text = Microsoft.VisualBasic.Interaction.InputBox($"Please Enter Your Message to: {stringBuilder}", "Private Message", "", 100, 100);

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
                Visibility = System.Windows.Visibility.Hidden;
                return null;
            }, null);

            //Do not close application
            e.Cancel = true;
        }
    }
}
