using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Net;
using System.Net.Sockets;

namespace KailleraNET
{
    /// <summary>
    /// UDPMessenger handles the packing and sending of kaillera messages
    /// Also recieves messages from server
    /// </summary>
    public class UDPMessenger
    {
        public static log4net.ILog Log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        private static Object _mutex = new Object();

        //Change back to private
        public List<KailleraInstruction> Instructions = new List<KailleraInstruction>();
        private IPEndPoint _ip;

        public UDPMessenger(IPEndPoint ip, params KailleraInstruction[] instructions)
        {
            foreach (KailleraInstruction k in instructions)
            {
                k.Serial = KailleraInstruction.SerialNum++;
                Instructions.Add(k);
            }

            _ip = ip;
        }

        public UDPMessenger(IPEndPoint ip, List<KailleraInstruction> kList)
        {

            Instructions = kList;
            _ip = ip;
        }

        public UDPMessenger(IPEndPoint ip)
        {
            _ip = ip;
        }

        public byte[] Receive(UdpClient client)
        {
            return client.Receive(ref _ip);
        }

        /// <summary>
        /// Adds messages to the list to be sent
        /// </summary>
        /// <param name="ki"></param>
        public void AddMessages(params KailleraInstruction[] ki)
        {
            foreach (KailleraInstruction k in ki)
                Instructions.Add(k);
        }

        /// <summary>
        /// Sends out Messages - instance method
        /// </summary>
        public void SendMessages(UdpClient client)
        {
            lock (_mutex)
            {
                Instructions.Reverse(); //Newest messages are sent first in kaillera protocol

                //Let's first calculate the total size of the byte buffer
                int bytebuffersize = 1;  //Byte for number of instructions
                foreach (KailleraInstruction k in Instructions)
                    bytebuffersize += k.Length + k.HeaderLength;

                //Initiate the byte array
                Byte[] buffer = new Byte[bytebuffersize];

                //This should always be less than 255!  Error otherwise
                buffer[0] = (Byte)Instructions.Count;
                int currIndex = 1;

                //Now copy in the array from each instruction
                foreach (KailleraInstruction k in Instructions)
                {
                    k.Serial = KailleraInstruction.SerialNum++;
                    Byte[] InstructArray = k.ToBytes();
                    InstructArray.CopyTo(buffer, currIndex);
                    currIndex += k.Length;
                }

                //Now we are ready to send

                //Race condition:  Client exits but still has another messsage to send
                //We need to make sure this client is not disposed, it if it is it cannot be used
                try
                {
                    string bufferString = string.Join(" ", buffer.Select(b => b.ToString("X2")));
                    Log.Info($"Sending {bufferString}");

                    client.Send(buffer, buffer.Length, _ip);
                }
                catch (ObjectDisposedException e)
                {
                }

                Instructions.Clear();
            }
        }

        /// <summary>
        /// Static method for sending out kaillera message - DO NOT USE if connection is already established - it will not work
        /// because multiple UDP clients cannot bind
        /// </summary>
        /// <param name="ki"></param>
        /// <param name="address"></param>
        /// <param name="localAddress"></param>
        public static void SendMessage(KailleraInstruction ki, IPEndPoint address, IPEndPoint localAddress)
        {
            lock (_mutex)
            {
                byte[] buffer = new byte[ki.Length + 4];
                buffer[0] = 1;
                byte[] instructArray = ki.ToBytes();
                instructArray.CopyTo(buffer, 1);
                UdpClient client = new UdpClient(localAddress);
                client.Send(buffer, buffer.Length, address);
                client.Close();
            }
        }

        /// <summary>
        /// Static method for sending out kaillera messages - DO NOT USE if connection is already established - it will not work
        /// </summary>
        /// <param name="instructions">List of instructions</param>
        /// <param name="address">Server and port to send messages to</param>

        public static void SendMessages(List<KailleraInstruction> instructions, IPEndPoint address, UdpClient sender)
        {
            lock (_mutex)
            {
                instructions.Reverse(); //Newest messages are sent first in kaillera protocol

                //Let's first calculate the total size of the byte buffer
                int bytebuffersize = 1;  //Byte for number of instructions
                foreach (KailleraInstruction k in instructions)
                {

                    k.Serial = KailleraInstruction.SerialNum++;
                    bytebuffersize += k.Length + k.HeaderLength; //Length of body + serialnum + lengthnum + id(included) + username(included)
                }

                //Initiate the byte array
                Byte[] buffer = new Byte[bytebuffersize];

                //This should always be less than 255!  Error otherwise
                buffer[0] = (Byte)instructions.Count;
                int currIndex = 1;

                //Now copy in the array from each instruction
                foreach (KailleraInstruction k in instructions)
                {
                    Byte[] InstructArray = k.ToBytes();
                    string s = Encoding.ASCII.GetString(InstructArray);
                    InstructArray.CopyTo(buffer, currIndex);
                    currIndex += k.Length;
                }

                sender.Send(buffer, buffer.Length, address);
            }
        }
    }
}
