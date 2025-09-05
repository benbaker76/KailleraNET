using KailleraClient;
using KailleraClient.Util;
using KailleraClient.ViewModels;
using KailleraClient.Views;
using KailleraClient.Windows;
using KailleraNET;
using log4net;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;
using System.Xml.Linq;
using static KailleraClient.ViewModels.GameListViewModel;
using static KailleraNET.KailleraManager;

namespace KailleraClient
{
    /// <summary>
    /// Maintains references to all windows, and handles all window events
    /// </summary>
    public class KailleraWindowManager
    {
        public static log4net.ILog Log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        private List<ChatViewModel> _chatWindows = new List<ChatViewModel>();
        private List<GameListViewModel> _gameListWindows = new List<GameListViewModel>();

        private UsersViewModel _usersWindow;

        private InputViewModel _inputWindow;

        public event EventHandler ConnectionFailed;

        private readonly int MAINCHAT = 0;

        private KailleraManager _kailleraManager;

        private Mutex _mutex = new Mutex();

        public Game CurrentGame { get { return _kailleraManager?.CurrentGame; } }

        private static KailleraWindowManager _instance;

        public static KailleraWindowManager GetInstance()
        {
            if (_instance != null)
                return _instance;
            else
                return new KailleraWindowManager();
        }

        private KailleraWindowManager()
        {
            _instance = this;
        }

        public void UpdateUserCategories(List<User> users)
        {
            if (users == null)
                return;

            foreach (User user in users)
                UpdateUserCategory(user);
        }

        public void UpdateUserCategory(User user)
        {
            if (SettingsManager.GetInstance().IsBuddy(user.Name))
                user.Category = UserType.Buddy;

            if (SettingsManager.GetInstance().IsIgnored(user.Name))
                user.Category = UserType.Ignored;
        }

        /// <summary>
        /// Updates the chat window with a GUIBundle.  At this point there shouldn't
        /// be more than one window receiving the update, but maybe in the future there will be
        /// </summary>
        /// <param name="guiBundle">The UI update - sent to corresponding window based on game number</param>
        public void UpdateWindow(GUIBundle guiBundle)
        {
            int gameNumber = guiBundle.GameNum;
            _mutex.WaitOne();

            IEnumerable<ChatViewModel> targetWindow = from wind in _chatWindows where wind.GameNumber == gameNumber select wind;

            List<ChatViewModel> newList = new List<ChatViewModel>(targetWindow);
            _mutex.ReleaseMutex();

            foreach (ChatViewModel c in newList)
                c.UpdateGUI(guiBundle);

            if (guiBundle.GameNum == MAINCHAT && guiBundle.Users != null)
                Application.Current.Dispatcher.BeginInvoke(new Action(() => UpdateUsersWindow(guiBundle)));
        }

        /// <summary>
        /// Updates the users window
        /// </summary>
        /// <param name="guiBundle"></param>
        public void UpdateUsersWindow(GUIBundle guiBundle)
        {
            if (_usersWindow != null)
                _usersWindow.UpdateUsers(guiBundle.Users.Users);
        }

        /// <summary>
        /// Begins a connection to the Kaillera server from the connection menu, and opens main chat window
        /// </summary>
        /// <param name="ip"></param>
        /// <param name="port"></param>
        /// <param name="username"></param>
        internal void BeginNewConnection(System.Net.IPAddress ip, int port, string username)
        {
            //Add one chat window - 0 for main server chat
            InitializeServerChatWindow();

            //Initialize user window
            InitializeUsersWindow();

            StartKailleraManager(ip, port, username);

            InitializeGameList();

            InitializeInputWindow();

            StartKailleraThread();
        }

        /// <summary>
        /// Creates a new chat window for the main chat
        /// </summary>
        private void InitializeServerChatWindow()
        {
            ChatViewModel mainWin = new ChatViewModel(MAINCHAT, this);
            mainWin.WinClosed += OnMainChatClosed;
            mainWin.SendGameChat = SendGameChat;
            mainWin.AddBuddyList += AddToBuddyList;
            mainWin.GameNumber = MAINCHAT;

            mainWin.ChatWindow.SendPM += SendPM;

            _chatWindows.Add(mainWin);
        }

