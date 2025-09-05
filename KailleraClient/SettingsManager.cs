using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using log4net;
using System.Windows;
using Nini.Config;
using KailleraClient.Util;

//http://kaillera.com/raw_server_list2.php?version=0.9

namespace KailleraClient
{
    /// <summary>
    /// Manages all the settings for the client, including:
    /// Server List (stored in servers.txt)
    /// Buddy List (stored in buddy.txt)
    /// UserNames (stored in username.txt)
    ///  
    /// </summary>    
    /// 

    public class SettingsManager
    {
        public class IniSettings
        {
            public bool NotifyBuddyJoinServer = true;
            public bool NotifyBuddyLeaveServer = true;
            public bool NotifyBuddyJoinedGame = true;
            public bool NotifyBuddyLeftGame = true;
            public bool NotifyPM = true;

            public bool UserJoinedMessage = true;
            public bool UserLeftMessage = true;
        }

        private Dictionary<TrayFlags.PopValues, Func<bool>> _flagFunctor = new Dictionary<TrayFlags.PopValues, Func<bool>>();

        private void InitializeDict()
        {
            _flagFunctor.Add(TrayFlags.PopValues.BuddyJoinedGame, () => { return GetSettings().NotifyBuddyJoinedGame; });
            _flagFunctor.Add(TrayFlags.PopValues.BuddyLeftGame, () => { return GetSettings().NotifyBuddyLeftGame; });
            _flagFunctor.Add(TrayFlags.PopValues.BuddyJoinedServer, () => { return GetSettings().NotifyBuddyJoinServer; });
            _flagFunctor.Add(TrayFlags.PopValues.BuddyLeftServer, () => { return GetSettings().NotifyBuddyLeaveServer; });
            _flagFunctor.Add(TrayFlags.PopValues.PmRecieved, () => { return GetSettings().NotifyPM; });

        }

        private string _servers;
        private string _buddy;
        private string _usernames;
        private string _privMessages;
        private string _ignore;
        public static log4net.ILog Log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        private IConfigSource _settings = new IniConfigSource(Path.Combine("Data", "settings.ini"));

        private static SettingsManager _instance;

        public static SettingsManager GetInstance(string servers = "servers.txt", string buddy = "buddy.txt", string usernames = "usernames.txt", string privMessages = "pm.txt", string ignore = "ignore.txt")
        {
            if (_instance != null)
                return _instance;
            else
                return new SettingsManager(servers, buddy, usernames, privMessages, ignore);
        }

        private SettingsManager()
        {
            InitializeDict();
        }

        /// <summary>
        /// Initializes the settings manager.  The default params are the default location of the files
        /// </summary>
        /// <param name="servers"></param>
        /// <param name="buddy"></param>
        /// <param name="usernames"></param>
        private SettingsManager(string servers = "servers.txt", string buddy = "buddy.txt", string usernames = "usernames.txt", string privMessages = "pm.txt", string ignore = "ignore.txt")
        {
            InitializeDict();

            Log.Debug("Initializing Settings Manager");
            this._servers = Path.Combine("Data", servers);
            this._buddy = Path.Combine("Data", buddy);
            this._usernames = Path.Combine("Data", usernames);
            this._privMessages = Path.Combine("Data", privMessages);
            this._ignore = Path.Combine("Data", ignore);

            _instance = this;
        }

        /// <summary>
        /// Loads all saved servers
        /// Throws IOException, ArrayOutOfBounds on failure - should be handled in caller class
        /// </summary>
        /// <returns>A list of server, ip string pairs</returns>
        public List<KeyValuePair<string, string>> GetServers()
        {
            List<KeyValuePair<string, string>> serverList = new List<KeyValuePair<string, string>>();

            using (StreamReader serverReader = new StreamReader(_servers))
            {
                while (!serverReader.EndOfStream)
                {
                    //<SERVER_NAME>,<ip>
                    string line = serverReader.ReadLine();
                    string[] entry = line.Split(',');
                    if (entry.Length != 2 || line.Contains('#'))
                    {
                        Log.Info($"Skipping Line in Server List: '{line}'");
                        continue;
                    }
                    serverList.Add(new KeyValuePair<string, string>(entry[0], entry[1]));
                }
            }

            return serverList;
        }

        /// <summary>
        /// Loads all saved usernames
        /// Throws IOException, ArrayOutOfBounds on failure - should be handled in caller class
        /// </summary>
        /// <returns>List of username strings</returns>
        public List<string> GetUsernames()
        {
            List<string> usernameList = new List<string>();

            using (StreamReader streamReader = new StreamReader(_usernames))
            {
                while (!streamReader.EndOfStream)
                {
                    string userName = streamReader.ReadLine();
                    
                    if (String.IsNullOrEmpty(userName) || string.IsNullOrWhiteSpace(userName))
                        continue;
                    
                    if (userName.Contains('#'))
                    {
                        Log.Info($"Skipping Line in UserName List: '{userName}'");
                        continue;
                    }

                    if (userName.Length > 30)
                    {
                        Log.Warn($"Username Too Long! Skipping: '{userName}'");
                        continue;
                    }

                    usernameList.Add(userName);
                }
            }

            return usernameList;
        }

