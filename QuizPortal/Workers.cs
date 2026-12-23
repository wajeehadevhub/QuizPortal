using System;
using System.Data.SQLite;
using System.Threading;
using QuizPortal.Data;

namespace QuizPortal
{
    // TEMPORARY STUB - ye file Member 2 ki hai, wo isay apne code se badlega
    public static class Workers
    {
        static readonly object SaveLock = new object();

        public static void Start(BoundedQueue queue)
        {
            for (int i = 1; i <= 3; i++)
            {
                int id = i;
                var t = new Thread(() => Run(id, queue));
                t.IsBackground = true;
                t.Start();
            }
        }

        static void Run(int workerId, BoundedQueue queue)
        {
            while (true)
            {
                Submission s = queue.Take();
                if (s.Started == default(DateTime)) s.Started = DateTime.Now;

                int run = queue.Algorithm == "RR"
                    ? Math.Min(Scheduler.QuantumMs, s.RemainingMs)
                    : s.RemainingMs;

                long start = GanttLog.Now;
                Thread.Sleep(run);                       // grading ka time
                GanttLog.Add(workerId, s.Id, start, GanttLog.Now);
                s.RemainingMs -= run;

                if (s.RemainingMs > 0) { queue.Requeue(s); continue; }

                try
                {
                    for (int i = 0; i < s.Chosen.Length; i++)
                        if (s.Chosen[i] >= 0 && "ABCD"[s.Chosen[i]].ToString() == s.Correct[i]) s.Score++;
                    if (!s.IsSimulated) Save(s);
                }
                catch (Exception ex) { s.Error = ex.Message; }

                OsSystem.Complete(s);
            }
        }

        static void Save(Submission s)
        {
            lock (SaveLock)
            {
                using (var con = Db.Get())
                {
                    con.Open();
                    using (var cmd = new SQLiteCommand(
                        "INSERT INTO Results (UserId, Username, Score, Total, TakenOn) " +
                        "VALUES (@uid, @un, @s, @t, @d)", con))
                    {
                        cmd.Parameters.AddWithValue("@uid", s.UserId);
                        cmd.Parameters.AddWithValue("@un", s.Username);
                        cmd.Parameters.AddWithValue("@s", s.Score);
                        cmd.Parameters.AddWithValue("@t", s.Correct.Length);
                        cmd.Parameters.AddWithValue("@d", DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }
    }
}
