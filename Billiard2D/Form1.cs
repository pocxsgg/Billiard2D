using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Billiard2D
{               // partical для того чтобы использоать в нескольких файлах
    public partial class Form1 : Form
    {
        private Timer gameTimer;
        private List<Ball> balls;
        private int tableWidth = 800;
        private int tableHeight = 500;

        // Для прицеливания
        private bool isAiming = false;
        private PointF aimDirection = new PointF(0, 0);
        private float aimPower = 0;

        // ДЛЯ ЛУЗ
        private List<PointF> pockets; // позиции луз
        private int score = 0;         // счет
        private int pocketedBalls = 0; // сколько шаров забито

        public Form1()
        {
            InitializeComponent();

            this.Text = " Бильярд";
            this.Size = new Size(tableWidth + 50, tableHeight + 80);
            this.DoubleBuffered = true;
            this.BackColor = Color.DarkGreen;
            this.Paint += Form1_Paint;

            // МЫШЬ
            this.MouseDown += Form1_MouseDown;
            this.MouseMove += Form1_MouseMove;
            this.MouseUp += Form1_MouseUp;

            // ИНИЦИАЛИЗАЦИЯ ЛУЗ
            InitializePockets();

            // Создаем шары
            InitializeBalls();

            gameTimer = new Timer();
            gameTimer.Interval = 16;
            gameTimer.Tick += GameTimer_Tick;
            gameTimer.Start();
        }

        private void InitializePockets()
        {
            pockets = new List<PointF>();
            // 4 лузы по углам 
            pockets.Add(new PointF(25, 25));           // левый верх
            pockets.Add(new PointF(tableWidth, 25));    // правый верх
            pockets.Add(new PointF(25, tableHeight));   // левый низ
            pockets.Add(new PointF(tableWidth, tableHeight)); // правый низ

            // 2 средние лузы 
            pockets.Add(new PointF(tableWidth / 2, 25));           // верхняя середина
            pockets.Add(new PointF(tableWidth / 2, tableHeight)); // нижняя середина
        }

        private void InitializeBalls()
        {
            balls = new List<Ball>();
            // Белый шар (биток)
            balls.Add(new Ball(tableWidth / 2 - 80, tableHeight / 2, 15, Color.White, true));
            // Цветные шары
            balls.Add(new Ball(tableWidth / 2 + 30, tableHeight / 2, 15, Color.Red, false));
            balls.Add(new Ball(tableWidth / 2 + 70, tableHeight / 2 - 20, 15, Color.Yellow, false));
            balls.Add(new Ball(tableWidth / 2 + 70, tableHeight / 2 + 20, 15, Color.Blue, false));
            balls.Add(new Ball(tableWidth / 2 + 110, tableHeight / 2, 15, Color.Purple, false));
            balls.Add(new Ball(tableWidth / 2 + 110, tableHeight / 2 - 25, 15, Color.Orange, false));
            balls.Add(new Ball(tableWidth / 2 + 110, tableHeight / 2 + 25, 15, Color.Green, false));

            //  ЭТО ЕСЛИ БУДЕТ ЖЕЛАНИЕ ДОБАВИТЬ ЕЩЁ МЯЧЕЙ

            // balls.Add(new Ball(tableWidth / 2 + ..., tableHeight / 2 + ..., 15, Color."", false));
            // balls.Add(new Ball(tableWidth / 2 + ..., tableHeight / 2 + ..., 15, Color."", false));
            // balls.Add(new Ball(tableWidth / 2 + ..., tableHeight / 2 + ..., 15, Color."", false));


        }


        private void Form1_MouseDown(object sender, MouseEventArgs e)
        {
            if (balls.Count == 0) return;

            // Проверяем, есть ли белый шар и стоит ли он на месте
            Ball cueBall = balls.Find(b => b.IsCueBall);
            if (cueBall == null) return;

            bool isMoving = false;
            foreach (var ball in balls)
            {
                if (Math.Abs(ball.Vx) > 0.1f || Math.Abs(ball.Vy) > 0.1f)
                {
                    isMoving = true;
                    break;
                }
            }

            if (!isMoving)
            {
                // Проверяем, кликнули ли по белому шару
                float dx = e.X - cueBall.X;
                float dy = e.Y - cueBall.Y;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy);

                if (dist < cueBall.Radius + 10)
                {
                    isAiming = true;
                }
            }
        }

        private void Form1_MouseMove(object sender, MouseEventArgs e)
        {
            if (isAiming && balls.Count > 0)
            {
                Ball cueBall = balls.Find(b => b.IsCueBall);
                if (cueBall == null) return;

                float dx = cueBall.X - e.X;
                float dy = cueBall.Y - e.Y;
                float len = (float)Math.Sqrt(dx * dx + dy * dy);

                if (len > 0)
                {
                    aimDirection.X = dx / len;
                    aimDirection.Y = dy / len;
                    aimPower = Math.Min(len / 8f, 12f);
                }
                this.Invalidate();
            }
        }

        private void Form1_MouseUp(object sender, MouseEventArgs e)
        {
            if (isAiming && balls.Count > 0 && aimPower > 0.5f)
            {
                Ball cueBall = balls.Find(b => b.IsCueBall);
                if (cueBall != null)
                {
                    cueBall.Vx = aimDirection.X * aimPower;
                    cueBall.Vy = aimDirection.Y * aimPower;
                }
            }

            isAiming = false;
            aimPower = 0;
            this.Invalidate();
        }

        private void GameTimer_Tick(object sender, EventArgs e)
        {
            // Двигаем шары
            foreach (var ball in balls)
                ball.Move(tableWidth, tableHeight);

            // Проверяем столкновения шаров
            for (int i = 0; i < balls.Count; i++)
                for (int j = i + 1; j < balls.Count; j++)
                    balls[i].CheckCollisionWithBall(balls[j]);

            // ПРОВЕРКА ПОПАДАНИЯ В ЛУЗЫ
            CheckPockets();

            // Обновляем заголовок окна со счетом
            this.Text = $"2D Бильярд";

            this.Invalidate();
        }

        private void CheckPockets()
        {
            List<Ball> ballsToRemove = new List<Ball>();
            int pocketRadius = 18; // Радиус "впитывания" лузы

            foreach (var ball in balls)
            {
                // Проверяем каждую лузу
                foreach (var pocket in pockets)
                {
                    float dx = ball.X - pocket.X;
                    float dy = ball.Y - pocket.Y;
                    float dist = (float)Math.Sqrt(dx * dx + dy * dy);

                    if (dist < pocketRadius)
                    {
                        // Шар попал в лузу!
                        if (ball.IsCueBall)
                        {
                            // Белый шар - штраф или просто возвращаем на место
                            ball.X = tableWidth / 2 - 80;
                            ball.Y = tableHeight / 2;
                            ball.Vx = 0;
                            ball.Vy = 0;
                            score = Math.Max(0, score - 5); // Штраф -5 очков
                        }
                        else
                        {
                            // Цветной шар - засчитываем очки
                            ballsToRemove.Add(ball);
                            score += 10;
                            pocketedBalls++;
                        }
                        break; // Шар уже в лузе, дальше не проверяем
                    }
                }
            }

            // Удаляем забитые шары
            foreach (var ball in ballsToRemove)
            {
                balls.Remove(ball);
            }

            // Если все цветные шары забиты - победа!
            if (pocketedBalls >= 6)
            {
                gameTimer.Stop();
                MessageBox.Show($"ПОБЕДА! Вы набрали {score} очков!", "Игра окончена",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);

                // Спрашиваем, хочет ли игрок сыграть еще раз
                DialogResult result = MessageBox.Show("Сыграть еще раз?", "Новая игра",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result == DialogResult.Yes)
                {
                    ResetGame();
                }
                else
                {
                    Application.Exit();
                }
            }
        }

        private void ResetGame()
        {
            // Сброс игры
            score = 0;
            pocketedBalls = 0;
            isAiming = false;
            aimPower = 0;
            InitializeBalls();
            this.Text = $"2D Бильярд - Забей шары в лузы! Счет: {score}";
            gameTimer.Start();
            this.Invalidate();
        }

        private void Form1_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            // Рисуем стол
            Pen borderPen = new Pen(Color.Brown, 8);
            g.DrawRectangle(borderPen, 15, 15, tableWidth, tableHeight);

            // РИСУЕМ ЛУЗЫ (черные круги)
            Brush pocketBrush = new SolidBrush(Color.Black);
            int pocketSize = 64;
            foreach (var pocket in pockets)
            {
                g.FillEllipse(pocketBrush, pocket.X - pocketSize / 2, pocket.Y - pocketSize / 2, pocketSize, pocketSize);
                // Добавляем блик на лузу
                Brush pocketLight = new SolidBrush(Color.FromArgb(80, Color.White));
                g.FillEllipse(pocketLight, pocket.X - pocketSize / 4, pocket.Y - pocketSize / 4, pocketSize / 2, pocketSize / 2);
            }

            // Рисуем шары
            foreach (var ball in balls)
                ball.Draw(g);

            // Рисуем линию прицела
            if (isAiming && balls.Count > 0 && aimPower > 0)
            {
                Ball cueBall = balls.Find(b => b.IsCueBall);
                if (cueBall != null)
                {
                    Pen aimPen = new Pen(Color.Yellow, 3);
                    aimPen.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash;

                    float endX = cueBall.X + aimDirection.X * 150;
                    float endY = cueBall.Y + aimDirection.Y * 150;
                    g.DrawLine(aimPen, cueBall.X, cueBall.Y, endX, endY);

                    string powerText = $"Сила: {aimPower:F1}";
                    Font font = new Font("Arial", 12);
                    g.DrawString(powerText, font, Brushes.White, cueBall.X + 20, cueBall.Y - 20);
                }
            }

            // Рисуем счет на столе
            Font scoreFont = new Font("Arial", 16, FontStyle.Bold);
            g.DrawString($"СЧЕТ: {score}", scoreFont, Brushes.White, 30, 30);
            g.DrawString($"Шаров осталось: {6 - pocketedBalls}", scoreFont, Brushes.White, 30, 60);
        }
    }

    // КЛАСС ШАРА (добавим свойство IsCueBall)
    public class Ball
    {
        public float X, Y, Vx, Vy;
        public int Radius;
        public Color Color;
        public bool IsCueBall; // Белый ли шар?
        private float friction = 0.98f;

        public Ball(float x, float y, int radius, Color color, bool isCueBall)
        {
            X = x; Y = y; Radius = radius; Color = color; IsCueBall = isCueBall;
            Vx = 0; Vy = 0;
        }

        public void Move(int tableWidth, int tableHeight)
        {
            X += Vx; Y += Vy;
            Vx *= friction; Vy *= friction;
            if (Math.Abs(Vx) < 0.05f) Vx = 0;
            if (Math.Abs(Vy) < 0.05f) Vy = 0;

            int leftBorder = 15 + Radius;
            int rightBorder = tableWidth + 15 - Radius;
            if (X < leftBorder) { X = leftBorder; Vx = -Vx * 0.95f; }
            if (X > rightBorder) { X = rightBorder; Vx = -Vx * 0.95f; }

            int topBorder = 15 + Radius;
            int bottomBorder = tableHeight + 15 - Radius;
            if (Y < topBorder) { Y = topBorder; Vy = -Vy * 0.95f; }
            if (Y > bottomBorder) { Y = bottomBorder; Vy = -Vy * 0.95f; }
        }

        public void CheckCollisionWithBall(Ball other)
        {
            float dx = other.X - this.X;
            float dy = other.Y - this.Y;
            float distance = (float)Math.Sqrt(dx * dx + dy * dy);
            float minDist = this.Radius + other.Radius;

            if (distance < minDist)
            {
                float angle = (float)Math.Atan2(dy, dx);
                float overlap = minDist - distance;
                float moveX = (float)Math.Cos(angle) * overlap / 2;
                float moveY = (float)Math.Sin(angle) * overlap / 2;
                this.X -= moveX; this.Y -= moveY;
                other.X += moveX; other.Y += moveY;

                float vRelX = other.Vx - this.Vx;
                float vRelY = other.Vy - this.Vy;
                float dot = vRelX * dx + vRelY * dy;
                if (dot < 0)
                {
                    float coef = dot / (minDist * minDist);
                    float impulseX = coef * dx;
                    float impulseY = coef * dy;
                    this.Vx += impulseX; this.Vy += impulseY;
                    other.Vx -= impulseX; other.Vy -= impulseY;
                }
            }
        }

        public void Draw(Graphics g)
        {
            Brush brush = new SolidBrush(Color);
            g.FillEllipse(brush, X - Radius, Y - Radius, Radius * 2, Radius * 2);
            Brush lightBrush = new SolidBrush(Color.FromArgb(120, Color.White));
            g.FillEllipse(lightBrush, X - Radius / 3, Y - Radius / 3, Radius / 2, Radius / 2);

            // Если это белый шар, рисуем точку для прицеливания
            if (IsCueBall)
            {
                Brush dotBrush = new SolidBrush(Color.FromArgb(80, Color.Black));
                g.FillEllipse(dotBrush, X - 3, Y - 3, 6, 6);
            }
        }
    }

    // ТОЧКА ВХОДА
    public static class Program
    {
        [STAThread]
        public static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Form1());
        }
    }
}