        /// <summary>
        /// Initializes the users window
        /// </summary>
        private void InitializeUsersWindow()
        {
            this._usersWindow = new UsersViewModel();
            this._usersWindow.AddBuddyList += AddToBuddyList;
            this._usersWindow.UserListWindow.SendPM += SendPM;
        }

        private void InitializeInputWindow()
        {
            _inputWindow = new InputViewModel(_kailleraManager);
        }

        /// <summary>
        /// Starts the kaillera manager (model) to send and receive network data
        /// </summary>
        private void StartKailleraManager(System.Net.IPAddress ip, int port, string username)
        {
            _kailleraManager = new KailleraManager(ip, port, username);

            _kailleraManager.ServerEvent += KailleraManager_ServerEvent;
            _kailleraManager.UserEvent += KailleraManager_UserEvent;
            _kailleraManager.MessageEvent += KailleraManager_MessageEvent;
            _kailleraManager.GamesChanged += KailleraManager_GamesChanged;
            _kailleraManager.UsersChanged += KailleraManager_UsersChanged;
            _kailleraManager.PlayerReady += KailleraManager_PlayerReady;
            _kailleraManager.GUIEvent += KailleraManager_GUIEvent;
        }

        private void StartKailleraThread()
        {
            Thread thread = new Thread(new ParameterizedThreadStart(_kailleraManager.Start));
            thread.Start(this);
        }

        private void KailleraManager_ServerEvent(object? sender, KailleraServerArgs e)
        {
            switch (e.Event)
            {
                case KailleraServerEvent.ConnectionSuccess:
                    break;
                case KailleraServerEvent.ConnectionFailed:
                    ConnectionFailed?.Invoke(this, EventArgs.Empty);
                    break;
                case KailleraServerEvent.ConnectionClosed:
                    MessageBox.Show("Error Logging Into Server.", "Server Error");
                    break;
            }
        }

        private void KailleraManager_GameEvent(object? sender, KailleraGameArgs e)
        {
            switch (e.Event)
            {
                case KailleraGameEvent.GameCreated:
                    if (e.User.Category == UserType.Buddy)
                    {
                        KailleraTrayManager.Instance.HandleTrayEvent(TrayFlags.PopValues.GameCreated, e.User, e.Game.Name);
                    }
                    break;
                case KailleraGameEvent.GameStarted:
                    Log.Info(GetInstance().KailleraManager.CurrentUser.Name + " Started Game: " + e.Game.Name);
                    break;
                case KailleraGameEvent.GameJoined:
                    Application.Current.Dispatcher.BeginInvoke(new Action(() => JoinGameSuccessDispatched(e.Game)));
                    break;
            }
        }

        private void KailleraManager_UserEvent(object? sender, KailleraUserArgs e)
        {
            switch (e.Event)
            {
                case KailleraUserEvent.JoinedServer:
                    UpdateUserCategory(e.User);

                    if (e.User.Category == UserType.Buddy)
                    {
                        KailleraTrayManager.Instance.HandleTrayEvent(TrayFlags.PopValues.BuddyJoinedServer, e.User);
                    }
                    break;
                case KailleraUserEvent.JoinedGame:
                    if (e.User.Category == UserType.Buddy)
                    {
                        KailleraTrayManager.Instance.HandleTrayEvent(TrayFlags.PopValues.BuddyJoinedGame, e.User);
                    }
                    break;
                case KailleraUserEvent.LeftServer:
                    if (e.User.Category == UserType.Buddy)
                    {
                        KailleraTrayManager.Instance.HandleTrayEvent(TrayFlags.PopValues.BuddyLeftServer, e.User);
                    }
                    break;
                case KailleraUserEvent.LeftGame:
                    if (e.User.Category == UserType.Buddy)
                    {
                        KailleraTrayManager.Instance.HandleTrayEvent(TrayFlags.PopValues.BuddyLeftGame, e.User);
                    }
                    break;
            }
        }

