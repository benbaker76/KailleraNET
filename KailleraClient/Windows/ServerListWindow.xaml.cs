using KailleraNET;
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

namespace KailleraClient.Windows
{
    /// <summary>
    /// Interaction logic for Window1.xaml
    /// </summary>
    public partial class ServerListWindow : Window
    {
        private static readonly HashSet<string> _ignoredProperties =
            new() { nameof(Server.Host), nameof(Server.Host) };

        public ServerListWindow()
        {
            InitializeComponent();
        }

        private void ServerListGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
        }

        private void SelectButton_Click(object sender, RoutedEventArgs e)
        {
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
        }

        private void ServerListGrid_AutoGeneratingColumn(object sender, DataGridAutoGeneratingColumnEventArgs e)
        {
            if (_ignoredProperties.Contains(e.PropertyName))
                e.Cancel = true;
        }

    }
}
