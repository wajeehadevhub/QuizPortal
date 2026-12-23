using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace QuizPortal
{
    // Poore app ke liye aik hi queue. Teeno members ka kaam yahan judta hai.
    public static class OsSystem
    {
        public static readonly BoundedQueue Queue = new BoundedQueue(10);

        static readonly object _lock = new object();
        static readonly List<Submission> _done = new List<Submission>();
        static bool _started;
        static int _nextId;
        static int _pending;

        public static bool Busy
        {
            get { lock (_lock) return _pending > 0; }
        }

        // Real student ki submission
        public static Task Submit(Submission s)
        {
            Register(s);
            return Task.Run(() => { Queue.Add(s); return (Task)s.Done.Task; });
        }

        // Fake students. Seed fixed hai, to har algorithm ko same kaam milta hai.
        public static void Simulate(int count)
        {
            var rnd = new Random(42);
            var list = new List<Submission>();
            for (int i = 1; i <= count; i++)
            {
                var s = new Submission
                {
                    Username = "Sim " + i,
                    Chosen = new[] { rnd.Next(4), rnd.Next(4), rnd.Next(4) },
                    Correct = new[] { "A", "B", "C" },
                    Priority = rnd.Next(1, 6),
                    BurstMs = rnd.Next(2, 16) * 100,
                    IsSimulated = true
                };
                Register(s);
                list.Add(s);
            }

            var producer = new Thread(() => { foreach (var s in list) Queue.Add(s); });
            producer.IsBackground = true;
            producer.Start();
        }

        static void Register(Submission s)
        {
            lock (_lock)
            {
                if (!_started) { Workers.Start(Queue); _started = true; }
                s.Id = ++_nextId;
                _pending++;
            }
            s.RemainingMs = s.BurstMs;
            s.Arrived = DateTime.Now;
        }

        // Worker kaam khatam kar ke ye call kare
        public static void Complete(Submission s)
        {
            s.Finished = DateTime.Now;
            lock (_lock)
            {
                _done.Add(s);
                _pending--;
            }
            s.Done.TrySetResult(true);
        }

        public static List<Submission> DoneList()
        {
            lock (_lock) return new List<Submission>(_done);
        }

        public static void ClearHistory()
        {
            lock (_lock) _done.Clear();
            GanttLog.Clear();
        }
    }
}
