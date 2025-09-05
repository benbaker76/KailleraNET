using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KailleraNET.Messages
{
    /// <summary>
    /// Instruction to leave a game
    /// </summary>
    public class LeaveGameInstruction : KailleraInstruction
    {
        public LeaveGameInstruction(string username) : base(11, true, username)
        {
            Length += 1 + 2;
        }

        public override byte[] ToBytes()
        {
            byte[] header = HeaderToByte();
            byte[] buffer = new byte[Length];
            Array.Copy(header, buffer, header.Length);
            int i = header.Length;
            buffer[i++] = Id;
            buffer[i++] = 0;

            //-1 is used for irrelevant fields
            unchecked
            {
                buffer[i++] = (byte)-1;
                buffer[i++] = (byte)-1;
            }

            return buffer;
        }
    }
}
