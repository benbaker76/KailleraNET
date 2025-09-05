using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.ComponentModel;
using KailleraNET;

namespace KailleraClient.Windows
{
    /// <summary>
    /// Interaction logic for Window1.xaml
    /// </summary>
    public partial class GameListWindow : Window
    {
        private static readonly HashSet<string> _ignoredProperties =
            new() { /* nameof(Game.PlayerNum), */ nameof(Game.CurrentUser), nameof(Game.Users) };

        public delegate void CreateGameDelegate();
        public delegate void JoinGameDelegate(Game game);
        public delegate void StartGameDelegate();

        public CreateGameDelegate CreateGame;
        public JoinGameDelegate JoinGame;
        public StartGameDelegate StartGame;

        public GameListWindow()
        {
            Closing += Window_Closing;
            InitializeComponent();
        }

        /// <summary>
        /// Hides the window and does not close it
        /// Code from: http://balajiramesh.wordpress.com/2008/07/24/hide-a-window-instead-of-closing-it-in-wpf/
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private void Window_Closing(object sender, CancelEventArgs e)
        {
            var ui = Application.Current.Dispatcher;

            ui.BeginInvoke(DispatcherPriority.Background, (DispatcherOperationCallback)delegate (object o)
            {
                Hide();
                return null;
            }, null);

            //Do not close application
            e.Cancel = true;
        }

        private void CreateGameButton_Click(object sender, RoutedEventArgs e)
        {
            if (CreateGame != null)
                CreateGame();
        }

        private void JoinGameButton_Click(object sender, RoutedEventArgs e)
        {
            if (GameListGrid.SelectedItem != null)
            {
                Game selectedGame = (Game)GameListGrid.SelectedItem;
                JoinGame?.Invoke(selectedGame);
            }
        }

        private void StartGameButton_Click(object sender, RoutedEventArgs e)
        {
            if (StartGame != null)
                StartGame();
        }

        private void GameListGrid_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            if (_ignoredProperties.Contains(e.PropertyName))
                e.Cancel = true;
        }
    }
}
