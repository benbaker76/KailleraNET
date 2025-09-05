using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KailleraNET.Messages
{
    /// <summary>
    /// The game chat message
    /// </summary>
    public class GameChatMsgInstruction : KailleraInstruction
    {
        private string _text;

        public GameChatMsgInstruction(string text)
            : base(8, false)
        {
            this._text = text + '\0';
            Length += this._text.Length;
        }

        public override byte[] ToBytes()
        {
            //ID is listed twice!
            byte[] header = HeaderToByte();
            byte[] buffer = new byte[Length + 4];

            Array.Copy(header, buffer, header.Length);

            int i = header.Length;

            buffer[i++] = Id;
            buffer[i++] = 0;

            Array.Copy(Encoding.UTF8.GetBytes(_text), 0, buffer, i, _text.Length);

            return buffer;
        }
    }
}
