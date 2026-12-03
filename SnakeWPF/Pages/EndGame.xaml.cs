using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace SnakeWPF.Pages
{
    /// <summary>
    /// Interaction logic for EndGame.xaml
    /// </summary>
    public partial class EndGame : Page
    {
        public EndGame()
        {
            InitializeComponent();
            name.Content = MainWindow.mainWindow.ViewModelUserSettings.Name;

            if (MainWindow.mainWindow.ViewModelGames != null)
            {
                top.Content = MainWindow.mainWindow.ViewModelGames.Top;
                int myId = MainWindow.mainWindow.ViewModelGames.IdSnake;
                var mySnake = MainWindow.mainWindow.ViewModelGames.SnakesPlayers
                    .FirstOrDefault(s => s.IdSnake == myId);
                glasses.Content = mySnake != null ? $"{mySnake.Points.Count - 3} glasses" : "0 glasses";
            }
        }

        private void OpenHome(object sender, RoutedEventArgs e)
        {
            MainWindow.mainWindow.StopReceiver();
            MainWindow.mainWindow._gameOpened = false;
            MainWindow.mainWindow.OpenPage(MainWindow.mainWindow.Home);
        }
    }
}