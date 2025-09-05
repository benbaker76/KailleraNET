using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows.Media;

namespace KailleraClient.Util
{
    public static class ColorUtil
    {
        /// <summary>
        /// Sets the random username color.  Edit constructor to limit, add, or change colors
        /// Note:  Light colors do not show well on white background
        /// </summary>
        public static Dictionary<int, SolidColorBrush> TxtColors = new Dictionary<int, SolidColorBrush>();

        static ColorUtil()
        {
            TxtColors.Add(0, Brushes.Black);
            TxtColors.Add(1, Brushes.Blue);
            TxtColors.Add(2, Brushes.Red);
            TxtColors.Add(3, Brushes.Green);
            TxtColors.Add(4, Brushes.MistyRose);
            TxtColors.Add(5, Brushes.SpringGreen);
            TxtColors.Add(6, Brushes.SandyBrown);
            TxtColors.Add(7, Brushes.DarkCyan);
            TxtColors.Add(8, Brushes.Purple);
            TxtColors.Add(9, Brushes.Violet);
            TxtColors.Add(10, Brushes.Orange);
            TxtColors.Add(11, Brushes.RoyalBlue);
            TxtColors.Add(12, Brushes.Olive);
            TxtColors.Add(13, Brushes.Navy);
            TxtColors.Add(14, Brushes.Firebrick);
            TxtColors.Add(15, Brushes.DarkTurquoise);
            TxtColors.Add(16, Brushes.DarkSalmon);
            TxtColors.Add(17, Brushes.DeepPink);
            TxtColors.Add(18, Brushes.OrangeRed);
            TxtColors.Add(19, Brushes.Maroon);
            TxtColors.Add(20, Brushes.Plum);
            TxtColors.Add(21, Brushes.Tomato);
            TxtColors.Add(22, Brushes.DarkViolet);
            TxtColors.Add(23, Brushes.DarkGray);
            TxtColors.Add(24, Brushes.Chocolate);
            TxtColors.Add(25, Brushes.Aquamarine);
            TxtColors.Add(26, Brushes.IndianRed);
            TxtColors.Add(27, Brushes.MidnightBlue);
            TxtColors.Add(28, Brushes.MediumSlateBlue);
        }
    }
}
