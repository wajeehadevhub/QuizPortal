using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace QuizPortal
{
    public class StatsPanel : Panel
    {
        readonly DataGridView _grid = new DataGridView();
        readonly Label _average = new Label();

        public StatsPanel()
        {
            Size = new Size(600, 260);

            _grid.Dock = DockStyle.Fill;
            _grid.ReadOnly = true;
            _grid.AllowUserToAddRows = false;
            _grid.RowHeadersVisible = false;
            _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _grid.Columns.Add("name", "Student");
            _grid.Columns.Add("burst", "Burst (ms)");
            _grid.Columns.Add("waiting", "Waiting (ms)");
            _grid.Columns.Add("turnaround", "Turnaround (ms)");

            _average.Dock = DockStyle.Bottom;
            _average.Height = 30;
            _average.TextAlign = ContentAlignment.MiddleLeft;

            Controls.Add(_grid);
            Controls.Add(_average);
        }

        // done = woh requests jin ki grading khatam ho chuki
        public void LoadStats(List<Submission> done)
        {
            _grid.Rows.Clear();
            double totalWaiting = 0, totalTurnaround = 0;

            foreach (Submission s in done)
            {
                double turnaround = (s.Finished - s.Arrived).TotalMilliseconds;
                double waiting = Math.Max(0, turnaround - s.BurstMs);

                _grid.Rows.Add(s.Username, s.BurstMs, waiting.ToString("0"), turnaround.ToString("0"));
                totalWaiting += waiting;
                totalTurnaround += turnaround;
            }

            if (done.Count == 0)
                _average.Text = "Abhi koi request complete nahi hui";
            else
                _average.Text = "Average Waiting: " + (totalWaiting / done.Count).ToString("0") +
                                " ms    Average Turnaround: " + (totalTurnaround / done.Count).ToString("0") + " ms";
        }
    }
}