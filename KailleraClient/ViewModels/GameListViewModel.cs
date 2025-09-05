using Microsoft.VisualBasic.ApplicationServices;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Threading;

using KailleraClient.Windows;

using KailleraNET;
using KailleraNET.Messages;

namespace KailleraClient.ViewModels
{
    /// <summary>
    /// View model for the games list
    /// </summary>
    public class GameListViewModel
    {
        public GameListWindow GameListWindow;
        public GameList GameList;

        public delegate void JoinGameDelegate(Game game);
        public JoinGameDelegate JoinGame;

        private ObservableCollection<Game> _games = new ObservableCollection<Game>();

        public ObservableCollection<Game> Games
        {
            get
            {
                return _games;
            }
            set
            {
                value = _games;
            }
        }


        public GameListViewModel()
        {
            GameListWindow = new GameListWindow();
            GameListWindow.DataContext = _games;
            GameListWindow.GameListGrid.ItemsSource = Games;
            GameListWindow.GameListGrid.MouseDoubleClick += OnGameSelected;
            KailleraTrayManager.Instance.AddActiveWindow(GameListWindow);
            GameListWindow.Show();
        }

        /// <summary>
        /// Updates the games collection
        /// </summary>
        /// <param name="games"></param>
        public void OnGamesChanged(object sender, KailleraGamesChangedArgs e)
        {
            Application.Current.Dispatcher.BeginInvoke(new Action(() => ClearAddGames(e.Games)));
        }

        private void ClearAddGames(GameList games)
        {
            this._games.Clear();

            foreach (Game game in games.Games)
                this._games.Add(game);
        }

        public void CloseWindow()
        {
            GameListWindow.Close();
        }

        /// <summary>
        /// Fires game selected event
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        public void OnGameSelected(object sender, RoutedEventArgs e)
        {
            if (JoinGame != null)
            {
                JoinGame((Game)GameListWindow.GameListGrid.SelectedItem);
            }
        }
    }
}
