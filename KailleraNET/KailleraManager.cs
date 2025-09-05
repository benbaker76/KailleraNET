using log4net;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Timers;
using System.Windows;
using System.Xml.Linq;

using KailleraNET.Instructions;
using KailleraNET.Messages;

namespace KailleraNET
{
    /// <summary>
    /// Class that handles the main kaillera instance.
    /// Connects and mananges sending and recieving threads
    /// And also maintains user and game list
    /// </summary>
    public class KailleraManager
    {
        public static log4net.ILog Log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        private UdpClient _udpClient = new UdpClient();

        public event EventHandler<KailleraUsersChangedArgs> UsersChanged;
        public event EventHandler<KailleraGamesChangedArgs> GamesChanged;
        public event EventHandler<KailleraServerArgs> ServerEvent;
        public event EventHandler<KailleraGameArgs> GameEvent;
        public event EventHandler<KailleraUserArgs> UserEvent;
        public event EventHandler<KailleraMessageArgs> MessageEvent;
        public event EventHandler PlayerReady;
        public event EventHandler<GUIBundle> GUIEvent;
        public event EventHandler<KailleraDataPacket[]> DataReceived;

        private Thread _alive;

        //Set to true when main chat is closed
        public Boolean Stop = false;

        private UserList _users = new UserList();
        public GameList Games = new GameList();
        public IPEndPoint IpEndPoint;
        private IPAddress _ipAddress;
        public int Port;
        public int CurSeqNum = -1;
        private UDPMessenger _udpMessenger;
        private string _username;
        private User _currentUser = null;

        //The current game the user is in
        private Game _currentGame = null;
        private Game _currentGameTemp;

        private readonly byte[][] _playCache = new byte[256][];
        private int _nextCacheSlot = 0;

        public record KailleraDataPacket(byte PlayerNum, byte DataId, byte Length, byte[] Data);

        public KailleraManager(IPAddress ips, int port, string username)
        {
            //TrayMgr = mgr;
            this._ipAddress = ips;
            this.Port = port;
            _username = username;
        }

        public void Start(object obj)
        {
            //WindowMngr = obj as KailleraNET.KailleraWindowManager;
            if (InitConnection())
            {
                //Send Logon
                _udpMessenger = new UDPMessenger(IpEndPoint);
                _udpMessenger.AddMessages(new UserLogonInstruction(_username + "\0", 1));
                _udpMessenger.SendMessages(_udpClient);
                //Begin recieving and processing loop
                _alive = new Thread(KeepAlive);
                //alive.Start(ip);
                /*     System.Timers.Timer KeepAliveTimer = new System.Timers.Timer();
                     KeepAliveTimer.Elapsed += new System.Timers.ElapsedEventHandler(KeepAliveSameThread);
                     KeepAliveTimer.Interval = 60000;
                     KeepAliveTimer.AutoReset = true;
                     KeepAliveTimer.Enabled = true;
                 */
                _alive.Start(IpEndPoint);
                Receive();

                ServerEvent?.Invoke(this, new KailleraServerArgs(KailleraServerEvent.ConnectionSuccess));
            }
            else // If we didn't connect successfully, return to the main window
            {
                //KailleraWindowManager.getMgr().connectionFailed();
                ServerEvent?.Invoke(this, new KailleraServerArgs(KailleraServerEvent.ConnectionFailed));
            }
        }

        public void CloseConnection()
        {
            Stop = true;

            if (_udpMessenger == null)
                return;

            Logout logOut = new Logout();
            _udpMessenger.AddMessages(logOut);
            _udpMessenger.SendMessages(_udpClient);
            //There are better ways to stop this thread.  Ok for now.
            _alive.Interrupt();
            _udpClient.Close();
        }

