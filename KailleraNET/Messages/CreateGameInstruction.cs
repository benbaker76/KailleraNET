using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KailleraNET.Messages
{
    public class CreateGameInstruction : KailleraInstruction
    {
        private string _gameName;

        public CreateGameInstruction(string name = "Test\0")
            : base(10, false)
        {
            this._gameName = name;
            Length += _gameName.Length + 1 + 4; //emu name, id
        }

        public override byte[] ToBytes()
        {
            byte[] header = HeaderToByte();
            byte[] buffer = new byte[Length + header.Length];

            Array.Copy(header, buffer, header.Length);

            int i = header.Length;

            buffer[i++] = Id;
            buffer[i++] = 0; //Username

            Array.Copy(Encoding.UTF8.GetBytes(_gameName), 0, buffer, i, _gameName.Length);

            i += _gameName.Length;

            buffer[i++] = 0;

            unchecked
            {
                buffer[i++] = (byte)-1;
                buffer[i++] = (byte)-1;
                buffer[i++] = (byte)-1;
                buffer[i++] = (byte)-1;
            }

            return buffer;
        }
    }
}
