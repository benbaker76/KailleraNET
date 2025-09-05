using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Input;

namespace KailleraClient
{
    /// <summary>
    /// Comand to leave the current game
    /// </summary>
    public class LeaveGameCommand : ICommand
    {
        public void Execute(object parameter)
        {
            KailleraWindowManager.GetInstance().ExitGame();
        }

        public Boolean CanExecute(object parameter)
        {
            return true;
        }

        public event EventHandler CanExecuteChanged;
    }
}
