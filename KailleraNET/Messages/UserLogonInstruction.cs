using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KailleraNET.Instructions
{
    public class UserLogonInstruction : KailleraInstruction
    {
        private string _appName = "KailleraClient\0";
        private string _user;
        public Byte Connection;

        public UserLogonInstruction(string user, Byte connection) : base(3, true, user)
        {
            this._user = user + '\0';
            this.Connection = connection;
            UserSent = true;
            Length += _appName.Length + 1;
        }

        public override Byte[] ToBytes()
        {
            int currIndex = 0;
            Byte[] buffer = new Byte[HeaderLength + Length];
            Array.Copy(BitConverter.GetBytes(Serial), 0, buffer, 0, 2);    // Serial Number
            currIndex += 2;
            Array.Copy(BitConverter.GetBytes(Length), 0, buffer, currIndex, 2); // Length
            currIndex += 2;

            buffer[currIndex++] = Id;
            Array.Copy(Encoding.UTF8.GetBytes(_user), 0, buffer, currIndex, _user.Length);
            currIndex += _user.Length - 1;
            Array.Copy(Encoding.UTF8.GetBytes(_appName), 0, buffer, currIndex, _appName.Length);
            currIndex += _appName.Length;
            buffer[currIndex] = Connection;

            return buffer;
        }
    }
}
