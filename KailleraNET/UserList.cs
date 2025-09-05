using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KailleraNET
{
    public class UserList
    {
        public List<User> Users = new List<User>();
        public int NumUsers;
        private UserList _users;

        public UserList()
        {
        }

        /// <summary>
        /// Copy constructor to avoid modified collections during iteration
        /// </summary>
        /// <param name="users_2"></param>
        public UserList(UserList users)
        {
            foreach (var user in users.Users)
                AddUser(user);
        }

        public void AddUser(User user)
        {
            NumUsers++;
            Users.Add(user);
        }

        public void RemoveUser(User user)
        {
            NumUsers--;
            Users.Remove(user);
        }

        /// <summary>
        /// Returns a user object from the user's name.
        /// Useful for getting the users in games as only
        /// names are sent by the server
        /// </summary>
        /// <param name="name">The name of the user</param>
        /// <returns>The user with the name, or null if not found</returns>
        public User GetUserFromName(string name)
        {
            for (int i = 0; i < NumUsers; i++)
            {
                if (Users[i].Name.Equals(name))
                    return Users[i];
            }

            return null;
        }

        public User GetUserFromID(int id)
        {
            for (int i = 0; i < NumUsers; i++)
            {
                if (Users[i].Id == id)
                    return Users[i];
            }

            return null;
        }
    }
}
