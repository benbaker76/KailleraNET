using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.ComponentModel;
using System.Windows.Data;
using System.Collections.ObjectModel;
using KailleraClient.Windows;
using KailleraClient.Hotkeys;
using System.Windows.Input;

using KailleraNET;

namespace KailleraClient.ViewModels
{
    class UsersViewModel
    {
        private ObservableCollection<User> _userList;

        public UserListWindow UserListWindow = new UserListWindow();

        public ObservableCollection<User> UserList
        {
            get
            {
                return _userList;
            }
        }

        public delegate void AddBuddyListDelegate(User user);
        public AddBuddyListDelegate AddBuddyList;

        private ICollectionView _usersView;

        public UsersViewModel()
        {
            _userList = new ObservableCollection<User>();
            _usersView = CollectionViewSource.GetDefaultView(UserList);
            _usersView.GroupDescriptions.Add(new PropertyGroupDescription("Category"));
            _usersView.SortDescriptions.Add(new SortDescription("SortOrder", ListSortDirection.Descending));
            _usersView.SortDescriptions.Add(new SortDescription("Name", ListSortDirection.Ascending));

            UserListWindow.UserListBox.ItemsSource = UserList;
            UserListWindow.UserListBox.MouseDoubleClick += UserListWindow.SendPMs;

            KailleraTrayManager.Instance.AddActiveWindow(UserListWindow);

            UserListWindow.AddBuddyList += AddBuddy;
            UserListWindow.Show();
        }

        /// <summary>
        /// Updates the observable collection with the user list
        /// </summary>
        /// <param name="gb"></param>
        public void UpdateUsers(List<User> users)
        {
            UserList.Clear();

            foreach (var user in users)
            {
                UserList.Add(user);
            }
        }

        /// <summary>
        /// Closes the users window
        /// </summary>
        public void Close()
        {
            UserListWindow.Close();
        }

        /// <summary>
        /// Refreshes the list
        /// </summary>
        public void RefreshList()
        {
            var tempList = new List<User>(UserList);
            UpdateUsers(tempList);
        }

        public void AddBuddy(User user)
        {
            if (AddBuddyList != null)
            {
                AddBuddyList(user);
            }
        }
    }
}