        /// <summary>
        /// Only here for debugging purposes, not used otherwise.  
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        public void KeepAliveSameThread(object sender, ElapsedEventArgs e)
        {
            KeepAliveInstruction ki = new KeepAliveInstruction();
            List<KailleraInstruction> alive = new List<KailleraInstruction>();
            alive.Add(ki);
            Log.Info($"Sending KeepAlive Packet to {IpEndPoint} With Seq Number {ki.Serial}");
            UDPMessenger.SendMessages(alive, IpEndPoint, _udpClient);
        }

        /// <summary>
        /// Thread to handle recieving of messages from the server
        /// and dispatches to correct handler
        /// </summary>
        private void Receive()
        {
            while (!Stop)
            {
                byte[] msg;
                try
                {
                    msg = _udpMessenger.Receive(_udpClient);
                }
                catch (SocketException)
                {
                    break;
                }

                int count = msg[0];
                Parse(msg, count);
            }
        }

        private void Parse(byte[] msg, int count)
        {
            int idx = 1;
            for (int i = 0; i < count; i++)
            {
                short serial = BitConverter.ToInt16(msg, idx);
                if (serial <= CurSeqNum)
                {
                    int oldLen = BitConverter.ToInt16(msg, idx + 2);
                    idx += oldLen + 4;
                    continue;
                }
                CurSeqNum = serial;
                idx += 2;
                short instLen = BitConverter.ToInt16(msg, idx);
                idx += 2;
                byte id = msg[idx];

                switch ((KailleraInstructionID)id)
                {
                    case KailleraInstructionID.UserLeave:
                        ProcessUserLeave(msg, idx);
                        break;
                    case KailleraInstructionID.UserJoined:
                        ProcessUserJoined(msg, idx);
                        break;
                    case KailleraInstructionID.UserLoginRequest:
                        break;
                    case KailleraInstructionID.UserLoginSuccess:
                        ParseLoginSuccess(msg, idx);
                        break;
                    case KailleraInstructionID.Ping:
                        ProcessPong();
                        break;
                    case KailleraInstructionID.Pong:
                        break;
                    case KailleraInstructionID.PartylineChat:
                        ProcessServerChat(msg, idx);
                        break;
                    case KailleraInstructionID.GameChat:
                        ProcessGameChat(msg, idx);
                        break;
                    case KailleraInstructionID.ClientTimeoutReset:
                        break;
                    case KailleraInstructionID.GameCreate:
                        ProcessGameCreate(msg, idx);
                        break;
                    case KailleraInstructionID.PlayerLeave:
                        ProcessPlayerLeave(msg, idx);
                        break;
                    case KailleraInstructionID.PlayerJoin:
                        ProcessPlayerJoin(msg, idx);
                        break;
                    case KailleraInstructionID.ExistingPlayersList:
                        ProcessExistingPlayersList(msg, idx);
                        break;
                    case KailleraInstructionID.GameStatusUpdate:
                        ProcessGameStatusUpdate(msg, idx);
                        break;
                    case KailleraInstructionID.KickPlayer:
                        break;
                    case KailleraInstructionID.GameClosed:
                        ProcessGameClosed(msg, idx);
                        break;
                    case KailleraInstructionID.GameStart:
                        ProcessGameStart(msg, idx);
                        break;
                    case KailleraInstructionID.BufferedPlayValues:
                        HandleRawPlayValues(msg, idx, instLen);
                        break;
                    case KailleraInstructionID.CachedBufferedPlayValues:
                        HandleCachedPlayValues(msg, idx, instLen);
                        break;
                    case KailleraInstructionID.PlayerDrop:
                        break;
                    case KailleraInstructionID.PlayerReady:
                        PlayerReady?.Invoke(this, EventArgs.Empty);
                        break;
                    case KailleraInstructionID.UserLoginStatus:
                        break;
                    case KailleraInstructionID.MessageOfTheDay:
                        ProcessMOTD(msg, idx);
                        break;
                }

                idx += instLen;
            }
        }

