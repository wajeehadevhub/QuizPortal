using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace QuizPortal
{
    public class GanttSlice
    {
        public int Worker, SubmissionId;
        public long StartMs, EndMs;
    }

    // Thread-safe record: kis worker ne kab kya chalaya
    public static class GanttLog
    {
        static readonly object _lock = new object();
        static readonly List<GanttSlice> _slices = new List<GanttSlice>();
        static readonly Stopwatch _clock = Stopwatch.StartNew();

        public static long Now { get { return _clock.ElapsedMilliseconds; } }

        public static void Add(int worker, int submissionId, long startMs, long endMs)
        {
            lock (_lock)
                _slices.Add(new GanttSlice { Worker = worker, SubmissionId = submissionId, StartMs = startMs, EndMs = endMs });
        }

        public static List<GanttSlice> Snapshot()
        {
            lock (_lock) return new List<GanttSlice>(_slices);
        }

        public static void Clear()
        {
            lock (_lock) _slices.Clear();
        }
    }

    public class GanttPanel : Panel
    {
        const int LabelWidth = 80, RowHeight = 40, TopMargin = 24;
        const float PxPerMs = 0.08f;

        static readonly Color[] Palette =
        {
            Color.FromArgb(79, 70, 229), Color.FromArgb(13, 148, 136), Color.FromArgb(202, 138, 4),
            Color.FromArgb(220, 38, 38), Color.FromArgb(124, 58, 237), Color.FromArgb(2, 132, 199)
        };

        readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer { Interval = 300 };
        readonly Font _font = new Font("Segoe UI", 8f);
        List<GanttSlice> _slices = new List<GanttSlice>();

        public GanttPanel()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            AutoScroll = true;
            BackColor = Color.White;
            _timer.Tick += (s, e) => Reload();
            _timer.Start();
        }

        void Reload()
        {
            var latest = GanttLog.Snapshot();
            if (latest.Count == _slices.Count) return;
            _slices = latest;

            long first = long.MaxValue, last = 0;
            int workers = 0;
            foreach (var s in _slices)
            {
                first = Math.Min(first, s.StartMs);
                last = Math.Max(last, s.EndMs);
                workers = Math.Max(workers, s.Worker);
            }
            int width = _slices.Count == 0 ? 0 : LabelWidth + (int)((last - first) * PxPerMs) + 20;
            AutoScrollMinSize = new Size(width, _slices.Count == 0 ? 0 : TopMargin + workers * RowHeight);
            Invalidate();
        }

        protected override void OnScroll(ScrollEventArgs se)
        {
            base.OnScroll(se);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;

            if (_slices.Count == 0)
            {
                g.DrawString("Gantt chart: Simulate 50 dabao", _font, Brushes.Gray, 12, 12);
                return;
            }

            long first = long.MaxValue, last = 0;
            int workers = 0;
            foreach (var s in _slices)
            {
                first = Math.Min(first, s.StartMs);
                last = Math.Max(last, s.EndMs);
                workers = Math.Max(workers, s.Worker);
            }

            int dx = AutoScrollPosition.X, dy = AutoScrollPosition.Y;

            // har 1 second par nishan
            for (long t = 0; t <= last - first; t += 1000)
                g.DrawString((t / 1000) + "s", _font, Brushes.Gray, LabelWidth + t * PxPerMs + dx, 4 + dy);

            foreach (var s in _slices)
            {
                float x = LabelWidth + (s.StartMs - first) * PxPerMs + dx;
                float w = Math.Max(2f, (s.EndMs - s.StartMs) * PxPerMs);
                float y = TopMargin + (s.Worker - 1) * RowHeight + dy;

                using (var br = new SolidBrush(Palette[s.SubmissionId % Palette.Length]))
                    g.FillRectangle(br, x, y + 5, w, RowHeight - 10);
                g.DrawRectangle(Pens.White, x, y + 5, w, RowHeight - 10);
                if (w >= 18) g.DrawString(s.SubmissionId.ToString(), _font, Brushes.White, x + 2, y + 12);
            }

            // labels scroll ke saath nahi hilte
            g.FillRectangle(Brushes.White, 0, 0, LabelWidth - 2, ClientSize.Height);
            for (int i = 0; i < workers; i++)
                g.DrawString("Worker " + (i + 1), _font, Brushes.Black, 8, TopMargin + i * RowHeight + 12 + dy);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) { _timer.Dispose(); _font.Dispose(); }
            base.Dispose(disposing);
        }
    }
}
