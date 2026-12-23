using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Drawing;
using System.Windows.Forms;
using QuizPortal.Data;

namespace QuizPortal
{
    public partial class QuizForm : Form
    {
        // 0 = saare sawal aayenge. Sirf 10 chahiye to 10 likh do.
        const int MaxQuestions = 0;
        // Har sawal ke liye kitne second (total time = sawal x ye)
        const int SecondsPerQuestion = 60;

        class Q
        {
            public string Text;
            public string[] Opts = new string[4];
            public string Correct;
        }

        readonly List<Q> _qs = new List<Q>();
        int[] _chosen;
        int _index = 0;
        bool _finished = false;
        bool _saving = false;
        int _remaining;
        System.Windows.Forms.Timer _timer;

        Panel _header, _barBg, _barFill, _navHost;
        Label _count, _question, _timeCaption;
        TimerRing _ring;
        int _totalSeconds;
        readonly Button[] _opt = new Button[4];
        readonly List<Button> _navBtns = new List<Button>();
        Button _next, _prev, _quit;

        static readonly Color OptBg = Color.FromArgb(241, 245, 249);
        static readonly Color OptHover = Color.FromArgb(224, 231, 255);
        static readonly Color AnsBg = Color.FromArgb(187, 247, 208);
        static readonly Color AnsFg = Color.FromArgb(22, 101, 52);

        public QuizForm()
        {
            InitializeComponent();
            Theme.Apply(this);
            Theme.HideAllOld(this);   // purani Designer ke controls (agar hon) chhupa do
            LoadQuestions();
            BuildUI();
            this.Shown += QuizForm_Shown;
            this.FormClosing += QuizForm_FormClosing;
            this.FormClosed += (s, e) => { if (_timer != null) { _timer.Stop(); _timer.Dispose(); } };
        }

