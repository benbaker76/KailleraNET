using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using Hardcodet.Wpf.TaskbarNotification;
using System.Drawing;
using System.Windows.Input;
using KailleraClient.Util;

using KailleraNET;

namespace KailleraClient
{
    /// <summary>
    /// Handles the tray icon and associated events - implements Singleton pattern
    /// </summary>

    public class KailleraTrayManager
    {
        public static log4net.ILog Log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        private TrayFlags.PopValues _currentEvent;

        private static KailleraTrayManager _instance;

        private string _keyword = null;
        private User _targetUser = null;

        /// <summary>
        /// Accessor that always returns the same instance
        /// </summary>
        public static KailleraTrayManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new KailleraTrayManager();
                }
                return _instance;
            }
        }


        /// <summary>
        /// Private constructor to prevent multiple instances
        /// </summary>
        private KailleraTrayManager()
        {
        }

        public delegate void TrayClickedDelegate();

        public TrayClickedDelegate TrayClicked;

        /// <summary>
        /// Current window to re-activate when clicked
        /// </summary>
        private List<Window> _activeWindow = new List<Window>();

        private TaskbarIcon _taskbarIcon;

        /// <summary>
        /// Sets/gets the active window for the tray manager.
        /// This will be expanded to multiple windows in the future
        /// </summary>
        public void AddActiveWindow(Window value)
        {
            if (!TrayFlags.ContainsType(value.GetType()))
                return;

            _activeWindow.Add(value);
        }

        public void ClearWindows()
        {
            _activeWindow.Clear();
        }

        public void RemoveWindow(Window w)
        {
            if (_activeWindow.Contains(w))
                _activeWindow.Remove(w);
        }

        public KailleraWindowManager WindowManager;

        public void SetIcon(TaskbarIcon currIcon)
        {
            _taskbarIcon = currIcon;
            _taskbarIcon.TrayLeftMouseDown += HandleTrayClick;
            _taskbarIcon.TrayBalloonTipClicked += HandleTrayClick;
        }

        /// <summary>
        /// Handles the click on the tray button
        /// Maximizes current windows 
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void HandleTrayClick(object sender, RoutedEventArgs e)
        {
            //Fire tray click event
            if (TrayClicked != null)
                TrayClicked();

            if (_currentEvent != TrayFlags.PopValues.None)
            {
                foreach (var wind in _activeWindow)
                {
                    if (TrayFlags.HandlesEvent(wind, _currentEvent))
                    {
                        wind.Visibility = Visibility.Visible;
                        wind.WindowState = WindowState.Normal;
                        wind.Show();
                    }
                }
            }

            _currentEvent = TrayFlags.PopValues.None;
        }

        /// <summary>
        /// Handles the tray event if the active window responds to any of the flag
        /// Only one event should be passed in at a time!
        /// </summary>
        /// <param name="flags"></param>
        public void HandleTrayEvent(TrayFlags.PopValues flag, User targetUser = null, string keyword = null)
        {
            if (!SettingsManager.GetInstance().IsNotifyEnabled(flag))
                return;

            foreach (Window window in _activeWindow)
            {
                if (!TrayFlags.HandlesEvent(window, flag))
                {
                    Log.Info($"Received Event: {flag}. Ignoring - {_activeWindow} Does Not Accept Event");
                    continue;
                }

                _currentEvent = flag;
                this._targetUser = targetUser;
                this._keyword = keyword;

                string msg = TrayFlags.TrayLang[_currentEvent];
                msg = msg.Replace("#", targetUser.Name);
                msg = msg.Replace("$", keyword);

                Log.Info($"Received Tray Event: {flag}, With TargetUser: {targetUser}, Message: {msg}");

                _taskbarIcon.ShowBalloonTip("Kaillera Event", msg, BalloonIcon.Info);
                return;
            }
        }


        internal void ShutDown()
        {
            _taskbarIcon.Dispose();
        }
    }
}
