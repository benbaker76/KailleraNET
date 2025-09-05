using KailleraNET;
using KailleraNET.Messages;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace KailleraClient.Windows
{
    [Flags]
    public enum GamepadInput : byte
    {
        None = 0,
        Up = 1 << 0,
        Down = 1 << 1,
        Left = 1 << 2,
        Right = 1 << 3,
        A = 1 << 4,
        B = 1 << 5,
        C = 1 << 6
    }

    public partial class InputWindow : Window
    {
        private readonly Dictionary<int, Ellipse> _userDots = new();
        private readonly Dictionary<int, Point> _playerPositions = new();
        private readonly Dictionary<int, SolidColorBrush> _playerColors = new()
        {
            [0] = Brushes.Red,
            [1] = Brushes.Green,
            [2] = Brushes.Blue,
            [3] = Brushes.Yellow
        };

        // ★ holds the last button state we sent
        private GamepadInput _currentInput = GamepadInput.None;

        private readonly DispatcherTimer _randomTimer;
        private readonly Random _rand = new Random();

        public InputWindow()
        {
            InitializeComponent();
            Title = "Input Test";

            WireInputButtons();

            // set up the random‐timer (but don’t start it yet)
            _randomTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(100)  // e.g. 10 Hz
            };
            _randomTimer.Tick += (s, e) => GenerateRandomInput();

            // when the toggle is checked/unchecked, start/stop generating random presses:
            RandomInputButton.Checked += (s, e) => _randomTimer.Start();
            RandomInputButton.Unchecked += (s, e) => {
                _randomTimer.Stop();
                _currentInput = GamepadInput.None;
            };
        }

        public void InitPlayers()
        {
            var currentGame = KailleraWindowManager.GetInstance().CurrentGame;
            var users = currentGame.Users.Users;

            if (users == null)
                return;

            foreach (var user in users)
            {
                int playerNum = currentGame.GetPlayerNum(user);

                if (_userDots.ContainsKey(playerNum))
                    continue;

                var dot = new Ellipse
                {
                    Width = 8,
                    Height = 8,
                    Fill = _playerColors.GetValueOrDefault(playerNum, Brushes.White)
                };

                var start = new Point(128, 128);

                _userDots[playerNum] = dot;
                _playerPositions[playerNum] = start;

                Canvas.SetLeft(dot, start.X - 4);
                Canvas.SetTop(dot, start.Y - 4);
                PlayfieldCanvas.Children.Add(dot);
            }
        }

        private void WireInputButtons()
        {
            // directional
            WireButton(BtnUp, GamepadInput.Up);
            WireButton(BtnDown, GamepadInput.Down);
            WireButton(BtnLeft, GamepadInput.Left);
            WireButton(BtnRight, GamepadInput.Right);

            // diagonals
            WireButton(BtnUpLeft, GamepadInput.Up, GamepadInput.Left);
            WireButton(BtnUpRight, GamepadInput.Up, GamepadInput.Right);
            WireButton(BtnDownLeft, GamepadInput.Down, GamepadInput.Left);
            WireButton(BtnDownRight, GamepadInput.Down, GamepadInput.Right);

            // action
            WireButton(BtnA, GamepadInput.A);
            WireButton(BtnB, GamepadInput.B);
            WireButton(BtnC, GamepadInput.C);
        }

        private void WireButton(Button btn, params GamepadInput[] flags)
        {
            // when you press down, set those bits
            btn.PreviewMouseLeftButtonDown += (s, e) =>
            {
                foreach (var f in flags)
                    _currentInput |= f;
                e.Handled = true;
            };
            // when you release, clear those bits
            btn.PreviewMouseLeftButtonUp += (s, e) =>
            {
                foreach (var f in flags)
                    _currentInput &= ~f;
                e.Handled = true;
            };
            // also clear if the pointer leaves while pressed
            btn.MouseLeave += (s, e) =>
            {
                if (Mouse.LeftButton == MouseButtonState.Pressed)
                    foreach (var f in flags)
                        _currentInput &= ~f;
            };
        }

        /// <summary>
        /// Called by the random‐timer to pick a new random button+/‑direction flag set.
        /// </summary>
        private void GenerateRandomInput()
        {
            // 1) random direction (including diagonals or none)
            var dirs = new[] {
                GamepadInput.None,
                GamepadInput.Up, GamepadInput.Down, GamepadInput.Left, GamepadInput.Right,
                GamepadInput.Up|GamepadInput.Left, GamepadInput.Up|GamepadInput.Right,
                GamepadInput.Down|GamepadInput.Left, GamepadInput.Down|GamepadInput.Right
            };
            var dir = dirs[_rand.Next(dirs.Length)];

            // 2) random action button (or none)
            var acts = new[] {
                GamepadInput.None,
                GamepadInput.A, GamepadInput.B, GamepadInput.C
            };
            var act = acts[_rand.Next(acts.Length)];

            // 3) combine them
            _currentInput = dir | act;
        }

        public void UpdatePlayer(int playerNum, GamepadInput input)
        {
            if (!_playerPositions.ContainsKey(playerNum))
            {
                var dot = new Ellipse
                {
                    Width = 8,
                    Height = 8,
                    Fill = _playerColors.GetValueOrDefault(playerNum, Brushes.White)
                };
                _userDots[playerNum] = dot;
                _playerPositions[playerNum] = new Point(128, 128);
                PlayfieldCanvas.Children.Add(dot);
            }

            var pos = _playerPositions[playerNum];
            if (input.HasFlag(GamepadInput.Up)) pos.Y -= 4;
            if (input.HasFlag(GamepadInput.Down)) pos.Y += 4;
            if (input.HasFlag(GamepadInput.Left)) pos.X -= 4;
            if (input.HasFlag(GamepadInput.Right)) pos.X += 4;

            pos.X = Math.Clamp(pos.X, 4, 252);
            pos.Y = Math.Clamp(pos.Y, 4, 252);
            _playerPositions[playerNum] = pos;

            Canvas.SetLeft(_userDots[playerNum], pos.X - 4);
            Canvas.SetTop(_userDots[playerNum], pos.Y - 4);
        }

        public GamepadInput CurrentInput
        {
            get => _currentInput;
        }
    }
}