        // ---------------- Data ----------------
        void LoadQuestions()
        {
            try
            {
                using (var con = Db.Get())
                {
                    con.Open();
                    string sql = "SELECT QuestionText, OptionA, OptionB, OptionC, OptionD, CorrectOption " +
                                 "FROM Questions ORDER BY RANDOM()" +
                                 (MaxQuestions > 0 ? " LIMIT " + MaxQuestions : "");
                    using (var cmd = new SQLiteCommand(sql, con))
                    using (var r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            var q = new Q();
                            q.Text = Convert.ToString(r[0]);
                            for (int i = 0; i < 4; i++) q.Opts[i] = Convert.ToString(r[i + 1]);
                            q.Correct = Convert.ToString(r[5]).Trim().ToUpper();
                            _qs.Add(q);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Msg.Show("Could not load questions: " + ex.Message, "Quiz",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }

            _chosen = new int[_qs.Count];
            for (int i = 0; i < _chosen.Length; i++) _chosen[i] = -1;
        }

        // ---------------- UI ----------------
        void BuildUI()
        {
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.ClientSize = new Size(1000, 620);
            this.Text = "Quiz";

            _header = Theme.AddHeader(this, "Quiz Time");
            _ring = new TimerRing { Location = new Point(ClientSize.Width - 30 - 56, 7) };
            _header.Controls.Add(_ring);
            _timeCaption = new Label
            {
                Text = "TIME LEFT",
                AutoSize = true,
                ForeColor = Color.FromArgb(224, 231, 255),
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold)
            };
            _header.Controls.Add(_timeCaption);
            _timeCaption.Location = new Point(_ring.Left - _timeCaption.PreferredWidth - 10, 26);

            // Progress bar
            _barBg = new Panel { Location = new Point(290, 92), Size = new Size(680, 8), BackColor = Color.FromArgb(226, 232, 240) };
            _barFill = new Panel { Location = new Point(0, 0), Size = new Size(0, 8), BackColor = Theme.Primary };
            _barBg.Controls.Add(_barFill);
            Controls.Add(_barBg);
            Theme.Round(_barBg, 4);

            // ---- Left: question navigator ----
            var nav = Theme.AddCardAt(this, 30, 115, 235, 400);
            Theme.AddCaption(nav, "Questions", 18, 16);
            _navHost = new Panel { Location = new Point(12, 44), Size = new Size(211, 315), AutoScroll = true, BackColor = Color.White };
            nav.Controls.Add(_navHost);
            for (int i = 0; i < _qs.Count; i++)
            {
                var nb = new Button
                {
                    Text = (i + 1).ToString(),
                    Size = new Size(36, 36),
                    Location = new Point((i % 4) * 44 + 4, (i / 4) * 44 + 2),
                    Tag = i,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };
                nb.FlatAppearance.BorderSize = 0;
                nb.Click += (s, e) => GoTo((int)((Button)s).Tag);
                Theme.Round(nb, 8);
                _navHost.Controls.Add(nb);
                _navBtns.Add(nb);
            }
            Theme.AddLabel(nav, "Green = answered", new Font("Segoe UI", 9f), Theme.TextDim, 18, 368);

            // ---- Right: question card ----
            var card = Theme.AddCardAt(this, 290, 115, 680, 400);
            Theme.AddCaption(card, "Question", 24, 18).Name = "lblQNo";
            _count = (Label)card.Controls["lblQNo"];

            _question = new Label
            {
                AutoSize = false,
                Size = new Size(632, 80),
                Location = new Point(24, 42),
                Font = new Font("Segoe UI", 15f, FontStyle.Bold),
                ForeColor = Theme.Dark,
                BackColor = Color.Transparent
            };
            card.Controls.Add(_question);

            for (int i = 0; i < 4; i++)
            {
                var b = new Button
                {
                    Size = new Size(632, 50),
                    Location = new Point(24, 135 + i * 60),
                    TextAlign = ContentAlignment.MiddleLeft,
                    Tag = i
                };
                Theme.StyleButton(b, OptBg);
                b.ForeColor = Theme.Dark;
                b.Font = new Font("Segoe UI", 11.5f);
                b.FlatAppearance.MouseOverBackColor = OptHover;
                b.Click += Option_Click;
                Theme.Round(b, 10);
                card.Controls.Add(b);
                _opt[i] = b;
            }

            // ---- Bottom buttons ----
            _quit = new Button { Text = "Quit Quiz", Size = new Size(235, 46), Location = new Point(30, 535) };
            Theme.StyleButton(_quit, Theme.Danger);
            Theme.Round(_quit, 10);
            _quit.Click += (s, e) => this.Close();
            Controls.Add(_quit);

            _prev = new Button { Text = "Previous", Size = new Size(150, 46), Location = new Point(290, 535) };
            Theme.StyleButton(_prev, Theme.Dark);
            Theme.Round(_prev, 10);
            _prev.Click += (s, e) => { if (_index > 0) GoTo(_index - 1); };
            Controls.Add(_prev);

            _next = new Button { Text = "Next", Size = new Size(200, 46), Location = new Point(770, 535) };
            Theme.StyleButton(_next, Theme.Primary);
            Theme.Round(_next, 10);
            _next.Click += Next_Click;
            Controls.Add(_next);
        }

        void QuizForm_Shown(object sender, EventArgs e)
        {
            if (_qs.Count == 0)
            {
                Msg.Show("No questions are available yet. Please ask the admin to add some.",
                    "Quiz", MessageBoxButtons.OK, MessageBoxIcon.Information);
                this.Close();
                return;
            }

            ShowQuestion();

            _remaining = _qs.Count * SecondsPerQuestion;
            _totalSeconds = _remaining;
            UpdateTimerLabel();
            _timer = new System.Windows.Forms.Timer { Interval = 1000 };
            _timer.Tick += Timer_Tick;
            _timer.Start();
        }

        // ---------------- Timer ----------------
        void Timer_Tick(object sender, EventArgs e)
        {
            _remaining--;
            UpdateTimerLabel();
            if (_remaining <= 0)
            {
                _timer.Stop();
                Msg.Show("Time is up! Your quiz will be submitted now.", "Quiz",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                Finish();
            }
        }

        void UpdateTimerLabel()
        {
            int r = Math.Max(0, _remaining);
            _ring.Fraction = _totalSeconds > 0 ? r / (float)_totalSeconds : 0f;
            _ring.TimeText = (r / 60).ToString("00") + ":" + (r % 60).ToString("00");
            _ring.Low = r <= 30;
            _ring.Pulse = !_ring.Pulse;
            _ring.Invalidate();
        }

        // ---------------- Quiz flow ----------------
        void GoTo(int i)
        {
            if (i < 0 || i >= _qs.Count) return;
            _index = i;
            ShowQuestion();
        }

        void ShowQuestion()
        {
            var q = _qs[_index];
            _question.Text = q.Text;
            _count.Text = "QUESTION " + (_index + 1) + " OF " + _qs.Count;
            for (int i = 0; i < 4; i++)
                _opt[i].Text = "   " + "ABCD"[i] + ".   " + q.Opts[i];

            PaintOptions();
            PaintNav();

            _barFill.Width = (int)(_barBg.Width * (_index + 1) / (double)_qs.Count);
            _next.Text = (_index == _qs.Count - 1) ? "Finish" : "Next";
            _prev.Enabled = _index > 0;
        }

        void PaintOptions()
        {
            for (int i = 0; i < 4; i++)
            {
                bool sel = _chosen[_index] == i;
                _opt[i].BackColor = sel ? Theme.Primary : OptBg;
                _opt[i].ForeColor = sel ? Color.White : Theme.Dark;
                _opt[i].FlatAppearance.MouseOverBackColor = sel ? Theme.PrimaryDk : OptHover;
            }
        }

        void PaintNav()
        {
            for (int i = 0; i < _navBtns.Count; i++)
            {
                var b = _navBtns[i];
                if (i == _index) { b.BackColor = Theme.Primary; b.ForeColor = Color.White; }
                else if (_chosen[i] >= 0) { b.BackColor = AnsBg; b.ForeColor = AnsFg; }
                else { b.BackColor = OptBg; b.ForeColor = Theme.Dark; }
            }
            if (_index < _navBtns.Count) _navHost.ScrollControlIntoView(_navBtns[_index]);
        }

        void Option_Click(object sender, EventArgs e)
        {
            _chosen[_index] = (int)((Button)sender).Tag;
            PaintOptions();
            PaintNav();
        }

        void Next_Click(object sender, EventArgs e)
        {
            if (_index < _qs.Count - 1)
            {
                GoTo(_index + 1);
                return;
            }

            int unanswered = 0;
            foreach (int c in _chosen) if (c < 0) unanswered++;
            string msg = unanswered > 0
                ? "You have " + unanswered + " unanswered question(s). Submit anyway?"
                : "Submit your quiz now?";

            if (Msg.Show(msg, "Finish Quiz", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            Finish();
        }

        async void Finish()
        {
            if (_finished) return;
            if (_timer != null) _timer.Stop();
            _finished = true;

            // Producer: submission queue mein jati hai, worker grade + save karta hai
            var answers = new string[_qs.Count];
            for (int i = 0; i < _qs.Count; i++) answers[i] = _qs[i].Correct;

            var sub = new Submission
            {
                UserId = Session.UserId,
                Username = Session.Username,
                Chosen = (int[])_chosen.Clone(),
                Correct = answers,
                Priority = 1,
                BurstMs = Math.Max(200, Math.Min(1500, _qs.Count * 100))
            };

            _saving = true;
            foreach (Control c in Controls) if (c != _header) c.Enabled = false;
            UseWaitCursor = true;

            await OsSystem.Submit(sub);   // UI freeze nahi hoti

            _saving = false;
            if (IsDisposed) return;
            UseWaitCursor = false;

            if (sub.Error != null)
                Msg.Show("Your result could not be saved: " + sub.Error, "Quiz",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);

            int score = 0;
            for (int i = 0; i < _qs.Count; i++)
                if (_chosen[i] >= 0 && "ABCD"[_chosen[i]].ToString() == _qs[i].Correct) score++;
            ShowResult(score, _qs.Count);
        }

        // ---------------- Certificate-style result ----------------
        void ShowResult(int score, int total)
        {
            var all = new List<Control>();
            foreach (Control c in Controls) all.Add(c);
            foreach (var c in all) if (c != _header) c.Visible = false;
            _ring.Visible = false;
            _timeCaption.Text = "COMPLETED";
            _timeCaption.Left = ClientSize.Width - 30 - _timeCaption.PreferredWidth;

            double pct = total == 0 ? 0 : score * 100.0 / total;
            bool pass = pct >= Ui.PassPercent;
            Color scoreCol = pass ? Color.FromArgb(22, 163, 74) : Theme.Danger;
            Color borderCol = pass ? Color.FromArgb(202, 138, 4) : Theme.TextDim;
            string name = string.IsNullOrEmpty(Session.FullName) ? Session.Username : Session.FullName;

            var card = Theme.AddCard(this, 700, 440, 95);
            var border = new Panel { Location = new Point(14, 14), Size = new Size(672, 412), BackColor = Color.White };
            border.Paint += (s, e) =>
            {
                using (var pen = new Pen(borderCol, 3))
                    e.Graphics.DrawRectangle(pen, 2, 2, border.Width - 5, border.Height - 5);
            };
            card.Controls.Add(border);

            Func<string, Font, Color, int, int, Label> L = (text, font, color, y, h) =>
            {
                var l = new Label
                {
                    Text = text,
                    AutoSize = false,
                    Size = new Size(672, h),
                    Location = new Point(0, y),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = font,
                    ForeColor = color,
                    BackColor = Color.Transparent
                };
                border.Controls.Add(l);
                return l;
            };

            L(pass ? "CERTIFICATE OF COMPLETION" : "QUIZ RESULT",
              new Font("Segoe UI", 20f, FontStyle.Bold), Theme.Primary, 26, 40);
            L(pass ? "This certificate is proudly presented to" : "Result for",
              new Font("Segoe UI", 11f), Theme.TextDim, 76, 26);
            L(name, new Font("Segoe UI", 30f, FontStyle.Bold), Theme.Dark, 104, 58);
            L("for completing the quiz on " + DateTime.Now.ToString("dd MMM yyyy"),
              new Font("Segoe UI", 11f), Theme.TextDim, 168, 26);
            L(score + " / " + total, new Font("Segoe UI", 42f, FontStyle.Bold), scoreCol, 204, 74);
            L(pct.ToString("0.0") + "%", new Font("Segoe UI", 16f), Theme.TextDim, 280, 32);

            var pill = new Label
            {
                Text = pass ? "PASSED" : "TRY AGAIN",
                AutoSize = false,
                Size = new Size(170, 38),
                Location = new Point((672 - 170) / 2, 326),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = scoreCol
            };
            border.Controls.Add(pill);
            Theme.Round(pill, 19);

            // Review ke liye data
            var items = new List<ReviewItem>();
            for (int i = 0; i < _qs.Count; i++)
                items.Add(new ReviewItem { Question = _qs[i].Text, Opts = _qs[i].Opts, Chosen = _chosen[i], Correct = _qs[i].Correct });

            var review = new Button { Text = "Review Answers", Size = new Size(260, 46), Location = new Point(ClientSize.Width / 2 - 270, 555) };
            Theme.StyleButton(review, Color.FromArgb(13, 148, 136));
            Theme.Round(review, 10);
            review.Click += (s, e) => { using (var rf = new ReviewForm(items)) rf.ShowDialog(this); };
            Controls.Add(review);

            var back = new Button { Text = "Back to Dashboard", Size = new Size(260, 46), Location = new Point(ClientSize.Width / 2 + 10, 555) };
            Theme.StyleButton(back, Theme.Primary);
            Theme.Round(back, 10);
            back.Click += (s, e) => this.Close();
            Controls.Add(back);
        }

        // ---------------- Safety ----------------
        void QuizForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (_saving && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; return; }
            if (!_finished && _qs.Count > 0 && e.CloseReason == CloseReason.UserClosing)
            {
                if (Msg.Show("Quit the quiz? Your progress will be lost.", "Quit Quiz",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    e.Cancel = true;
            }
        }

        // ---- Purani Designer file ke event names (ab kuch nahi karte) ----
        // Agar QuizForm.Designer.cs saaf kar di hai to ye zaroori nahi, lekin rakhne se build error nahi aata.
        private void btnSubmit_Click(object sender, EventArgs e) { }
        private void btnPrev_Click(object sender, EventArgs e) { }
        private void btnNext_Click(object sender, EventArgs e) { }
        private void timer1_Tick(object sender, EventArgs e) { }
        private void QuizForm_Load(object sender, EventArgs e) { }
    }

    // Gol countdown ring (header mein)
    class TimerRing : Panel
    {
        public float Fraction = 1f;
        public string TimeText = "00:00";
        public bool Low;
        public bool Pulse;

        public TimerRing()
        {
            BackColor = Color.Transparent;
            Size = new Size(56, 56);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            var r = new Rectangle(4, 4, Width - 9, Height - 9);
            using (var track = new Pen(Color.FromArgb(90, 255, 255, 255), 5f))
                g.DrawEllipse(track, r);

            Color c = Low ? (Pulse ? Color.FromArgb(254, 202, 202) : Color.FromArgb(252, 120, 120)) : Color.White;
            if (Fraction > 0f)
                using (var arc = new Pen(c, 5f) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
                    g.DrawArc(arc, r, -90, Math.Min(359.9f, 360f * Fraction));

            using (var f = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (var br = new SolidBrush(Color.White))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                g.DrawString(TimeText, f, br, new RectangleF(0, 0, Width, Height), sf);
        }
    }
}