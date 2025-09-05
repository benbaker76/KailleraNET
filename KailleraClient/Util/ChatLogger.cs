using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;
using System.Text.RegularExpressions;

using KailleraNET;

namespace KailleraClient.Util
{
    /// <summary>
    /// Manages all of the chat logs
    /// </summary>
    public class ChatLogger
    {
        private static List<ChatLogger> _chatLoggers = new List<ChatLogger>();

        private int _id;

        private String _logStr;

        /// <summary>
        /// Gets chat logger, null for main chat
        /// </summary>
        /// <param name="game"></param>
        /// <returns></returns>
        public static ChatLogger GetLog(Game game)
        {
            // Main chat logger
            if (game == null)
            {
                var mainLogger = _chatLoggers.FirstOrDefault(logger => logger._id == 0);

                if (mainLogger == null)
                    return new ChatLogger(null);

                return mainLogger;
            }

            var gameLogger = _chatLoggers.FirstOrDefault(logger => logger._id == game.Id);

            if (gameLogger == null)
                return new ChatLogger(game);

            return gameLogger;
        }

        private ChatLogger(Game game)
        {
            if (game == null)
            {
                _id = 0;
                _chatLoggers.Add(this);
                _logStr = (DateTime.Now.ToShortDateString() + "-ServerChat.txt").Replace("/", "-");

            }
            else
            {
                _id = game.Id;
                _logStr = (DateTime.Now.ToShortDateString() + "-" + game.Name + ".txt").Replace("/", "-");
            }

        }

        public void LogChat(string msg)
        {
            string fileName = Path.Combine("Data", CleanInput(_logStr));

            if (!File.Exists(fileName))
                File.Create(fileName);

            try
            {
                using (var log = File.AppendText(fileName))
                {
                    try
                    {
                        log.WriteLine(DateTime.Now.ToString() + ": " + msg);
                    }
                    catch
                    {
                    }
                    finally
                    {
                        log.Flush();
                    }
                }
            }
            catch
            {
            }
        }

        static string CleanInput(string strIn)
        {
            // Replace invalid characters with empty strings. 
            return Regex.Replace(strIn, @"[^\w\.@-]", "");
        }
    }
}