        /// <summary>
        /// Processes message of the day
        /// MOTD has string "server" first, so
        /// we will skip over it
        /// </summary>
        /// <param name="msg"></param>
        /// <param name="currIndex"></param>
        private void ProcessMOTD(byte[] msg, int currIndex)
        {
            currIndex++;
            StringBuilder s = new StringBuilder();
            while (msg[currIndex++] != 0)
                currIndex++;
            while (msg[currIndex] != 0)
                s.Append((char)msg[currIndex++]);
            GUIBundle guiBundle = new GUIBundle();
            guiBundle.MOTDText = s.ToString();
            guiBundle.GameNum = 0;
            //WindowMngr.updateWindow(guiBundle);
            GUIEvent?.Invoke(this, guiBundle);
            HandlePM(s.ToString());
        }

        /// <summary>
        /// Processes a PM - writes to file and triggers balloon popup
        /// </summary>
        /// <param name="userInfo"></param>
        /// <param name="message"></param>
        private void ProcessPM(string userInfo, string message, string completeStr)
        {
            int userEndInd = userInfo.LastIndexOf('>');

            User user = _users.GetUserFromName(userInfo.Substring(1, userEndInd - 1));

            MessageEvent?.Invoke(this, new KailleraMessageArgs(KailleraMessageEvent.PmRecieved, user, message));
        }

        /// <summary>
        /// Checks whether the incoming message is a private message
        /// PMs are MOTD with "/username\ (ID): message"
        /// with slashes replace with lt/gt
        /// </summary>
        /// <param name="msg"></param>
        /// <returns></returns>
        private void HandlePM(string msg)
        {
            if (msg[0] != '<')
                return;
            
            Match pmMatch = Regex.Match(msg, @"<(.*?)>\s\(\d*\):\s(.*?)");
            
            if (pmMatch.Success)
            {
                string userID = pmMatch.Groups[0].Value;
                string pmMsg = msg.Substring(userID.Length);
                Log.Info($"Private Message Received: '{msg}'");
                ProcessPM(userID, pmMsg, msg);
            }
        }

        /// <summary>
        /// Handles the game chat and calls the window manager to update the window
        /// </summary>
        /// <param name="msg"></param>
        /// <param name="currIndex"></param>
        private void ProcessGameChat(byte[] msg, int currIndex)
        {
            currIndex++;
            StringBuilder s = new StringBuilder();

            //Get sender
            while (msg[currIndex] != 0)
                s.Append((char)msg[currIndex++]);

            string username = s.ToString();
            s.Clear();
            currIndex++;

            //Get text
            while (msg[currIndex] != 0)
                s.Append((char)msg[currIndex++]);

            string text = s.ToString();
            //Get user instances
            User user = _users.GetUserFromName(username);
            GUIBundle gameChatBundle = new GUIBundle();
            gameChatBundle.ChatText = text;
            gameChatBundle.GameNum = _currentGame.Id;
            gameChatBundle.TargetUser = user;
            gameChatBundle.TargetUserString = username;

            //WindowMngr.updateWindow(gameChatBundle);
            GUIEvent?.Invoke(this, gameChatBundle);
        }

        private void ProcessServerChat(byte[] msg, int currIndex)
        {
            currIndex++;
            StringBuilder s = new StringBuilder();

            //Get sender
            while (msg[currIndex] != 0)
                s.Append((char)msg[currIndex++]);

            string username = s.ToString();
            s.Clear();
            currIndex++;

            //Get text
            while (msg[currIndex] != 0)
                s.Append(Encoding.UTF8.GetString(msg, currIndex++, 1));

            string text = s.ToString();
            //Get user instances
            User user = _users.GetUserFromName(username);

            GUIBundle guiBundle = new GUIBundle();
            guiBundle.ChatText = text;
            guiBundle.TargetUser = _users.GetUserFromName(username);
            guiBundle.TargetUserString = username;
            //WindowMngr.updateWindow(bund);
            GUIEvent?.Invoke(this, guiBundle);
        }

