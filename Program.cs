using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Common;
using Newtonsoft.Json;

namespace pr3shap
{
    internal class Program
    {

        public static List<Leaders> Leaders = new List<Leaders>();
        public static List<ViewModelUserSettings> remoteIPAddress = new List<ViewModelUserSettings>();
        public static List<ViewModelGames> viewModelGames = new List<ViewModelGames>();
        private static int localPort = 5001;
        public static int MaxSpeed = 15;
        static void Main(string[] args)
        {

            try
            {

                Thread tRec = new Thread(new ThreadStart(Receiver));
                tRec.Start();

                Thread tTime = new Thread(() => Timer(viewModelGames));
                tTime.Start();

            }
            catch (Exception ex)
            {

                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Возникло исключение: " + ex.ToString() + "\n  " + ex.Message);

            }

        }


        private static void Send()
        {

            foreach (ViewModelUserSettings User in remoteIPAddress)
            {

                UdpClient sender = new UdpClient();
                IPEndPoint endPoint = new IPEndPoint(
                    IPAddress.Parse(User.IPAddress),
                    int.Parse(User.Port));
                try
                {

                    byte[] bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(viewModelGames.Find(x => x.IdSnake == User.IdSnake)));
                    sender.Send(bytes, bytes.Length, endPoint);
                    Console.ForegroundColor = ConsoleColor.Yellow;
                    Console.WriteLine($"Отправил данные пользователю: {User.IPAddress}:{User.Port}");

                }
                catch (Exception ex)
                {

                    Console.ForegroundColor = ConsoleColor.Red;
                    Console.WriteLine("Возникло исключение: " + ex.ToString() + "\n " + ex.Message);

                }

                finally
                {
                    sender.Close();
                }

                //111111111111

            }

        }
        private static readonly object _lock = new object();
        public static void Receiver()
        {
            UdpClient receivingUdpClient = new UdpClient(localPort);
            IPEndPoint RemoteIpEndPoint = null;

            try
            {
                Console.WriteLine("Команды сервера:");

                while (true)
                {
                    byte[] receiveBytes = receivingUdpClient.Receive(ref RemoteIpEndPoint);
                    string returnData = Encoding.UTF8.GetString(receiveBytes);
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine("Получил команду: " + returnData);

                    string[] dataMessage = returnData.Split('|');
                    if (dataMessage.Length < 2) continue;

                    ViewModelUserSettings viewModelUserSettings =
                        JsonConvert.DeserializeObject<ViewModelUserSettings>(dataMessage[1]);
                    if (viewModelUserSettings == null) continue;

                    if (dataMessage[0] == "/start")
                    {
                        lock (_lock)
                        {
                            remoteIPAddress.RemoveAll(x =>
                                x.IPAddress == viewModelUserSettings.IPAddress &&
                                x.Port == viewModelUserSettings.Port);

                            Console.ForegroundColor = ConsoleColor.Green;
                            Console.WriteLine($"Подключился пользователь: {viewModelUserSettings.IPAddress}:{viewModelUserSettings.Port}");

                            int newId = AddSnake();
                            viewModelUserSettings.IdSnake = newId;
                            remoteIPAddress.Add(viewModelUserSettings);
                        }
                    }
                    else
                    {
                        lock (_lock)
                        {
                            ViewModelUserSettings user = remoteIPAddress.FirstOrDefault(x =>
                                x.IPAddress == viewModelUserSettings.IPAddress &&
                                x.Port == viewModelUserSettings.Port);
                            if (user == null) continue;

                            ViewModelGames game = viewModelGames.FirstOrDefault(g => g.IdSnake == user.IdSnake);
                            if (game == null) continue;

                            Snakes snake = game.SnakesPlayers.FirstOrDefault(s => s.IdSnake == user.IdSnake);
                            if (snake == null) continue;

                            switch (dataMessage[0])
                            {
                                case "Up":
                                    if (snake.direction != Snakes.Direction.Down)
                                        snake.direction = Snakes.Direction.Up;
                                    break;
                                case "Down":
                                    if (snake.direction != Snakes.Direction.Up)
                                        snake.direction = Snakes.Direction.Down;
                                    break;
                                case "Left":
                                    if (snake.direction != Snakes.Direction.Right)
                                        snake.direction = Snakes.Direction.Left;
                                    break;
                                case "Right":
                                    if (snake.direction != Snakes.Direction.Left)
                                        snake.direction = Snakes.Direction.Right;
                                    break;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine("Возникло исключение: " + ex.ToString() + "\n " + ex.Message);
            }
        }

        private static int _nextId = 0;

        public static int AddSnake()
        {
            int id = _nextId++;
            ViewModelGames viewModelGamesPlayer = new ViewModelGames();
            viewModelGamesPlayer.IdSnake = id;

            Snakes snakes = new Snakes()
            {
                IdSnake = id,
                Points = new List<Snakes.Point>()
        {
            new Snakes.Point() { X = 30, Y = 10 },
            new Snakes.Point() { X = 20, Y = 10 },
            new Snakes.Point() { X = 10, Y = 10 },
        },
                direction = Snakes.Direction.Start
            };
            viewModelGamesPlayer.SnakesPlayers.Add(snakes);
            viewModelGamesPlayer.Points = new Snakes.Point(
                new Random().Next(10, 783),
                new Random().Next(10, 400));

            viewModelGames.Add(viewModelGamesPlayer);
            return id;
        }

        public static void Timer(List<ViewModelGames> games)
        {
            while (true)
            {
                Thread.Sleep(100);

                lock (_lock)
                {
                    // Удаление мёртвых
                    var deadGames = viewModelGames
                        .Where(g => g.SnakesPlayers.Any(s => s.GameOver))
                        .ToList();

                    foreach (var deadGame in deadGames)
                    {
                        var deadUser = remoteIPAddress.FirstOrDefault(x => x.IdSnake == deadGame.IdSnake);
                        if (deadUser != null)
                        {
                            Console.ForegroundColor = ConsoleColor.Green;
                            Console.WriteLine($"Отключил пользователя: {deadUser.IPAddress}:{deadUser.Port}");
                            remoteIPAddress.RemoveAll(x => x.IdSnake == deadGame.IdSnake);
                        }
                    }

                    viewModelGames.RemoveAll(g => g.SnakesPlayers.Any(s => s.GameOver));

                    // Движение живых
                    var usersSnapshot = remoteIPAddress.ToList();
                    foreach (var user in usersSnapshot)
                    {
                        var game = viewModelGames.FirstOrDefault(g => g.IdSnake == user.IdSnake);
                        if (game == null) continue;

                        var snake = game.SnakesPlayers.FirstOrDefault(s => s.IdSnake == user.IdSnake);
                        if (snake == null) continue;

                        MoveSnake(snake, game, user);
                    }
                }

                Send();
            }
        }
        private static void MoveSnake(Snakes snake, ViewModelGames game, ViewModelUserSettings user)
        {
            for (int i = snake.Points.Count - 1; i >= 0; i--)
            {
                if (i != 0)
                {
                    snake.Points[i] = new Snakes.Point(snake.Points[i - 1].X, snake.Points[i - 1].Y);
                }
                else
                {
                    int Speed = 10 + (int)Math.Round(snake.Points.Count / 20f);
                    if (Speed > MaxSpeed) Speed = MaxSpeed;

                    int newX = snake.Points[i].X;
                    int newY = snake.Points[i].Y;

                    switch (snake.direction)
                    {
                        case Snakes.Direction.Right: newX += Speed; break;
                        case Snakes.Direction.Left: newX -= Speed; break;
                        case Snakes.Direction.Up: newY -= Speed; break;
                        case Snakes.Direction.Down: newY += Speed; break;
                    }

                    snake.Points[i] = new Snakes.Point(newX, newY);

                    // Границы
                    if (snake.Points[0].X <= 0 || snake.Points[0].X >= 800 ||
                        snake.Points[0].Y <= 0 || snake.Points[0].Y >= 800)
                    {
                        snake.GameOver = true;
                        return;
                    }

                    if (snake.direction != Snakes.Direction.Start)
                    {
                        for (int v = 3; v < snake.Points.Count; v++)
                        {
                            if (Math.Abs(snake.Points[0].X - snake.Points[v].X) <= 5 &&
                                Math.Abs(snake.Points[0].Y - snake.Points[v].Y) <= 5)
                            {
                                snake.GameOver = true;
                                break;
                            }
                        }
                    }

                    // Яблоко
                    if (Math.Abs(snake.Points[0].X - game.Points.X) <= 15 &&
                        Math.Abs(snake.Points[0].Y - game.Points.Y) <= 15)
                    {
                        game.Points = new Snakes.Point(
                            new Random().Next(10, 783),
                            new Random().Next(10, 400));

                        var tail = snake.Points[snake.Points.Count - 1];
                        snake.Points.Add(new Snakes.Point(tail.X, tail.Y));

                        LoadLeaders();
                        int score = snake.Points.Count - 3;
                        var leader = Leaders.FirstOrDefault(l => l.Name == user.Name);
                        if (leader != null)
                        {
                            if (score > leader.Points) leader.Points = score;
                        }
                        else
                        {
                            Leaders.Add(new Leaders { Name = user.Name, Points = score });
                        }

                        Leaders = Leaders.OrderByDescending(x => x.Points).ThenBy(x => x.Name).ToList();
                        SaveLeaders();

                        var myLeader = Leaders.FirstOrDefault(l => l.Name == user.Name);
                        game.Top = myLeader != null ? Leaders.IndexOf(myLeader) + 1 : 0;
                    }

                    if (snake.GameOver)
                    {
                        LoadLeaders();
                        int score = snake.Points.Count - 3;
                        var leader = Leaders.FirstOrDefault(l => l.Name == user.Name);
                        if (leader != null)
                        {
                            if (score > leader.Points) leader.Points = score;
                        }
                        else
                        {
                            Leaders.Add(new Leaders { Name = user.Name, Points = score });
                        }
                        Leaders = Leaders.OrderByDescending(x => x.Points).ThenBy(x => x.Name).ToList();
                        SaveLeaders();
                    }
                }
            }
        }

        public static void SaveLeaders()
        {

            string json = JsonConvert.SerializeObject(Leaders);
            StreamWriter SW = new StreamWriter("./leaders.txt");
            SW.WriteLine(json);
            SW.Close();

        }

        public static void LoadLeaders()
        {

            if (File.Exists("./leaders.txt"))
            {

                StreamReader SR = new StreamReader("./leaders.txt");
                string json = SR.ReadLine();
                SR.Close();
                if (!string.IsNullOrEmpty(json))
                {

                    Leaders = JsonConvert.DeserializeObject<List<Leaders>>(json);

                }
                else
                {
                    Leaders = new List<Leaders>();
                }

            }
            else
                Leaders = new List<Leaders>();

        }
    }
}
