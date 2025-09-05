using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;

namespace KailleraNET
{
    public class Game
    {
        public string Name { get; set; }
        public int Id { get; set; }
        //[Browsable(false)]
        public string EmuName;
        public int NumPlayers;
        public int MaxPlayers;
        public byte Status;    //Bytes 1 and/or 2 set

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string prop = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(prop));

        private UserList _users = new UserList();
        public UserList Users
        {
            get => _users;
            set { _users = value; OnPropertyChanged(); OnPropertyChanged(nameof(PlayerNum)); }
        }

        private User _hostUser;
        public User HostUser
        {
            get => _hostUser;
            set { _hostUser = value; OnPropertyChanged(); }
        }

        private User _currentUser;
        public User CurrentUser
        {
            get => _currentUser;
            set { _currentUser = value; OnPropertyChanged(); OnPropertyChanged(nameof(PlayerNum)); }
        }

        public int TimeBand { get; set; }

        public Game()
        {
        }

        [Browsable(false)]
        public int PlayerNum
        {
            get { return GetPlayerNum(CurrentUser); }
        }

        public int GetPlayerNum(User user)
        {
            return Users.Users.IndexOf(user);
        }

        /// <summary>
        /// Constructor for creating a game with a specific id
        /// Called when user creates new game
        /// </summary>
        /// <param name="id"></param>
        public Game(int id)
        {
            this.Id = id;
        }

        private string _userCount;

        public string UserCount
        {
            get
            {
                return _userCount;
            }
            set
            {
                if (value == null || !value.Contains('/'))
                    return;

                _userCount = value;
                string[] playerCount = _userCount.Split('/');
                NumPlayers = int.Parse(_userCount[0].ToString());
                MaxPlayers = int.Parse(playerCount[1].ToString());
            }
        }
    }
}
