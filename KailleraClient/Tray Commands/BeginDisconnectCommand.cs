using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Input;
using System.Windows;

namespace KailleraClient
{
    public class BeginDisconnectCommand : ICommand
    {
        public void Execute(object parameter)
        {
            if (MessageBox.Show("Disconnect and Close Application?", "Disconnect?", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                KailleraWindowManager.GetInstance().ShutDown();
        }

        public Boolean CanExecute(object parameter)
        {
            return true;
        }

        public event EventHandler CanExecuteChanged;
    }
}
