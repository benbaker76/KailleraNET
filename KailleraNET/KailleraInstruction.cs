using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Net;
using log4net;

namespace KailleraNET
{
    public enum KailleraInstructionID : byte
    {
        UserLeave = 1,
        UserJoined = 2,
        UserLoginRequest = 3,
        UserLoginSuccess = 4,
        Ping = 5,
        Pong = 6,
        PartylineChat = 7,
        GameChat = 8,
        ClientTimeoutReset = 9,
        GameCreate = 10,
        PlayerLeave = 11,
        PlayerJoin = 12,
        ExistingPlayersList = 13,
        GameStatusUpdate = 14,
        KickPlayer = 15,
        GameClosed = 16,
        GameStart = 17,
        BufferedPlayValues = 18,
        CachedBufferedPlayValues = 19,
        PlayerDrop = 20,
        PlayerReady = 21,
        UserLoginStatus = 22,
        MessageOfTheDay = 23,
    }

    /// <summary>
    /// Base class for a kaillera packet - note that this class is abstract
    /// and cannot be instantiated.  Each packet class inherits from this class
    /// Note:  Instruction classes include the "packed_instruction" header
    /// </summary>
    public abstract class KailleraInstruction
    {
        public byte Id { get; set; }
        public int Length { get; protected set; } //Length in bytes
        public bool UserSent;
        public static short SerialNum = 0;
        protected string Username;
        public short Serial;
        public int HeaderLength;
        public static ILog Log = LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        public int InstructionLength
        {
            get
            {
                return Length + HeaderLength;
            }
            private set { }
        }


        public KailleraInstruction(byte id, bool user, string username = "\0")
        {
            Log.Info($"Creating Id: {(KailleraInstructionID)id} SerialNum: {SerialNum}");

            Id = id;
            UserSent = user;
            Length = 1; //id
            Username = username;
            if (Username[Username.Length - 1] != '\0')
                Username += '\0';
            Length += Username.Length;
            HeaderLength = 2 + 2; //user, serial
        }

        public KailleraInstruction()
        {
        }

        public void AddBytes(string content, ref byte[] buff, int index)
        {
            Length += content.Length;
            Array.Copy(Encoding.UTF8.GetBytes(content), 0, buff, index, content.Length);
        }

        public void AddByte(byte content, ref byte[] buff, int index)
        {
            Length += 1;
            buff[index] = content;
        }

        public void AddBytes(byte[] content, ref byte[] buff, int index, int length)
        {
            Length += content.Length;
            Array.Copy(content, 0, buff, index, content.Length);
        }

        public abstract byte[] ToBytes();

        /// <summary>
        /// Adds header to the instruction -
        /// Serial, length, id, and user if required
        /// </summary>
        /// <param name="buff">Array to add buffer to</param>
        /// <returns>current index of array</returns>
        public byte[] HeaderToByte()
        {
            byte[] buff = new byte[4];
            Array.Copy(BitConverter.GetBytes(SerialNum), buff, 2);
            Array.Copy(BitConverter.GetBytes(Length), 0, buff, 2, 2); //length+2 for 
            return buff;
        }
    }
}
