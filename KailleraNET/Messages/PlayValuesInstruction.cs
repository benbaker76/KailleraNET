using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KailleraNET.Messages
{
    public class PlayValuesInstruction : KailleraInstruction
    {
        // gameData is your raw user/dataId/… bytes
        private readonly byte[] _gameData;
        private readonly byte[] _fullPayload;

        public PlayValuesInstruction(byte[] gameData)
            : base((byte)KailleraInstructionID.BufferedPlayValues, true)
        {
            _gameData = gameData;

            // Build payload = [00][2B dataLength][gameData…]
            using var ms = new MemoryStream();
            using var bw = new BinaryWriter(ms);
            bw.Write((byte)0x00);                    // empty string marker
            bw.Write((ushort)_gameData.Length);      // dataLength (LE)
            bw.Write(_gameData);                     // actual data
            _fullPayload = ms.ToArray();

            HeaderLength = 4;                        // serial(2) + length(2)
            Length = 1 + _fullPayload.Length;        // 1 byte for ID + fullPayload
        }

        public override byte[] ToBytes()
        {
            // total = HeaderLength + Length
            byte[] buffer = new byte[HeaderLength + Length];

            // 1) Serial (your assigned value)
            Array.Copy(BitConverter.GetBytes(this.Serial), 0, buffer, 0, 2);

            // 2) Length (1 for ID + fullPayload)
            Array.Copy(BitConverter.GetBytes((short)Length), 0, buffer, 2, 2);

            // 3) ID = 0x12
            buffer[4] = this.Id;

            // 4) The payload we built: [00][dataLen][gameData…]
            Array.Copy(_fullPayload, 0, buffer, 5, _fullPayload.Length);

            return buffer;
        }
    }
}