        private void KailleraManager_MessageEvent(object? sender, KailleraMessageArgs e)
        {
            switch (e.Event)
            {
                case KailleraMessageEvent.PmRecieved:
                    SettingsManager.GetInstance().WritePM(DateTime.Now.ToString() + ": " + e.Message);

                    KailleraTrayManager.Instance?.HandleTrayEvent(Util.TrayFlags.PopValues.PmRecieved, e.User, e.Message);
                    break;
            }
        }

        private void KailleraManager_GamesChanged(object? sender, KailleraGamesChangedArgs e)
        {
        }

        private void KailleraManager_UsersChanged(object? sender, KailleraUsersChangedArgs e)
        {
        }

        private void KailleraManager_PlayerReady(object? sender, EventArgs e)
        {
        }

        private void KailleraManager_GUIEvent(object? sender, GUIBundle e)
        {
            if (e.Users != null)
            {
                UpdateUserCategories(e.Users.Users);
            }

            UpdateWindow(e);
        }

        /// <summary>
        /// Starts the game window
        /// </summary>
        private void InitializeGameList()
        {
            GameListViewModel gameList = new GameListViewModel();
            _gameListWindows.Add(gameList);

            gameList.JoinGame += JoinSelectedGame;
            gameList.GameListWindow.CreateGame += CreateGame;
            gameList.GameListWindow.JoinGame += JoinGame;
            gameList.GameListWindow.StartGame += StartGame;

            _kailleraManager.GamesChanged += gameList.OnGamesChanged;
        }

