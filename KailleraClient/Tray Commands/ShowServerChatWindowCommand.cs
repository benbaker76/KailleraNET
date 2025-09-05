using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Input;

namespace KailleraClient
{
    public class ShowServerChatWindowCommand : ICommand
    {
        public void Execute(object parameter)
        {
            var k = KailleraWindowManager.GetInstance();
            k.ShowServerChatWindow();
        }

        public Boolean CanExecute(object parameter)
        {
            return true;
        }

        public event EventHandler CanExecuteChanged;
    }
}