        private void ProcessExistingPlayersList(byte[] msg, int currIndex)
        {
            currIndex += 2;
            int numUsers = BitConverter.ToInt32(msg, currIndex);
            currIndex += 4;

            //The server sends the name, ping, id, and connection
            //of each user in game - but we should already have
            //this information if we match the name to the user instance.
            //If game contains a user that server has not sent yet,
            //this fails, but we will try without it
            for (int i = 0; i < numUsers; i++)
            {
                StringBuilder s = new StringBuilder();

                while (msg[currIndex] != 0)
                    s.Append((char)msg[currIndex++]);
                string username = s.ToString();
                _currentGame = _currentGameTemp;
                _currentGame.Users.AddUser(_users.GetUserFromName(username));

                currIndex += 1 + 4 + 2 + 1; //null, ping, id, connection
            }

            GameEvent?.Invoke(this, new KailleraGameArgs(KailleraGameEvent.GameJoined, _currentGame.HostUser, _currentGame));
        }

        private void ProcessPlayerLeave(byte[] msg, int currIndex)
        {
            currIndex += 1;
            StringBuilder s = new StringBuilder();

            while (msg[currIndex] != 0)
                s.Append((char)msg[currIndex++]);

            //Server sends a player left instruction to you when you leave a game
            //if the current game is null it means you have already left
            if (_currentGame != null)
            {
                var leftPlayer = _users.GetUserFromName(s.ToString());

                _currentGame.Users.RemoveUser(leftPlayer);

                //KailleraTrayManager.Instance.handleTrayEvent(TrayFlags.PopValues.buddyLeftGame, leftPlayer);
                UserEvent?.Invoke(this, new KailleraUserArgs(KailleraUserEvent.LeftGame, leftPlayer));

                GUIBundle playerLeftBundle = new GUIBundle();
                playerLeftBundle.Users = new UserList(_currentGame.Users);
                playerLeftBundle.GameNum = _currentGame.Id;
                //WindowMngr.updateWindow(playerLeftBundle);
                GUIEvent?.Invoke(this, playerLeftBundle);
            }
        }

        /// <summary>
        /// Parses the player join message and adds the user to the current game
        /// </summary>
        /// <param name="msg"></param>
        /// <param name="currIndex"></param>
        private void ProcessPlayerJoin(byte[] msg, int currIndex)
        {
            currIndex += 2;
            int gameId = BitConverter.ToInt32(msg, currIndex);
            currIndex += 4;
            StringBuilder s = new StringBuilder();

            while (msg[currIndex] != 0)
                s.Append((char)msg[currIndex++]);

            currIndex++;

            int ping = BitConverter.ToInt32(msg, currIndex);
            currIndex += 4;
            int userID = BitConverter.ToInt16(msg, currIndex);

            currIndex += 2;
            byte connection = msg[currIndex];

            User newPlayer = _users.GetUserFromID(userID);

            //This is bad!
            if (newPlayer == null)
                return;

            //KailleraTrayManager.Instance.handleTrayEvent(TrayFlags.PopValues.buddyJoinedGame, newPlayer);
            UserEvent?.Invoke(this, new KailleraUserArgs(KailleraUserEvent.JoinedGame, newPlayer));

            if (_currentGame != null)
                _currentGame.Users.AddUser(newPlayer);

            GUIBundle playerJoinedBundle = new GUIBundle();
            playerJoinedBundle.Users = new UserList(_currentGame.Users);
            playerJoinedBundle.GameNum = _currentGame.Id;
            
            //WindowMngr.updateWindow(playerJoinedBundle);
            GUIEvent?.Invoke(this, playerJoinedBundle);
        }

        private void ProcessGameStatusUpdate(byte[] msg, int currIndex)
        {
            currIndex += 2;
            Game game = Games.GetGameFromID(BitConverter.ToInt32(msg, currIndex));
            currIndex += 4;
            if (game != null)
            {
                game.Status = msg[currIndex++];
                game.NumPlayers = Int32.Parse(msg[currIndex++].ToString());
                game.MaxPlayers = Int32.Parse(msg[currIndex].ToString());
                game.UserCount = game.NumPlayers.ToString() + '/' + game.MaxPlayers.ToString();
            }

            GamesChanged?.Invoke(this, new KailleraGamesChangedArgs(Games));
            //gamesChanged(games);
        }

