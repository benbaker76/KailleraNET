using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;

namespace KailleraNET
{
    public enum UserType
    {
        User,
        Buddy,
        Ignored
    }

    public class User : IComparable
    {
        public String Name { get; set; }
        public int Ping;
        public int Status;
        public int Id;
        public byte Connection;
        public UserType Category { get; set; }

        public int SortOrder { get; set; }

        public User(String name, int ping, int status, int id, byte connection)
        {
            this.Category = UserType.User;
            this.Name = name;
            this.Ping = ping;
            this.Status = status;
            this.Id = id;
            this.Connection = connection;
        }

        public User()
        {
            this.Category = UserType.User;
        }

        public static User ParseUserJoined(byte[] msg, int offset)
        {
            User user = new User();
            
            offset++;
            
            int endName = offset;
            
            StringBuilder stringBuilder = new StringBuilder();
            
            while (msg[offset] != 0)
                stringBuilder.Append((char)msg[offset++]);

            user.Name = stringBuilder.ToString();
            
            offset++;

            user.Id = BitConverter.ToInt16(msg, offset);
            offset += 2;
            user.Ping = BitConverter.ToInt32(msg, offset);
            offset += 4;
            user.Connection = msg[offset];

            return user;
        }

        public int CompareTo(Object obj)
        {
            return CompareToName(obj);

        }

        public int CompareToName(Object obj)
        {
            User user = obj as User;

            return Name.CompareTo(user.Name);
        }

        public override string ToString()
        {
            return Name;
        }
    }
}
