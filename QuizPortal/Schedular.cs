using System;
using System.Collections.Generic;

namespace QuizPortal
{
    public static class Scheduler
    {
        // Round Robin mein har request ko ek baari mein itna time
        public const int QuantumMs = 500;

        // algorithm: "FCFS", "SJF", "Priority" ya "RR"
        public static Submission Next(List<Submission> waiting, string algorithm)
        {
            if (waiting.Count == 0) return null;

            Submission next = waiting[0];

            // RR mein list ki pehli request hi agli hoti hai
            if (algorithm != "RR")
            {
                foreach (Submission s in waiting)
                {
                    if (IsBetter(s, next, algorithm))
                        next = s;
                }
            }

            waiting.Remove(next);
            return next;
        }

        static bool IsBetter(Submission a, Submission b, string algorithm)
        {
            if (algorithm == "SJF")
                return a.BurstMs < b.BurstMs;        // chhota kaam pehle

            if (algorithm == "Priority")
                return a.Priority < b.Priority;      // 1 sab se aham

            return a.Arrived < b.Arrived;            // FCFS
        }
    }
}