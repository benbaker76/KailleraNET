using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Collections.ObjectModel;

namespace KailleraNET
{
    /// <summary>
    /// List of games
    /// </summary>
    public class GameList
    {
        private ObservableCollection<Game> _games = new ObservableCollection<Game>();

        public ObservableCollection<Game> Games
        {
            get
            {
                return _games;
            }
        }

        public int NumGames;

        public void AddGame(Game game)
        {
            NumGames++;
            _games.Add(game);
        }

        public void RemoveGame(Game game)
        {
            NumGames--;
            _games.Remove(game);
        }

        public Game GetGameFromID(int id)
        {
            for (int i = 0; i < NumGames; i++)
            {
                if (_games[i].Id == id)
                    return _games[i];
            }

            return null;
        }
    }
}