        private void ProcessGameClosed(byte[] msg, int currIndex)
        {
            currIndex += 2;
            Games.RemoveGame(Games.GetGameFromID(BitConverter.ToInt32(msg, currIndex)));
            //gamesChanged(games);
            GamesChanged?.Invoke(this, new KailleraGamesChangedArgs(Games));
        }

        /// <summary>
        /// Called when the server tells us the game is starting (0x11).
        /// </summary>
        private void ProcessGameStart(byte[] msg, int currIndex)
        {
            // msg[currIndex] is the empty‐string marker (0x00)
            currIndex++;

            // 1) TimeBand (2 bytes LE)
            int timeBand = BitConverter.ToUInt16(msg, currIndex);
            currIndex += 2;

            // 2) This client’s player number
            byte playerNum = msg[currIndex++];

            // 3) Total players
            byte total = msg[currIndex++];

            // 4) Store into the current Game object
            if (_currentGame != null)
            {
                _currentGame.TimeBand = timeBand;
                //_currentGame.PlayerNum = playerNum;
                _currentGame.MaxPlayers = total;
            }

            Log.Info($"GameStart: TimeBand: {timeBand}, PlayerNum: {playerNum}/{total}");

            // 5) Send Ready‐to‐Play (0x15)
            var playerReadyInstruction = new PlayerReadyInstruction();
            _udpMessenger.AddMessages(playerReadyInstruction);
            _udpMessenger.SendMessages(_udpClient);

            // 6) Fire a GameStarted event so your UI can BeginNetsync
            GameEvent?.Invoke(this,
                new KailleraGameArgs(KailleraGameEvent.GameStarted, _currentUser, _currentGame));
        }

        private void ProcessGameCreate(byte[] msg, int currIndex)
        {
            string userHost;
            Game newGame = new Game();
            currIndex++;
            StringBuilder stringBuilder = new StringBuilder();
            while (msg[currIndex] != 0)
                stringBuilder.Append((char)msg[currIndex++]);
            userHost = stringBuilder.ToString();
            User hostUser = _users.GetUserFromName(userHost);

            newGame.HostUser = hostUser;
            newGame.CurrentUser = _currentUser;

            currIndex++;
            stringBuilder.Clear();

            while (msg[currIndex] != 0)
                stringBuilder.Append((char)msg[currIndex++]);
            newGame.Name = stringBuilder.ToString();

            if (hostUser == null)
                return;

            //KailleraTrayManager.Instance.handleTrayEvent(TrayFlags.PopValues.gameCreated, host, newGame.name);
            GameEvent?.Invoke(this, new KailleraGameArgs(KailleraGameEvent.GameCreated, hostUser, newGame));

            if (_users.GetUserFromName(_username).Equals(hostUser))
                _currentGame = newGame;

            stringBuilder.Clear();
            currIndex++;

            while (msg[currIndex] != 0)
                stringBuilder.Append((char)msg[currIndex++]);
            newGame.EmuName = stringBuilder.ToString();

            currIndex++;
            newGame.Id = BitConverter.ToInt32(msg, currIndex);
            Games.AddGame(newGame);
            //gamesChanged(games);
            GamesChanged?.Invoke(this, new KailleraGamesChangedArgs(Games));
            GUIManager.UpdateGames(Games);
        }

        private void ProcessUserLeave(byte[] msg, int currIndex)
        {
            currIndex++;

            while (msg[currIndex++] != 0) ;

            int userID = BitConverter.ToInt16(msg, currIndex);
            var leftUser = _users.GetUserFromID(userID);

            if (leftUser == null)
                return;

            //KailleraTrayManager.Instance.handleTrayEvent(TrayFlags.PopValues.buddyLeftServer, leftUser);
            UserEvent?.Invoke(this, new KailleraUserArgs(KailleraUserEvent.LeftServer, leftUser));

            _users.RemoveUser(leftUser);
            GUIBundle guiBundle = new GUIBundle();
            guiBundle.Users = new UserList(_users);
            //WindowMngr.updateWindow(guiBundle);
            GUIEvent?.Invoke(this, guiBundle);
        }

