using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Input;
using KailleraClient.Util;

namespace KailleraClient
{
    /// <summary>
    /// Command to show the proper windows from the tray commands
    /// </summary>
    public class ShowUsersWindowCommand : ICommand
    {
        public void Execute(object parameter)
        {
            KailleraWindowManager.GetInstance().ShowUserListWindow();
        }

        public Boolean CanExecute(object parameter)
        {
            return true;
        }

        public event EventHandler CanExecuteChanged;
    }
}
