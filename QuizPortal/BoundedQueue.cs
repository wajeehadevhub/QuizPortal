using System.Collections.Generic;
using System.Threading;

namespace QuizPortal
{
    // Producer-Consumer: bounded buffer
    //   _empty = khali jagahein, _full = tayyar requests, _mutex = list ka lock
    public class BoundedQueue
    {
        public readonly int Capacity;
        public volatile string Algorithm = "FCFS";   // "FCFS", "SJF", "Priority", "RR"

        readonly SemaphoreSlim _empty;
        readonly SemaphoreSlim _full = new SemaphoreSlim(0);
        readonly object _mutex = new object();
        readonly List<Submission> _waiting = new List<Submission>();

        public BoundedQueue(int capacity)
        {
            Capacity = capacity;
            _empty = new SemaphoreSlim(capacity, capacity);
        }

        public int Count
        {
            get { lock (_mutex) return _waiting.Count; }
        }

        // Producer: queue full ho to yahan rukta hai
        public void Add(Submission s)
        {
            _empty.Wait();                 // wait(empty)
            lock (_mutex)                  // wait(mutex) ... signal(mutex)
            {
                s.HoldsSlot = true;
                _waiting.Add(s);
            }
            _full.Release();               // signal(full)
        }

        // Consumer: queue khali ho to yahan rukta hai
        public Submission Take()
        {
            _full.Wait();                  // wait(full)
            Submission s;
            bool freeSlot;
            lock (_mutex)
            {
                s = Scheduler.Next(_waiting, Algorithm);
                freeSlot = s.HoldsSlot;
                s.HoldsSlot = false;
            }
            if (freeSlot) _empty.Release();   // signal(empty)
            return s;
        }

        // Round Robin: adhoori request wapas. Ye empty ka wait NAHI karti,
        // warna saare workers full queue par atak sakte hain (deadlock).
        public void Requeue(Submission s)
        {
            lock (_mutex) _waiting.Add(s);
            _full.Release();
        }
    }
}