        private void ProcessUserJoined(byte[] msg, int currIndex)
        {
            var newUser = User.ParseUserJoined(msg, currIndex);

            if (_currentUser == null && newUser.Name == _username)
                _currentUser = newUser;

            //KailleraTrayManager.Instance.handleTrayEvent(TrayFlags.PopValues.buddyJoinedServer, newUser);
            UserEvent?.Invoke(this, new KailleraUserArgs(KailleraUserEvent.JoinedServer, newUser));

            _users.AddUser(newUser);

            GUIBundle guiBundle = new GUIBundle();
            guiBundle.Users = new UserList(_users);

            //WindowMngr.updateWindow(bund);
            GUIEvent?.Invoke(this, guiBundle);
        }

        private void ParseLoginSuccess(byte[] msg, int currIndex)
        {
            LoginSuccess.ParseUsersGames(msg, ref _users, ref Games, currIndex);

            GUIBundle guiBundle = new GUIBundle();
            guiBundle.Users = new UserList(_users);
            GamesChanged?.Invoke(this, new KailleraGamesChangedArgs(Games));
            //gamesChanged(games);
            //WindowMngr.updateWindow(bund);
            GUIEvent?.Invoke(this, guiBundle);
        }

        private void ProcessPong()
        {
            Pong pong = new Pong();
            _udpMessenger.AddMessages(pong);
            _udpMessenger.SendMessages(_udpClient);
        }

        private void HandleRawPlayValues(byte[] msg, int idIndex, int instLen)
        {
            // [idIndex]     = 0x12
            // [idIndex+1]   = 0x00 (empty‑string marker)
            // [idIndex+2..3]: dataLen (2 bytes LE)
            int dataLen = BitConverter.ToUInt16(msg, idIndex + 2);
            int dataStart = idIndex + 1 + 2 + 1;
            if (dataStart + dataLen <= msg.Length)
            {
                var clean = new byte[dataLen];
                Array.Copy(msg, dataStart, clean, 0, dataLen);
                // this will raise DataReceived → UI.UpdateUser(...)
                ProcessBufferedPlayValues(clean, 0);
            }
        }

        private void HandleCachedPlayValues(byte[] msg, int idIndex, int instLen)
        {
            // instLen = ID(1) + payloadCount
            int payloadCount = instLen - 1;
            int slotIndex = idIndex + 1;
            for (int i = 0; i < payloadCount; i++)
            {
                byte slot = msg[slotIndex + i];
                var raw = _playCache[slot];
                if (raw != null)
                {
                    // replay it exactly as if we just got a 0x12
                    ProcessBufferedPlayValues(raw, 0);
                }
            }
        }

        // unchanged: splits [ userId, dataId, length, … ] → DataReceived packets
        private void ProcessBufferedPlayValues(byte[] msg, int currIndex)
        {
            var list = new List<KailleraDataPacket>();
            int idx = currIndex;
            while (idx + 3 <= msg.Length)
            {
                byte userId = msg[idx++];
                byte dataId = msg[idx++];
                byte len = msg[idx++];
                if (idx + len > msg.Length)
                    break;
                var data = new byte[len];
                Array.Copy(msg, idx, data, 0, len);
                idx += len;
                list.Add(new KailleraDataPacket(userId, dataId, len, data));
            }
            if (list.Count > 0)
                DataReceived?.Invoke(this, list.ToArray());
        }

