using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace KailleraNET.Instructions
{
    public class LoginSuccess
    {
        /// <summary>
        /// Parses LoginSuccess instructions for users
        /// and adds them to the UserList
        /// </summary>
        /// <param name="content">Byte array containing
        /// all recieved buffer</param>
        /// <param name="users">Userlist to add to</param>
        /// returns index of beginning of gamelist
        /// <param name="games">Game list to add 
        /// games to</param>
        /// <param name="currIndex">index of buffer to
        /// begin parsing</param>
        public static void ParseUsersGames(byte[] content, ref UserList users, ref GameList games, int currIndex)
        {
            currIndex += 2;
            int numUsers = BitConverter.ToInt32(content, currIndex);
            currIndex += 4;
            int numGames = BitConverter.ToInt32(content, currIndex);
            currIndex += 4;

            //Parse the users
            for (int i = 0; i < numUsers; i++)
            {
                User user = new User();
                StringBuilder userName = new StringBuilder();

                while (content[currIndex] != 0)
                    userName.Append((char)content[currIndex++]);

                user.Name = userName.ToString();
                currIndex++;
                user.Ping = BitConverter.ToInt32(content, currIndex);
                currIndex += 4;
                user.Status = content[currIndex];
                currIndex++;
                user.Id = BitConverter.ToInt16(content, currIndex);
                currIndex += 2;
                user.Connection = content[currIndex++];

                users.AddUser(user);
            }

            //Now for the games
            for (int i = 0; i < numGames; i++)
            {
                Game game = new Game();

                StringBuilder gamename = new StringBuilder();
                while (content[currIndex] != 0)
                    gamename.Append((char)content[currIndex++]);

                game.Name = gamename.ToString();
                currIndex++;
                game.Id = BitConverter.ToInt32(content, currIndex);
                currIndex += 4;
                StringBuilder emuName = new StringBuilder();

                while (content[currIndex] != 0)
                    emuName.Append((char)content[currIndex++]);

                game.EmuName = emuName.ToString();
                currIndex++;
                StringBuilder hostUser = new StringBuilder();

                while (content[currIndex] != 0)
                    hostUser.Append((char)content[currIndex++]);

                currIndex++;

                StringBuilder usersStr = new StringBuilder();

                while (content[currIndex] != 0)
                    usersStr.Append((char)content[currIndex++]);

                //Note property setter also sets game users and max users
                game.UserCount = usersStr.ToString();

                game.Status = content[++currIndex];
                games.AddGame(game);

                currIndex++;
            }
        }
    }
}
