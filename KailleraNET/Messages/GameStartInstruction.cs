using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KailleraNET.Messages
{
    public class GameStartInstruction : KailleraInstruction
    {
        public GameStartInstruction()
            : base(id: (byte)KailleraInstructionID.GameStart, user: true)
        {
            // 1 byte = ID
            // 1 byte = empty‐string marker
            // 2 bytes = 0xFFFF
            // 1 byte = 0xFF
            // 1 byte = 0xFF
            Length = 1 + 1 + 2 + 1 + 1;  // = 6
            HeaderLength = 4;                 // 2B serial + 2B length
        }

        public override byte[] ToBytes()
        {
            var buffer = new byte[HeaderLength + Length];
            // 1) SerialNum (2 bytes)
            Array.Copy(BitConverter.GetBytes(SerialNum), 0, buffer, 0, 2);
            // 2) Length (2 bytes)
            Array.Copy(BitConverter.GetBytes((short)Length), 0, buffer, 2, 2);

            int idx = 4;
            // 3) ID = 0x11
            buffer[idx++] = Id;
            // 4) empty‐string marker
            buffer[idx++] = 0x00;
            // 5) two‐byte 0xFFFF
            buffer[idx++] = 0xFF;
            buffer[idx++] = 0xFF;
            // 6) one‐byte 0xFF
            buffer[idx++] = 0xFF;
            // 7) one‐byte 0xFF
            buffer[idx++] = 0xFF;

            return buffer;
        }
    }
}