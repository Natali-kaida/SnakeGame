using System;
using System.Collections.Generic;
using System.Threading;

namespace Змейка
{
    public struct Point
    {
        public int X { get; set; }
        public int Y { get; set; }
        public Point(int x, int y) { X = x; Y = y; }
    }

    public enum Direction { Up, Down, Left, Right }

    public abstract class GameObject
    {
        private Point _position;
        private char _symbol;

        public Point Position
        {
            get { return _position; }
            protected set { _position = value; }
        }

        public char Symbol
        {
            get { return _symbol; }
            protected set { _symbol = value; }
        }

        protected GameObject(int x, int y, char symbol)
        {
            _position = new Point(x, y);
            _symbol = symbol;
        }

        public abstract void Draw();
    }
    public class SnakeSegment : GameObject
    {
        public SnakeSegment(int x, int y) : base(x, y, 'o') { }

        public override void Draw()
        {
            Console.SetCursorPosition(Position.X, Position.Y);
            Console.Write(Symbol);
        }
    }

    public class Food : GameObject
    {
        public int Points { get; private set; }

        public Food(int x, int y, int points = 10) : base(x, y, '*')
        {
            Points = points;
        }

        public override void Draw()
        {
            Console.SetCursorPosition(Position.X, Position.Y);
            Console.ForegroundColor = ConsoleColor.Red;
            Console.Write(Symbol);
            Console.ResetColor();
        }
    }

    public class Obstacle : GameObject
    {
        public Obstacle(int x, int y) : base(x, y, '#') { }

        public override void Draw()
        {
            Console.SetCursorPosition(Position.X, Position.Y);
            Console.ForegroundColor = ConsoleColor.Gray;
            Console.Write(Symbol);
            Console.ResetColor();
        }
    }

    public class Snake
    {
        private List<SnakeSegment> _segments = new List<SnakeSegment>();
        private Direction _direction = Direction.Right;
        private bool _isAlive = true;

        public bool IsAlive { get { return _isAlive; } }
        public int Length { get { return _segments.Count; } }
        public Direction CurrentDirection { get { return _direction; } }

        public Snake(int startX, int startY, int initialLength = 4)
        {
            for (int i = 0; i < initialLength; i++)
                _segments.Add(new SnakeSegment(startX - i, startY));
        }

        public SnakeSegment GetHead() { return _segments[0]; }

        public IReadOnlyList<SnakeSegment> GetSegments()
        {
            return _segments.AsReadOnly();
        }

        public void ChangeDirection(Direction newDirection)
        {
            if ((_direction == Direction.Up && newDirection == Direction.Down) ||
                (_direction == Direction.Down && newDirection == Direction.Up) ||
                (_direction == Direction.Left && newDirection == Direction.Right) ||
                (_direction == Direction.Right && newDirection == Direction.Left))
                return;

            _direction = newDirection;
        }

        public Point NextHeadPosition()
        {
            Point head = GetHead().Position;
            switch (_direction)
            {
                case Direction.Up: return new Point(head.X, head.Y - 1);
                case Direction.Down: return new Point(head.X, head.Y + 1);
                case Direction.Left: return new Point(head.X - 1, head.Y);
                case Direction.Right: return new Point(head.X + 1, head.Y);
            }
            return head;
        }


        public bool WillCollideWithSelf(Point newHead, bool willGrow)
        {
            int lastToCheck = willGrow ? _segments.Count - 1 : _segments.Count - 2;
            for (int i = 0; i <= lastToCheck; i++)
            {
                Point p = _segments[i].Position;
                if (p.X == newHead.X && p.Y == newHead.Y)
                    return true;
            }
            return false;
        }

        public void Move(Point newHead, bool grow)
        {
            _segments.Insert(0, new SnakeSegment(newHead.X, newHead.Y));
            if (!grow) _segments.RemoveAt(_segments.Count - 1);
        }

        public void Kill() { _isAlive = false; }

        public void Draw()
        {
            foreach (var segment in _segments) segment.Draw();
        }
    }

    public class GameField
    {
        private int _width;
        private int _height;
        private List<GameObject> _objects = new List<GameObject>();

        public int Width { get { return _width; } }
        public int Height { get { return _height; } }

        public GameField(int width, int height)
        {
            _width = width;
            _height = height;
        }

        public void AddObject(GameObject obj) { _objects.Add(obj); }
        public void RemoveObject(GameObject obj) { _objects.Remove(obj); }
        public void RemoveAllObjects() { _objects.Clear(); }

        public bool IsInsideBounds(int x, int y)
            => x > 0 && x < _width - 1 && y > 0 && y < _height - 1;

        public void Render()
        {
            Console.SetCursorPosition(0, 0);
            for (int i = 0; i < _width; i++) Console.Write('=');

            for (int y = 1; y < _height - 1; y++)
            {
                Console.SetCursorPosition(1, y);
                Console.Write(new string(' ', _width - 2));
                Console.SetCursorPosition(0, y);
                Console.Write('|');
                Console.SetCursorPosition(_width - 1, y);
                Console.Write('|');
            }

            Console.SetCursorPosition(0, _height - 1);
            for (int i = 0; i < _width; i++) Console.Write('=');

            foreach (var obj in _objects) obj.Draw();
        }
    }

    public class GameEngine
    {
        private GameField _field;
        private Snake _snake;
        private List<Food> _foods = new List<Food>();
        private List<Obstacle> _obstacles = new List<Obstacle>();

