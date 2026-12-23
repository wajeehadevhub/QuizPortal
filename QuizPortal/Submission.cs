using System;
using System.Threading.Tasks;

namespace QuizPortal
{
    public class Submission
    {
        public int UserId;
        public string Username;
        public int[] Chosen;
        public string[] Correct;
        public int Priority;
        public int BurstMs;
        public int RemainingMs;
        public DateTime Arrived, Started, Finished;

        // Member 1: queue aur QuizForm ke liye
        public int Id, Score;
        public bool IsSimulated;
        public bool HoldsSlot;     // bounded queue ki jagah li hui hai?
        public string Error;       // save fail ho to wajah
        public readonly TaskCompletionSource<bool> Done =
            new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
    }
}