        public void CreateGame()
        {
            if (CurrentGame != null && MessageBox.Show("Leave Your Current Game?", "Make New Game?", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                ExitGame();

            _kailleraManager.CreateGame();
        }

        public void JoinGame(Game game)
        {
            _kailleraManager.TryJoinGame(game);
        }

        public void StartGame()
        {
            _kailleraManager.StartGame();
        }

        /// <summary>
        /// Sets KailleraManager to stop upon main chat window close.  KailleraMananger sends logout packet before terminating.
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        public void OnMainChatClosed(object sender, EventArgs e)
        {
            _kailleraManager.CloseConnection();

            lock (_chatWindows)
            {
                foreach (var window in _chatWindows)
                    window.CloseWindow();
            }

            lock (_gameListWindows)
            {
                foreach (var window in _gameListWindows)
                    window.CloseWindow();
            }

            _usersWindow.Close();
        }

        /// <summary>
        /// Sends logout packets, closes the kaillera connection, closes all windows
        /// and ends the application
        /// </summary>
        public void ShutDown()
        {
            if (_kailleraManager != null)
            {
                _kailleraManager.CloseConnection();

                foreach (var window in _chatWindows)
                    window.CloseWindow();

                foreach (var window in _gameListWindows)
                    window.CloseWindow();

                _usersWindow.Close();
            }

            KailleraTrayManager.Instance.ShutDown();
            Application.Current.Shutdown(0);
        }

        /// <summary>
        /// Sends message to server - if it is 0, it is sent to the main chat
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        public void SendGameChat(int gameNum, string textMessage)
        {
            if (gameNum == 0)
                _kailleraManager.SendServerChatText(textMessage);
            else
                _kailleraManager.SendGameChatText(textMessage);

        }

        /// <summary>
        /// Messages the KailleraManager to join the selected game
        /// </summary>
        /// <param name="game"></param>
        public void JoinSelectedGame(Game game)
        {
            if (game == null)
                return;

            _kailleraManager.TryJoinGame(game);
        }

        /// <summary>
        /// Dispatched version of join game success which can launch the new window
        /// </summary>
        /// <param name="game"></param>
        public void JoinGameSuccessDispatched(Game game)
        {
            ChatViewModel gameChat = new ChatViewModel(game.Id, this, game);
            gameChat.LeaveGame += _kailleraManager.LeaveGame;
            gameChat.SendGameChat = SendGameChat;
            gameChat.LeaveGame += ExitGame;

            //Weird error here
            _chatWindows.Add(gameChat);

            gameChat.AddBuddyList += AddToBuddyList;
            gameChat.ChatWindow.SendPM += SendPM;

            //Create a new GUIBundle and update the game chat window with existing players
            GUIBundle newGameBund = new GUIBundle();
            newGameBund.GameNum = game.Id;
            newGameBund.Users = game.Users;
            UpdateWindow(newGameBund);
        }

        /// <summary>
        /// Removes all of the game windows from the list and
        /// calls the Kaillera Manager to leave the game
        /// </summary>
        /// <param name="gameNum"></param>
        public void ExitGame(int gameNum)
        {
            lock (_chatWindows)
            {
                _kailleraManager.LeaveGame(gameNum);
            }
        }

        /// <summary>
        /// Exits the current game as assigned in the controller
        /// and closes window
        /// </summary>
        public void ExitGame()
        {
            if (CurrentGame == null)
                return;

            ExitGame(CurrentGame.Id);

            var wins = from windows in _chatWindows
                       where windows.GameNumber == CurrentGame.Id
                       select windows;

            foreach (var window in wins)
                window.CloseWindow();

            lock (_chatWindows)
            {
                _chatWindows.RemoveAll((chatWind) => chatWind.GameNumber == CurrentGame.Id);
            }
        }

        public void AddToBuddyList(User user)
        {
            if (user.Category == UserType.Buddy)
            {
                user.Category = UserType.User;
                _usersWindow.RefreshList();
            }
            else
            {
                user.Category = UserType.Buddy;
                _usersWindow.RefreshList();
            }
        }

        public void SendPM(User user, string text)
        {
            _kailleraManager.SendPM(user, text);
        }

        public void ShowUserListWindow(bool hide = false)
        {
            if (_usersWindow == null)
                return;

            if (hide)
            {
                _usersWindow.UserListWindow.Hide();
                return;
            }

            this._usersWindow.UserListWindow.Visibility = this._usersWindow.UserListWindow.IsVisible ? Visibility.Hidden : Visibility.Visible;
        }

        public void ShowServerChatWindow(bool hide = false)
        {
            IEnumerable<ChatViewModel> targetWindow = from wind in _chatWindows where wind.GameNumber == 0 select wind;

            foreach (ChatViewModel chatView in targetWindow)
            {
                if (chatView.ChatWindow.Visibility == Visibility.Visible || hide)
                    chatView.ChatWindow.Hide();
                else
                    chatView.ChatWindow.Show();
            }
        }

        public void ShowGameListWindow(bool hide = false)
        {
            foreach (var w in _gameListWindows)
            {
                if (w.GameListWindow.IsVisible || hide)
                    w.GameListWindow.Hide();
                else
                    w.GameListWindow.Show();
            }
        }

        public void ShowCurrentGameWindow(bool hide = false)
        {
            IEnumerable<ChatViewModel> targetWindow = from wind in _chatWindows where wind.GameNumber != 0 select wind;

            foreach (ChatViewModel chatView in targetWindow)
            {
                if (chatView.ChatWindow.IsVisible || hide)
                    chatView.ChatWindow.Hide();
                else
                    chatView.ChatWindow.Show();
            }
        }

        /// <summary>
        /// Toggles visibility of all windows
        /// </summary>
        internal void ToggleMinimize()
        {
            ShowCurrentGameWindow(true);
            ShowGameListWindow(true);
            ShowServerChatWindow(true);
            ShowUserListWindow(true);
        }

        public void CloseAllWindows()
        {
            lock (_chatWindows)
            {
                foreach (var window in _chatWindows)
                    window.CloseWindow();
            }

            lock (_gameListWindows)
            {
                foreach (var window in _gameListWindows)
                    window.CloseWindow();
            }

            _usersWindow.Close();
            _inputWindow.Close();
        }

        public KailleraManager KailleraManager
        {
            get { return _kailleraManager; }
            set { _kailleraManager = value; }
        }
    }
}
