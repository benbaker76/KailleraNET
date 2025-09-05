using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KailleraNET.Messages
{
    /// <summary>
    /// Message sent from client to server to join a particular game
    /// </summary>
    public class JoinGameInstruction : KailleraInstruction
    {
        //The game to join
        private int _gameID;

        public JoinGameInstruction(int gameID) : base(12, false)
        {
            this._gameID = gameID;
            Length += 4 + 1 + 4 + 2 + 1; //GameID, Irrelevant username, ping, user_id, connection
        }

        /// <summary>
        /// Emulinker treats the packet as a join game request
        /// if username.length == 0 && ping == 0 && userID = 0xFFFF
        /// </summary>
        /// <returns></returns>
        public override byte[] ToBytes()
        {
            byte[] header = HeaderToByte();
            byte[] buffer = new byte[Length + header.Length];

            Array.Copy(header, buffer, header.Length);

            int i = header.Length;

            buffer[i++] = (byte)Id;
            buffer[i++] = (byte)0; // Username in header

            Array.Copy(BitConverter.GetBytes(_gameID), 0, buffer, i, 4);

            i += 4;
            buffer[i++] = 0; // username

            // ping
            Array.Copy(BitConverter.GetBytes(0), 0, buffer, i, 4);

            i += 4;

            // -1 is used for irrelevant fields
            unchecked
            {
                buffer[i++] = (byte)-1; // userID
                buffer[i++] = (byte)-1; // userID
                buffer[i++] = (byte)1; // connection TODO: make this actual connection
            }

            return buffer;
        }
    }
}
