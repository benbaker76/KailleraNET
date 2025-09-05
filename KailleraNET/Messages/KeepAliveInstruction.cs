using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KailleraNET.Instructions
{
    /// <summary>
    /// Instruction sent every minute to
    /// stay connected to the server
    /// </summary>
    public class KeepAliveInstruction : KailleraInstruction
    {
        public KeepAliveInstruction()
            : base(id: 0x09, user: true)
        {
            // base ctor did: Length = 1 (for the ID) + UsernameLength (here just "\0")
            // but we want exactly 1 byte of payload (the empty string), 
            // so we override:
            Length = 1 /* ID */ + 1 /* empty-string */;
            HeaderLength = 4;       // serial (2 bytes) + length (2 bytes)
        }

        public override byte[] ToBytes()
        {
            // total = HeaderLength + Length
            var buffer = new byte[HeaderLength + Length];

            // 1) Serial (assigned externally before ToBytes)
            Array.Copy(BitConverter.GetBytes(this.Serial), 0, buffer, 0, 2);

            // 2) Length (1 for ID + 1 for the “\0”)
            Array.Copy(BitConverter.GetBytes((short)Length), 0, buffer, 2, 2);

            // 3) ID = 0x09
            buffer[4] = this.Id;

            // 4) empty-string marker
            buffer[5] = 0x00;

            return buffer;
        }
    }
}
