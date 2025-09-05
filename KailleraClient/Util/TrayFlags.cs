using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using KailleraClient.Windows;

namespace KailleraClient.Util
{
    /// <summary>
    /// Hold list of pop event names and the windows associated with them
    /// </summary>
    public static class TrayFlags
    {
        [Flags]
        public enum PopValues
        {
            None = 0,
            PmRecieved = 1,
            KeywordTyped = 2,
            GameCreated = 4,
            BuddyJoinedServer = 8,
            BuddyJoinedGame = 16,
            BuddyLeftServer = 32,
            BuddyLeftGame = 64
        }

        /// <summary>
        /// Dictionary containing the events for each window
        /// </summary>
        private static Dictionary<Type, PopValues> _trayDict = new Dictionary<Type, PopValues>();

        /// <summary>
        /// Messages for each event
        /// </summary>
        public static Dictionary<PopValues, string> TrayLang = new Dictionary<PopValues, string>();

        public static Dictionary<Type, PopValues> TrayDict
        {
            get
            {
                return _trayDict;
            }
        }

        public static Boolean ContainsType(Type t)
        {
            return _trayDict.Keys.Contains(t);
        }

        public static Boolean HandlesEvent(Object o, PopValues flags)
        {
            if (o as ChatWindow != null)
            {
                if (((ChatWindow)o).GameNumber == 0)
                {
                    return flags.HasFlag(PopValues.PmRecieved);
                }
            }
            return _trayDict[o.GetType()].HasFlag(flags);
        }


        static TrayFlags()
        {
            _trayDict.Add(typeof(ChatWindow), PopValues.BuddyJoinedGame | PopValues.BuddyLeftGame | PopValues.KeywordTyped | PopValues.PmRecieved);

            _trayDict.Add(typeof(GameListWindow), PopValues.GameCreated);

            _trayDict.Add(typeof(UserListWindow), PopValues.BuddyJoinedServer | PopValues.BuddyLeftServer);

            // # replaced by username
            // $ replaced by keyword
            TrayLang.Add(PopValues.PmRecieved, "You've received a private message from #!  \"$\"");
            TrayLang.Add(PopValues.BuddyJoinedServer, "# has joined the server");
            TrayLang.Add(PopValues.BuddyLeftServer, "# has left the server");
            TrayLang.Add(PopValues.KeywordTyped, "$ has been typed by #");
            TrayLang.Add(PopValues.BuddyJoinedGame, "# has joined the game");
            TrayLang.Add(PopValues.BuddyLeftGame, "# has left the game");
            TrayLang.Add(PopValues.GameCreated, "# has created a game: $");
        }
    }
}
