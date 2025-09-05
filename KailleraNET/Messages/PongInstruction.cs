using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KailleraNET.Instructions
{
    public class Pong : KailleraInstruction
    {
        public Pong()
            : base(6, false)
        {
            Length += 16;
        }

        public override byte[] ToBytes()
        {
            byte[] buffer = new byte[Length + HeaderLength];

            Array.Copy(HeaderToByte(), buffer, 4);

            buffer[4] = 6;
            buffer[5] = 0;
            buffer[6] = 0;
            buffer[7] = 0;
            buffer[8] = 0;
            buffer[9] = 0;
            buffer[10] = 1;
            buffer[11] = 0;
            buffer[12] = 0;
            buffer[13] = 0;
            buffer[14] = 2;
            buffer[15] = 0;
            buffer[16] = 0;
            buffer[17] = 0;
            buffer[18] = 3;
            buffer[19] = 0;
            buffer[20] = 0;
            buffer[21] = 0;

            return buffer;
        }
    }
}
