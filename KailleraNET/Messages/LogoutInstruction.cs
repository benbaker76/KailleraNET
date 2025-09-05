using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KailleraNET.Instructions
{
    /// <summary>
    /// Instruction to log out of the kaillera server
    /// </summary>
    public class Logout : KailleraInstruction
    {
        public string ExitMessage = "Using KailleraNET 0.2! New client coming soon! http://goo.gl/q2Tzz";

        public Logout()
            : base(1, false)
        {
            Length += 2 + ExitMessage.Length + 1; //Irrelevant id field, exit message length, null character
        }

        public override byte[] ToBytes()
        {
            //A value of -1 is used to denote a unnecessary field
            unchecked
            {
                byte[] buffer = new byte[Length + 4];
                Array.Copy(HeaderToByte(), buffer, 4);
                int i = HeaderLength++;
                buffer[i++] = Id;
                buffer[i++] = 0;

                buffer[i++] = (byte)-1;
                buffer[i++] = (byte)-1;

                Array.Copy(Encoding.UTF8.GetBytes(ExitMessage), 0, buffer, i, ExitMessage.Length);
                buffer[i + ExitMessage.Length] = 0;

                return buffer;
            }
        }
    }
}
