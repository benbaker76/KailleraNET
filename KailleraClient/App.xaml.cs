using Hardcodet.Wpf.TaskbarNotification;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using NotifyIcon = System.Windows.Forms.NotifyIcon;

namespace KailleraClient
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        KailleraTrayManager k;
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            log4net.Config.XmlConfigurator.Configure();
            KailleraNET.KailleraManager.Log.Info("Kaillera Client Started");

            TaskbarIcon tb = (TaskbarIcon)FindResource("KailleraNotifyIcon");

            //Starts the tray notification manager with the default Kaillera Icon
            k = KailleraTrayManager.Instance;
            k.SetIcon(tb);
        }
    }
}
