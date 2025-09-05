using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Collections.ObjectModel;
using System.Windows.Threading;
using System.Windows.Documents;
using KailleraClient.Util;
using System.Windows;
using System.Windows.Controls;
using System.Net;

using KailleraNET;

namespace KailleraClient.Views
{
    public class ChatViewModel
    {
        public ChatWindow ChatWindow;

        private ObservableCollection<User> _displayUsers = new ObservableCollection<User>();
        private IPAddress _ipAddress;

        public delegate void WinClosedDelegate(object sender, EventArgs e);

        public WinClosedDelegate WinClosed = delegate { };

        public delegate void LeaveGameDelegate(int gameNum);
        public LeaveGameDelegate LeaveGame;

        public delegate void GameChatDelegate(int gamenum, string text);
        public GameChatDelegate SendGameChat;

        public delegate void AddBuddyListDelegate(User user);
        public AddBuddyListDelegate AddBuddyList;

        //Delegate to update the users - stupid implementation
        private delegate void UpUsersDelegate(List<User> u);
        private FlowDocument _flowDocument = new FlowDocument();

        //zero for main chat
        public int GameNumber;

        //UI delegate that calls UI method
        public delegate void UpdateGUIDelegate(GUIBundle bundle);
        public UpdateGUIDelegate UpdateGUI;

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

        public ChatViewModel(int gameNum, KailleraWindowManager mgr, Game game = null)
        {
            ChatWindow = new ChatWindow();
            GameNumber = gameNum;
            ChatWindow.UserUp += UpdateUsers;
            UpdateGUI += ChatWindow.WindowUpdate;
            ChatWindow.UserListBox.ItemsSource = DisplayUsers;
            ChatWindow.AddBuddyList += AddBuddy;

            ChatWindow.Logger = ChatLogger.GetLog(game);

            //Set small line height to avoid large line breaks
            Paragraph paragraph = ChatWindow.ChatTextBox.Document.Blocks.FirstBlock as Paragraph;
            paragraph.LineHeight = 1;
            ChatWindow.MessageTextBox.KeyDown += Chat_SendMessageIfEnter;

            ChatWindow.Closed += (object sender, EventArgs e) => WinClosed(sender, e);

            ChatWindow.GameNumber = gameNum;

            //If this is a game chat, we want to leave the game upon window close
            if (gameNum != 0)
            {
                ChatWindow.Closed += BeginLeaveGame;
                ChatWindow.Title = game.Name;
            }
            ChatWindow.Show();

            //Make this the active window in the tray manager
            KailleraTrayManager.Instance.AddActiveWindow(ChatWindow);
        }

        private void BeginLeaveGame(object sender, EventArgs e)
        {
            LeaveGame(GameNumber);
        }

        private void UpdateUsers(List<User> u)
        {
            DisplayUsers.Clear();
            foreach (User user in u)
            {
                DisplayUsers.Add(user);
            }
        }

        /// <summary>
        /// Closes the window and fires leave game event
        /// </summary>
        public void CloseWindow()
        {
            ChatWindow.Close();
        }

        /// <summary>
        /// Sends message to server
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        public void Chat_SendMessageIfEnter(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key != System.Windows.Input.Key.Enter) return;
            e.Handled = true;
            TextBox c = (TextBox)sender;
            string textMessage = c.Text;
            c.Text = null;
            if (String.IsNullOrEmpty(textMessage)) return;
            SendGameChat(GameNumber, textMessage);
        }

        public void AddBuddy(User user)
        {
            if (AddBuddyList != null)
                AddBuddyList(user);
        }
    }
}