        private int _score;
        private bool _isRunning;
        private const int BASE_DELAY_MS = 200;
        private const int MIN_DELAY_MS = 60;
        private const int SPEEDUP_EVERY_POINTS = 50;

        private Random _random = new Random();

        public GameEngine(int width = 40, int height = 20)
        {
            _field = new GameField(width, height);
            _snake = new Snake(width / 2, height / 2, 4);
            _score = 0;
            _isRunning = true;
        }

        public void Start()
        {
            Console.CursorVisible = false;
            Console.Clear();

            SpawnObstacles(5);
            SpawnFood();

            while (_isRunning)
            {
                if (Console.KeyAvailable)
                    ProcessInput(Console.ReadKey(true).Key);
                if (!_isPaused)
                    Update();

                _field.Render();
                DrawHud();
                int speedLevel = _score / SPEEDUP_EVERY_POINTS;
                int delay = Math.Max(MIN_DELAY_MS, BASE_DELAY_MS - speedLevel * 20);

                Thread.Sleep(delay);
            }

            ShowGameOver();
        }

        private void ProcessInput(ConsoleKey key)
        {
            switch (key)
            {
                case ConsoleKey.UpArrow: _snake.ChangeDirection(Direction.Up); break;
                case ConsoleKey.DownArrow: _snake.ChangeDirection(Direction.Down); break;
                case ConsoleKey.LeftArrow: _snake.ChangeDirection(Direction.Left); break;
                case ConsoleKey.RightArrow: _snake.ChangeDirection(Direction.Right); break;
                case ConsoleKey.Escape: _isRunning = false; break;
                case ConsoleKey.P: _isPaused = !_isPaused; break;
            }
        }

        private void Update()
        {
            Point newHead = _snake.NextHeadPosition();

            if (!_field.IsInsideBounds(newHead.X, newHead.Y))
            {
                _snake.Kill(); _isRunning = false; return;
            }

            foreach (var o in _obstacles)
            {
                if (o.Position.X == newHead.X && o.Position.Y == newHead.Y)
                {
                    _snake.Kill(); _isRunning = false; return;
                }
            }

            Food eaten = null;
            foreach (var f in _foods)
            {
                if (f.Position.X == newHead.X && f.Position.Y == newHead.Y)
                {
                    eaten = f;
                    break;
                }
            }
            bool willGrow = (eaten != null);

            if (_snake.WillCollideWithSelf(newHead, willGrow))
            {
                _snake.Kill(); _isRunning = false; return;
            }

            _snake.Move(newHead, willGrow);

            if (eaten != null)
            {
                _score += eaten.Points;
                _foods.Remove(eaten);
                SpawnFood();
            }

            _field.RemoveAllObjects();
            foreach (var seg in _snake.GetSegments()) _field.AddObject(seg);
            foreach (var f in _foods) _field.AddObject(f);
            foreach (var o in _obstacles) _field.AddObject(o);
        }

        private void SpawnFood()
        {
            for (int attempt = 0; attempt < 200; attempt++)
            {
                int x = _random.Next(1, _field.Width - 1);
                int y = _random.Next(1, _field.Height - 1);

                if (IsCellFree(x, y))
                {
                    var food = new Food(x, y);
                    _foods.Add(food);
                    _field.AddObject(food);
                    return;
                }
            }
        }

        private void SpawnObstacles(int count)
        {
            for (int i = 0; i < count; i++)
            {
                for (int attempt = 0; attempt < 200; attempt++)
                {
                    int x = _random.Next(1, _field.Width - 1);
                    int y = _random.Next(1, _field.Height - 1);

                    if (IsCellFree(x, y) &&
                        Math.Abs(x - _snake.GetHead().Position.X) > 3 &&
                        Math.Abs(y - _snake.GetHead().Position.Y) > 3)
                    {
                        var obst = new Obstacle(x, y);
                        _obstacles.Add(obst);
                        _field.AddObject(obst);
                        break;
                    }
                }
            }
        }

        private bool IsCellFree(int x, int y)
        {
            foreach (var seg in _snake.GetSegments())
                if (seg.Position.X == x && seg.Position.Y == y) return false;
            foreach (var f in _foods)
                if (f.Position.X == x && f.Position.Y == y) return false;
            foreach (var o in _obstacles)
                if (o.Position.X == x && o.Position.Y == y) return false;
            return true;
        }

        private void DrawHud()
        {
            Console.SetCursorPosition(0, _field.Height);
            string status = _isPaused ? "PAUSED" : "RUNNING";
            Console.Write(
                $"Score: {_score}  Length: {_snake.Length}  " +
                $"Status: {status}  [P - pause, ESC - exit]     ");
        }

        private void ShowGameOver()
        {
            Console.Clear();
            Console.WriteLine("================================");
            Console.WriteLine("           Потрачено            ");
            Console.WriteLine("================================");
            Console.WriteLine($"Ваш счёт: {_score}");
            Console.WriteLine($"Длина змейки: {_snake.Length}");
            Console.WriteLine("Нажмите любую клавишу...");
            Console.ReadKey();
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            Console.Title = "Snake — OOP Edition";
            try
            {
                Console.SetWindowSize(60, 30);
                Console.SetBufferSize(60, 30);
            }
            catch { }

            GameEngine engine = new GameEngine(40, 22);
            engine.Start();
        }
    }
}