        /// <summary>
        /// Checks for duplicate server entries
        /// </summary>
        /// <param name="serverName"></param>
        /// <returns></returns>
        public Boolean IsDuplicateServer(string serverName)
        {
            using (StreamReader serverReader = new StreamReader(_servers))
            {
                while (!serverReader.EndOfStream)
                {
                    if (serverReader.ReadLine().Split(',')[0].Equals(serverName))
                    {
                        return true;
                    }
                }

                serverReader.Close();
            }

            return false;
        }

        /// <summary>
        /// Checks for duplicate usernames
        /// </summary>
        /// <param name="name"></param>
        /// <returns></returns>
        private bool IsDuplicateUserName(string name)
        {
            using (StreamReader usernameReader = new StreamReader(_usernames))
            {
                while (!usernameReader.EndOfStream)
                {
                    if (usernameReader.ReadLine().Equals(name))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// Adds a server entry to the default file
        /// </summary>
        /// <param name="name">Name of server</param>
        /// <param name="ip">ip:port string</param>
        public void AddServer(string name, string ip)
        {
            if (IsDuplicateServer(name))
                return;

            using (StreamWriter serverWriter = File.AppendText(_servers))
            {
                serverWriter.WriteLine(name + "," + ip);
                serverWriter.Flush();
                serverWriter.Close();
            }
        }

        public void AddUsername(string name)
        {
            if (IsDuplicateUserName(name))
                return;

            using (StreamWriter usernameWriter = File.AppendText(_usernames))
            {
                usernameWriter.WriteLine(name);
                usernameWriter.Flush();
                usernameWriter.Close();
            }
        }

        /// <summary>
        /// Writes the pm to the file
        /// </summary>
        /// <param name="pm"></param>
        public void WritePM(string pm)
        {
            using (StreamWriter pmWriter = File.AppendText(_privMessages))
            {
                pmWriter.WriteLine(pm);
                pmWriter.Flush();
                pmWriter.Close();
            }
        }

        public List<string> GetPMs()
        {
            var pmList = new List<string>();

            using (StreamReader pmReader = new StreamReader(_privMessages))
            {
                while (!pmReader.EndOfStream)
                    pmList.Add(pmReader.ReadLine());
            }

            return pmList;
        }

        public Boolean IsBuddy(string name)
        {
            using (StreamReader buddyReader = new StreamReader(_buddy))
            {
                while (!buddyReader.EndOfStream)
                {
                    if (name.Equals(buddyReader.ReadLine()))
                        return true;
                }
            }

            return false;
        }

        public Boolean IsIgnored(string name)
        {
            using (StreamReader ignoreReader = new StreamReader(_ignore))
            {
                while (!ignoreReader.EndOfStream)
                {
                    if (name.Equals(ignoreReader.ReadLine()))
                        return true;
                }
            }

            return false;
        }

        public void AddBuddy(string name)
        {
            if (IsBuddy(name))
                return;

            using (StreamWriter buddyWriter = File.AppendText(_buddy))
            {
                buddyWriter.WriteLine(name);
                buddyWriter.Flush();
                buddyWriter.Close();
            }
        }

        /// <summary>
        /// Removes the buddy from the list.
        /// Note: Overwrites previous file
        /// </summary>
        /// <param name="name"></param>
        public void RemoveBuddy(string name)
        {
            if (!IsBuddy(name))
                return;

            List<string> buddies = new List<string>(File.ReadAllLines(_buddy));

            buddies.Remove(name);
            File.WriteAllLines(_buddy, buddies);
        }

        public IniSettings GetSettings()
        {
            IniSettings currSettings = new IniSettings();

            currSettings.NotifyBuddyJoinServer = _settings.Configs["Notifications"].GetInt("NotifyBuddyJoinServer", 1) == 1;
            currSettings.NotifyBuddyLeftGame = _settings.Configs["Notifications"].GetInt("NotifyBuddyLeftServer", 1) == 1;
            currSettings.NotifyBuddyJoinedGame = _settings.Configs["Notifications"].GetInt("NotifyBuddyJoinedGame", 1) == 1;
            currSettings.NotifyBuddyLeftGame = _settings.Configs["Notifications"].GetInt("NotifyBuddyLeftGame", 1) == 1;
            currSettings.NotifyPM = _settings.Configs["Notifications"].GetInt("NotifyPM", 1) == 1;
            currSettings.UserLeftMessage = _settings.Configs["Server Chat"].GetInt("UserJoinedMessage", 1) == 1;
            currSettings.UserLeftMessage = _settings.Configs["Server Chat"].GetInt("UserLeftMessage", 1) == 1;

            return currSettings;
        }

        internal bool IsNotifyEnabled(TrayFlags.PopValues flag)
        {
            if (!_flagFunctor.ContainsKey(flag))
                return false;

            return _flagFunctor[flag].Invoke();
        }
    }
}
