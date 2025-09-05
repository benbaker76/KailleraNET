using KailleraClient;
using KailleraClient.Windows;
using KailleraNET;
using log4net;
using System;
using System.Data;
using System.Diagnostics;
using System.Reflection.Metadata.Ecma335;
using System.Timers;
using System.Windows;
using System.Windows.Threading;
using static KailleraNET.KailleraManager;

namespace KailleraClient.ViewModels
{
    public class InputViewModel
    {
        public static log4net.ILog Log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        public InputWindow InputWindow;
        private KailleraManager _kailleraManager;

        // ★ timer to drive netsync at ~60 Hz
        private DispatcherTimer _syncTimer;

        public InputViewModel(KailleraManager kailleraManager)
        {
            _kailleraManager = kailleraManager;

            InputWindow = new InputWindow();
            InputWindow.DataContext = this;

            var ui = Application.Current.Dispatcher;

            _kailleraManager.PlayerReady += (sender, e) =>
            {
                // run all of this on the UI thread
                ui.BeginInvoke(new Action(() =>
                {
                    InputWindow.InitPlayers();

                    KailleraTrayManager.Instance.AddActiveWindow(InputWindow);
                    InputWindow.Show();

                    // now it's safe to create a WPF DispatcherTimer
                    _syncTimer = new DispatcherTimer
                    {
                        Interval = TimeSpan.FromMilliseconds(1000.0 / 60.0),
                    };
                    _syncTimer.Tick += (s2, e2) => SendInput(InputWindow.CurrentInput);
                    _syncTimer.Start();
                }));
            };

            // Hook receive
            _kailleraManager.DataReceived += OnDataReceived;
        }

        /// <summary>
        /// Builds and sends the Kaillera 0x12 packet for the given input.
        /// </summary>
        private void SendInput(GamepadInput input)
        {
            var kailleraManager = KailleraWindowManager.GetInstance().KailleraManager;
            var currentGame = kailleraManager.CurrentGame;
            var currentUser = kailleraManager.CurrentUser;

            if (currentUser == null)
                return;

            int playerNum = currentGame.GetPlayerNum(currentUser);

            // build the raw gameData = [userId, dataId=0, length=1, input]
            byte[] gameData = {
                (byte)playerNum,   // PlayerNum
                0x00,              // DataId = 0
                0x01,              // one‑byte payload
                (byte)input        // the flags
            };

            // wrap in your PlayValuesInstruction as earlier
            kailleraManager.SendBufferedPlayValues(gameData);

            // Also update your local UI
            //InputWindow.UpdatePlayer(playerNum, input);
        }

        private void OnDataReceived(object sender, KailleraDataPacket[] packets)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                foreach (var packet in packets)
                {
                    if (packet.Data.Length == 0)
                        continue;

                    string dataString = string.Join(" ", packet.Data.Select(b => b.ToString("X2")));
                    Log.Info($"DataReceived PlayerNum {packet.PlayerNum}, DataId: {packet.DataId}, Length: {packet.Length}, Data: {dataString}");
                    InputWindow.UpdatePlayer(packet.PlayerNum, (GamepadInput)packet.Data[0]);
                }
            });
        }

        public void Close()
        {
            InputWindow?.Close();
        }
    }
}
