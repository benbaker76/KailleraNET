using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KailleraNET.Messages
{
    public class PlayerReadyInstruction : KailleraInstruction
    {
        public PlayerReadyInstruction()
            : base(id: (byte)KailleraInstructionID.PlayerReady, user: true)
        {
            // After the ID you only send an "empty string" marker (0x00)
            HeaderLength = 4;     // 2B serial + 2B length
            Length = 1 + 1; // 1B ID + 1B marker
        }

        public override byte[] ToBytes()
        {
            byte[] buf = new byte[HeaderLength + Length];
            // 1) SerialNum
            Array.Copy(BitConverter.GetBytes(SerialNum), 0, buf, 0, 2);
            // 2) length (ID + marker)
            Array.Copy(BitConverter.GetBytes((short)Length), 0, buf, 2, 2);
            // 3) ID = 0x15
            buf[4] = Id;
            // 4) "empty string" marker
            buf[5] = 0x00;
            return buf;
        }
    }
}
