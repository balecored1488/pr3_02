using Common;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace SnakeWPF
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        public static MainWindow mainWindow;
        public ViewModelUserSettings ViewModelUserSettings = new ViewModelUserSettings();
        public ViewModelGames ViewModelGames = null;
        public static IPAddress remoteIPAddress = IPAddress.Parse("127.0.0.1");
        public static int remotePort = 5001;

        public UdpClient receivingUdpClient;
        private DispatcherTimer _receiveTimer;
        public bool _gameOpened = false;

        public Pages.Home Home = new Pages.Home();
        public Pages.Game Game = new Pages.Game();

        public MainWindow()
        {
            InitializeComponent();
            mainWindow = this;
            OpenPage(Home);
        }

        public void StartReceiver()
        {
            StopReceiver();

            try
            {
                receivingUdpClient = new UdpClient(int.Parse(ViewModelUserSettings.Port));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось занять порт: " + ex.Message);
                return;
            }

            _receiveTimer = new DispatcherTimer();
            _receiveTimer.Interval = TimeSpan.FromMilliseconds(15);
            _receiveTimer.Tick += Timer_Tick;
            _receiveTimer.Start();
        }

        public void StopReceiver()
        {
            if (_receiveTimer != null)
            {
                _receiveTimer.Stop();
                _receiveTimer = null;
            }

            try { receivingUdpClient?.Close(); } catch { }
            receivingUdpClient = null;
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (receivingUdpClient == null) return;

            try
            {
                while (receivingUdpClient.Available > 0)
                {
                    IPEndPoint remoteEP = null;
                    byte[] bytes = receivingUdpClient.Receive(ref remoteEP);
                    string returnData = Encoding.UTF8.GetString(bytes);

                    ViewModelGames = JsonConvert.DeserializeObject<ViewModelGames>(returnData);
                    if (ViewModelGames == null) continue;

                    if (ViewModelGames.SnakesPlayers.Any(s => s.GameOver))
                    {
                        if (!(frame.Content is Pages.EndGame))
                            frame.Navigate(new Pages.EndGame());
                    }
                    else
                    {
                        if (!(frame.Content is Pages.Game))
                            frame.Navigate(Game);

                        Game.CreateUI();
                    }
                }
            }
            catch (ObjectDisposedException)
            {
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка в таймере: " + ex.Message);
            }
        }

        public void OpenPage(Page PageOpen)
        {
            DoubleAnimation startAnimation = new DoubleAnimation();
            startAnimation.From = 1;
            startAnimation.To = 0;
            startAnimation.Duration = TimeSpan.FromSeconds(0.6);
            startAnimation.Completed += delegate
            {
                frame.Navigate(PageOpen);
                DoubleAnimation endAnimation = new DoubleAnimation();
                endAnimation.From = 0;
                endAnimation.To = 1;
                endAnimation.Duration = TimeSpan.FromSeconds(0.6);
                frame.BeginAnimation(OpacityProperty, endAnimation);
            };
            frame.BeginAnimation(OpacityProperty, startAnimation);
        }

        public static void Send(string datagram)
        {
            UdpClient sender = new UdpClient();
            IPEndPoint endPoint = new IPEndPoint(remoteIPAddress, remotePort);

            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(datagram);
                sender.Send(bytes, bytes.Length, endPoint);
            }
            catch (Exception ex)
            {
                Debug.WriteLine("Возникло исключение: " + ex.ToString() + "\n  " + ex.Message);
            }
            finally
            {
                sender.Close();
            }
        }

        private void EventKeyUp(object sender, KeyEventArgs e)
        {
            if (!string.IsNullOrEmpty(ViewModelUserSettings.IPAddress) &&
                !string.IsNullOrEmpty(ViewModelUserSettings.Port) &&
                (ViewModelGames != null && !ViewModelGames.SnakesPlayers.Any(s => s.GameOver)))
            {
                if (e.Key == Key.Up)
                    Send($"Up|{JsonConvert.SerializeObject(ViewModelUserSettings)}");
                else if (e.Key == Key.Down)
                    Send($"Down|{JsonConvert.SerializeObject(ViewModelUserSettings)}");
                else if (e.Key == Key.Left)
                    Send($"Left|{JsonConvert.SerializeObject(ViewModelUserSettings)}");
                else if (e.Key == Key.Right)
                    Send($"Right|{JsonConvert.SerializeObject(ViewModelUserSettings)}");
            }
        }

        private void QuitApplication(object sender, System.ComponentModel.CancelEventArgs e)
        {
            StopReceiver();
        }
    }
}