        /// <summary>
        /// Handles the keepalive packets every minute to remain in the server
        /// </summary>
        private void KeepAlive(Object obj)
        {
            while (!Stop)
            {
                try
                {
                    Thread.Sleep(1000 * 30);
                    KeepAliveInstruction keepAliveInstruction = new KeepAliveInstruction();
                    List<KailleraInstruction> kailleraInstruction = new List<KailleraInstruction>();
                    kailleraInstruction.Add(keepAliveInstruction);
                    IPEndPoint ipEndPoint = (IPEndPoint)obj;
                    Log.Info($"Sending KeepAlive Packet to {ipEndPoint} With Seq Number {keepAliveInstruction.Serial}");
                    //Race condition here, should lock to prevent it
                    if (Stop)
                        break;
                    UDPMessenger.SendMessages(kailleraInstruction, ipEndPoint, _udpClient);
                }
                catch (ThreadInterruptedException)
                {
                    break;
                }
            }
        }

        /// <summary>
        ///Logs on to the kaillera server
        ///and sets future port
        ///return true if connection was successful
        /// </summary>
        /// <returns></returns>
        public Boolean InitConnection()
        {
            IpEndPoint = new IPEndPoint(_ipAddress, Port);
            byte[] buffer = Encoding.UTF8.GetBytes("HELLO0.83\0");
            _udpClient.Send(buffer, buffer.Length, IpEndPoint);
            Log.Info($"Original Local End Point is: {_udpClient.Client.LocalEndPoint}");
            IPEndPoint p = _udpClient.Client.LocalEndPoint as IPEndPoint;
            _udpClient.Client.ReceiveTimeout = 1500;
            byte[] receivedBytes;

            try
            {
                receivedBytes = _udpClient.Receive(ref IpEndPoint);
            }
            catch (SocketException)
            {
                //MessageBox.Show("Error logging into server.  Do you have the right ip?  Are you banned?", "Server Error");
                CloseConnection();

                ServerEvent?.Invoke(this, new KailleraServerArgs(KailleraServerEvent.ConnectionClosed));

                return false;
            }

            string response = new string(Encoding.UTF8.GetChars(receivedBytes));
            //Parse the response and switch to the correct port
            if (response.Contains("HELLOD00D"))
            {
                this.Port = Int32.Parse(response.Substring(9));
                this.IpEndPoint = new IPEndPoint(_ipAddress, Port);
                _udpClient.Close();
                _udpClient = new UdpClient(p);
            }
            else
            {
                //MessageBox.Show("Error logging into server.", "Server Error");
                return false;
            }

            Log.Info($"New Local End Point is: {_udpClient.Client.LocalEndPoint}");

            return true;
        }

        /// <summary>
        /// Sends multiple messages for chat messages
        /// </summary>
        /// <param name="text"></param>
        public void SendServerChatText(string text)
        {
            while (text.Length >= 127)
            {
                string sendText = text.Substring(0, 127);
                string txt = text.Substring(127, text.Length - 127);
                ServerChatMsg msg = new ServerChatMsg(sendText);
                _udpMessenger.AddMessages(msg);
                _udpMessenger.SendMessages(_udpClient);
                text = txt;
            }
            ServerChatMsg lastMsg = new ServerChatMsg(text);
            _udpMessenger.AddMessages(lastMsg);
            _udpMessenger.SendMessages(_udpClient);
        }

        /// <summary>
        /// Sends multiple messages for game chat messages
        /// </summary>
        /// <param name="text"></param>
        public void SendGameChatText(string text)
        {
            while (text.Length >= 127)
            {
                string sendText = text.Substring(0, 127);
                string txt = text.Substring(127, text.Length - 127);
                GameChatMsgInstruction gameChatMsgInstruction = new GameChatMsgInstruction(sendText);
                _udpMessenger.AddMessages(gameChatMsgInstruction);
                _udpMessenger.SendMessages(_udpClient);
                text = txt;
            }
            GameChatMsgInstruction lastGameChatMsgInstruction = new GameChatMsgInstruction(text);
            _udpMessenger.AddMessages(lastGameChatMsgInstruction);
            _udpMessenger.SendMessages(_udpClient);
        }

