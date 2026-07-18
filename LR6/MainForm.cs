using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace LR6
{
    public partial class MainForm : Form
    {
        private bool[,] table;
        private bool[,] tableNew;
        private int[,] cellAge;
        private int WidthCells = 50;
        private int HeightCells = 50;
        private int CellSize = 12;
        private double InitialDensity = 0.3;
        private CancellationTokenSource cts;
        private bool isRunning = false;
        private int stepCount = 0;
        private int maxLiveCells = 0;
        private NumericUpDown numLiveCells;
        private Label lblLiveCellsInit;


        private Button btnStartSeq, btnStartPar, btnStop, btnReset, btnTestSeq, btnTestPar;
        private Label lblStatus, lblLiveCells, lblStepCount, lblMaxLive;

        public MainForm()
        {
            this.Text = "Игра Жизнь - LR6";
            this.ClientSize = new Size(WidthCells * CellSize + 260, HeightCells * CellSize + 50);
            this.DoubleBuffered = true;

            InitializeUI();
            InitializeTable();

            this.MouseClick += MainForm_MouseClick;
        }

        private void InitializeTable()
        {
            table = new bool[HeightCells, WidthCells];
            tableNew = new bool[HeightCells, WidthCells];
            cellAge = new int[HeightCells, WidthCells];

            int liveCellsToCreate = (int)numLiveCells.Value;
            int totalCells = WidthCells * HeightCells;

            // Безопасная проверка
            liveCellsToCreate = Math.Min(liveCellsToCreate, totalCells);

            Random rnd = new Random();
            var indices = Enumerable.Range(0, totalCells).OrderBy(x => rnd.Next()).Take(liveCellsToCreate);

            foreach (int index in indices)
            {
                int i = index / WidthCells;
                int j = index % WidthCells;
                table[i, j] = true;
                cellAge[i, j] = 1;
            }

            stepCount = 0;
            maxLiveCells = CountLiveCells();
        }


        private void InitializeUI()
        {
            btnStartSeq = new Button() { Text = "Старт: Последовательный алгоритм", Location = new Point(WidthCells * CellSize + 20, 20), Width = 180 };
            btnStartPar = new Button() { Text = "Старт: Параллельный алгоритм", Location = new Point(WidthCells * CellSize + 20, 60), Width = 180 };
            btnStop = new Button() { Text = "Stop", Location = new Point(WidthCells * CellSize + 20, 100), Width = 180 };
            btnReset = new Button() { Text = "Reset", Location = new Point(WidthCells * CellSize + 20, 140), Width = 180 };
            btnTestSeq = new Button() { Text = "Анализ последовательного", Location = new Point(WidthCells * CellSize + 20, 180), Width = 180 };
            btnTestPar = new Button() { Text = "Анализ параллельного", Location = new Point(WidthCells * CellSize + 20, 220), Width = 180 };

            lblStatus = new Label() { Text = "Статус: готов", Location = new Point(WidthCells * CellSize + 20, 260), AutoSize = true };
            lblStepCount = new Label() { Text = "Шаг: 0", Location = new Point(WidthCells * CellSize + 20, 290), AutoSize = true };
            lblLiveCells = new Label() { Text = "Живых клеток: 0", Location = new Point(WidthCells * CellSize + 20, 320), AutoSize = true };
            lblMaxLive = new Label() { Text = "Макс живых: 0", Location = new Point(WidthCells * CellSize + 20, 350), AutoSize = true };

            btnStartSeq.Click += async (s, e) => await StartSimulation(false);
            btnStartPar.Click += async (s, e) => await StartSimulation(true);
            btnStop.Click += (s, e) => StopSimulation();
            btnReset.Click += (s, e) => { StopSimulation(); InitializeTable(); Invalidate(); UpdateUI(); };

            btnTestSeq.Click += async (s, e) => await TestPerformance(false);
            btnTestPar.Click += async (s, e) => await TestPerformance(true);

            lblLiveCellsInit = new Label()
            {
                Text = "Начальное кол-во живых:",
                Location = new Point(WidthCells * CellSize + 20, 380),
                AutoSize = true
            };

            numLiveCells = new NumericUpDown()
            {
                Minimum = 0,
                Maximum = WidthCells * HeightCells,
                Value = (decimal)(WidthCells * HeightCells * InitialDensity),
                Location = new Point(WidthCells * CellSize + 20, 410),
                Width = 180
            };

            this.Controls.Add(lblLiveCellsInit);
            this.Controls.Add(numLiveCells);

            this.Controls.AddRange(new Control[] { btnStartSeq, btnStartPar, btnStop, btnReset, btnTestSeq, btnTestPar,
                lblStatus, lblStepCount, lblLiveCells, lblMaxLive });
        }

        private async Task TestPerformance(bool parallel)
        {
            if (isRunning) return;
            isRunning = true;

            const int testSteps = 100;
            Stopwatch sw = Stopwatch.StartNew();

            for (int step = 0; step < testSteps; step++)
            {
                if (parallel) StepParallelWithCancellation(new CancellationToken());
                else StepSequential();
            }

            sw.Stop();
            isRunning = false;
            MessageBox.Show($"{(parallel ? "Параллельное" : "Последовательное")} выполнение {testSteps} шагов заняло {sw.ElapsedMilliseconds} мс", "Тест производительности");
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.Clear(Color.White);

            for (int i = 0; i < HeightCells; i++)
            {
                for (int j = 0; j < WidthCells; j++)
                {
                    Brush brush;
                    if (table[i, j])
                    {
                        int colorValue = Math.Min(255, 50 + cellAge[i, j] * 20);
                        brush = new SolidBrush(Color.FromArgb(colorValue, 0, 0)); // ← теперь красный цвет
                    }
                    else
                    {
                        brush = Brushes.White;
                    }
                    g.FillRectangle(brush, j * CellSize, i * CellSize, CellSize - 1, CellSize - 1);
                }
            }

            // сетка
            using (Pen pen = new Pen(Color.LightGray))
            {
                for (int i = 0; i <= HeightCells; i++)
                    g.DrawLine(pen, 0, i * CellSize, WidthCells * CellSize, i * CellSize);
                for (int j = 0; j <= WidthCells; j++)
                    g.DrawLine(pen, j * CellSize, 0, j * CellSize, HeightCells * CellSize);
            }
        }

        private void MainForm_MouseClick(object sender, MouseEventArgs e)
        {
            if (isRunning) return;
            int j = e.X / CellSize;
            int i = e.Y / CellSize;
            if (i >= 0 && i < HeightCells && j >= 0 && j < WidthCells)
            {
                table[i, j] = !table[i, j];
                cellAge[i, j] = table[i, j] ? 1 : 0;
                Invalidate();
                UpdateUI();
            }
        }

        private int CalcPotential(int i, int j)
        {
            int p = 0;
            for (int x = i - 1; x <= i + 1; x++)
            {
                for (int y = j - 1; y <= j + 1; y++)
                {
                    if (x < 0 || y < 0 || x >= HeightCells || y >= WidthCells || (x == i && y == j)) continue;
                    if (table[x, y]) p++;
                }
            }
            return p;
        }

        private Func<int, bool, bool> lifeRules = (p, state) =>
        {
            if (p == 3) return true;
            if (p == 2) return state;
            return false;
        };

        private void StepSequential()
        {
            for (int i = 0; i < HeightCells; i++)
            {
                for (int j = 0; j < WidthCells; j++)
                {
                    bool newState = lifeRules(CalcPotential(i, j), table[i, j]);
                    tableNew[i, j] = newState;
                    cellAge[i, j] = newState ? cellAge[i, j] + 1 : 0;
                }
            }
            SwapTables();
        }

        private void StepParallelWithCancellation(CancellationToken token)
        {
            Parallel.For(0, HeightCells, new ParallelOptions { CancellationToken = token }, i =>
            {
                for (int j = 0; j < WidthCells; j++)
                {
                    token.ThrowIfCancellationRequested();
                    bool newState = lifeRules(CalcPotential(i, j), table[i, j]);
                    tableNew[i, j] = newState;
                    cellAge[i, j] = newState ? cellAge[i, j] + 1 : 0;
                }
            });
            SwapTables();
        }


        private void SwapTables()
        {
            var tmp = table;
            table = tableNew;
            tableNew = tmp;
        }

        private int CountLiveCells()
        {
            int count = 0;
            foreach (var cell in table)
                if (cell) count++;
            return count;
        }

        private async Task StartSimulation(bool parallel)
        {
            if (isRunning) return;
            isRunning = true;
            cts = new CancellationTokenSource();

            try
            {
                while (!cts.Token.IsCancellationRequested)
                {
                    if (parallel) StepParallelWithCancellation(cts.Token);
                    else StepSequential();

                    stepCount++;
                    int live = CountLiveCells();
                    if (live > maxLiveCells) maxLiveCells = live;

                    Invalidate();
                    UpdateUI();

                    if (live == 0)
                    {
                        lblStatus.Text = $"Статус: все клетки мертвы, шаг {stepCount}";
                        break;
                    }

                    lblStatus.Text = $"Статус: симуляция, шаг {stepCount}";
                    await Task.Delay(100);
                }
            }
            catch (OperationCanceledException) { }
            finally
            {
                isRunning = false;
            }
        }

        private void StopSimulation()
        {
            cts?.Cancel();
            lblStatus.Text = "Статус: остановлено";
        }

        private void UpdateUI()
        {
            lblStepCount.Text = $"Шаг: {stepCount}";
            lblLiveCells.Text = $"Живых клеток: {CountLiveCells()}";
            lblMaxLive.Text = $"Макс живых: {maxLiveCells}";
        }
    }
}
