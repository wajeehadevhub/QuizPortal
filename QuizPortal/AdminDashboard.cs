using System;
using System.Drawing;
using System.Windows.Forms;
using QuizPortal.Data;

namespace QuizPortal
{
    public partial class AdminDashboard : Form
    {
        Label _vQuestions, _vStudents, _vAttempts;
        DataGridView _recent;

        public AdminDashboard()
        {
            InitializeComponent();
            Theme.Apply(this);
            BuildUI();
            RefreshStats();
        }

        void BuildUI()
        {
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.ClientSize = new Size(1000, 620);
            this.Text = "Admin Dashboard";

            Theme.HideAllOld(this);   // purane Designer buttons chhupa do

            // ---- Sidebar ----
            var side = new GradientPanel { Dock = DockStyle.Left, Width = 230, Color1 = Color.FromArgb(30, 41, 59), Color2 = Color.FromArgb(49, 46, 129), Angle = 90f };
            Controls.Add(side);
            Theme.AddLabel(side, "Quiz Portal", new Font("Segoe UI", 18f, FontStyle.Bold), Color.White, 24, 28);
            Theme.AddLabel(side, "Admin Panel", new Font("Segoe UI", 9.5f), Color.FromArgb(148, 163, 184), 26, 64);

            Ui.NavButton(side, "Dashboard", 120, true, null, false, "home");
            Ui.NavButton(side, "Add Question", 172, false, btnAddQuestion_Click, false, "plus");
            Ui.NavButton(side, "Manage Questions", 224, false, btnManage_Click, false, "list");
            Ui.NavButton(side, "View Results", 276, false, btnResults_Click, false, "chart");
            Ui.NavButton(side, "Leaderboard", 328, false, btnLeaderboard_Click, false, "trophy");
            Ui.NavButton(side, "Change Password", 380, false, btnPassword_Click, false, "key");
            Ui.NavButton(side, "OS Monitor", 432, false, (s, e) => OpenDialog(new OsMonitorForm()), false, "chart");
            Ui.NavButton(side, "Logout", ClientSize.Height - 70, false, btnLogout_Click, true, "logout");

            // ---- Content ----
            Theme.AddLabel(this, "Dashboard", new Font("Segoe UI", 22f, FontStyle.Bold), Theme.Dark, 260, 24);
            Theme.AddLabel(this, "Welcome back, " + Session.FullName, new Font("Segoe UI", 11f), Theme.TextDim, 263, 66);

            _vQuestions = Ui.StatCard(this, 260, 110, "Total Questions", Theme.Primary, "list");
            _vStudents = Ui.StatCard(this, 505, 110, "Registered Students", Color.FromArgb(13, 148, 136), "users");
            _vAttempts = Ui.StatCard(this, 750, 110, "Quiz Attempts", Color.FromArgb(124, 58, 237), "chart");

            Theme.AddCaption(this, "Recent results", 262, 262);
            _recent = new DataGridView
            {
                Location = new Point(260, 288),
                Size = new Size(710, 300),
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false
            };
            Controls.Add(_recent);
            Theme.StyleGrid(_recent);
            Ui.ColorStatus(_recent);
            Ui.EmptyState(_recent, "No results yet. Results appear here after students take the quiz.");
        }

        void RefreshStats()
        {
            Ui.CountUp(_vQuestions, Ui.Count("SELECT COUNT(*) FROM Questions"));
            Ui.CountUp(_vStudents, Ui.Count("SELECT COUNT(*) FROM Users WHERE Role = 'Student'"));
            Ui.CountUp(_vAttempts, Ui.Count("SELECT COUNT(*) FROM Results"));
            _recent.DataSource = Ui.ResultsTable(null, 6);
            Ui.FormatResultsGrid(_recent);
        }

        void OpenDialog(Form f)
        {
            using (f) { f.ShowDialog(this); }
            RefreshStats();
        }

        private void btnAddQuestion_Click(object sender, EventArgs e) { OpenDialog(new AddQuestionForm()); }
        private void btnManage_Click(object sender, EventArgs e) { OpenDialog(new ManageQuestionsForm()); }
        private void btnResults_Click(object sender, EventArgs e) { OpenDialog(new ResultsForm()); }
        private void btnLeaderboard_Click(object sender, EventArgs e) { OpenDialog(new LeaderboardForm()); }
        private void btnPassword_Click(object sender, EventArgs e) { OpenDialog(new ChangePasswordForm()); }
        private void btnLogout_Click(object sender, EventArgs e) { this.Close(); }

        private void AdminDashboard_Load(object sender, EventArgs e)
        {
            // Designer ke event ke liye rakha hai
        }
    }
}