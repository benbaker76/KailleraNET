using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KailleraNET
{
    /// <summary>
    /// Class that represents an update to the UI thread
    /// </summary>
    public class GUIBundle
    {
        private UserList _users;
        public GameList Games;
        public string ChatText;
        public string GameText;
        public string MOTDText;
        public User TargetUser;
        public string TargetUserString;

        public int GameNum = 0;

        public UserList Users
        {
            get
            {
                return _users;
            }
            set
            {
                _users = value;
                _users.Users.Sort();
            }
        }
    }
}