        public void SendBufferedPlayValues(byte[] gameData)
        {
            var playValuesInstruction = new PlayValuesInstruction(gameData);
            _udpMessenger.AddMessages(playValuesInstruction);
            _udpMessenger.SendMessages(_udpClient);
        }

        /// <summary>
        /// Sends the join game message
        /// </summary>
        /// <param name="game"></param>
        public void TryJoinGame(Game game)
        {
            _udpMessenger.AddMessages(new JoinGameInstruction(game.Id));
            _currentGameTemp = game;
            _udpMessenger.SendMessages(_udpClient);
        }

        public void StartGame()
        { 
            if (_currentGame == null)
                return;

            _udpMessenger.AddMessages(new GameStartInstruction());
            _udpMessenger.SendMessages(_udpClient);
        }

        /// <summary>
        /// Joins a game and launches the game window
        /// </summary>
        public void CreateGame()
        {
            _udpMessenger.AddMessages(new CreateGameInstruction());
            _udpMessenger.SendMessages(_udpClient);
            //joinedGameSuccess(myGame);
        }

        /// <summary>
        /// Leaves the current game
        /// </summary>
        public void LeaveGame(int gameNum)
        {
            _udpMessenger.AddMessages(new LeaveGameInstruction(_username));
            _udpMessenger.SendMessages(_udpClient);
            _currentGame = _currentGameTemp = null;
        }

        public void SendPM(User user, string text)
        {
            while (text.Length >= 110)
            {
                string sendText = text.Substring(0, 110);
                string txt = text.Substring(110, text.Length - 110);
                SendServerChatText("/msg " + user.Id + " " + sendText);
                text = txt;
            }

            SendServerChatText("/msg " + user.Id + " " + text);
        }

        public string Username
        {
            get => _username;
        }

        public User CurrentUser
        {
            get => _currentUser;
        }

        public Game CurrentGame
        {
            get => _currentGame;
        }
    }

    public enum KailleraServerEvent
    {
        ConnectionFailed = 0,
        ConnectionSuccess = 1,
        ConnectionClosed = 2
    }

    public enum KailleraGameEvent
    {
        GameCreated = 0,
        GameStarted = 1,
        GameJoined = 2
    }

    public enum KailleraMessageEvent
    {
        PmRecieved = 0
    }

    public enum KailleraUserEvent
    {
        JoinedServer = 0,
        JoinedGame = 1,
        LeftServer = 2,
        LeftGame = 3
    }

    public class KailleraUsersChangedArgs : EventArgs
    {
        public UserList Users;

        public KailleraUsersChangedArgs(UserList users)
        {
            this.Users = users;
        }
    }

    public class KailleraGamesChangedArgs : EventArgs
    {
        public GameList Games;

        public KailleraGamesChangedArgs(GameList games)
        {
            this.Games = games;
        }
    }

    public class KailleraServerArgs : EventArgs
    {
        public KailleraServerEvent Event;

        public KailleraServerArgs(KailleraServerEvent event_)
        {
            this.Event = event_;
        }
    }

    public class KailleraGameArgs : EventArgs
    {
        public KailleraGameEvent Event;
        public User User;
        public Game Game;

        public KailleraGameArgs(KailleraGameEvent event_, User user, Game game)
        {
            this.Event = event_;
            this.User = user;
            this.Game = game;
        }
    }

    public class KailleraUserArgs : EventArgs
    {
        public KailleraUserEvent Event;
        public User User;

        public KailleraUserArgs(KailleraUserEvent event_, User user)
        {
            this.Event = event_;
            this.User = user;
        }
    }

    public class KailleraMessageArgs : EventArgs
    {
        public KailleraMessageEvent Event;
        public User User;
        public string Message;

        public KailleraMessageArgs(KailleraMessageEvent event_, User user, string message)
        {
            this.Event = event_;
            this.User = user;
            this.Message = message;
        }
    }
}
