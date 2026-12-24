using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

namespace RavenIron.Restless
{
    /// <summary>
    /// All of Restless's work runs in here: one coroutine that gives its jobs a few milliseconds a frame (MsPerFrame)
    /// and carries on in the next frame where it stopped. A job is an ordinary iterator:
    ///   yield return null              a good place to stop, if this frame's time is used up
    ///   yield return Worker.NextFrame  stop here for this frame, whatever time is left
    ///   yield return Worker.Later(s)   let other jobs go first for s seconds
    ///   yield return AnotherIterator() run that to its end, then carry on
    /// Jobs run one after another, never side by side. A job that throws, or that is dropped because the world closed,
    /// is disposed, so its `finally` blocks always run.
    /// </summary>
    internal static class Worker
    {
        internal static readonly object NextFrame = new object();

        private sealed class Wait { public float Seconds; }
        internal static object Later(float seconds) => new Wait { Seconds = seconds };

        internal sealed class Job
        {
            public string Name;
            public Action<Exception> OnError;
            public float ResumeAt;
            public readonly Stack<IEnumerator> Stack = new Stack<IEnumerator>();

            // What the job cost, for the log: how many frames it touched and its longest single step.
            public int Frames;
            public double LongestMs, TotalMs;
            public string Phase = "", LongestPhase = "";
            /// <summary>The longest step of every phase, for the verbose log.</summary>
            public readonly Dictionary<string, double> Phases = new Dictionary<string, double>();

            public void ResetCost() { Frames = 0; LongestMs = TotalMs = 0; Phase = LongestPhase = ""; Phases.Clear(); }
        }

        private static readonly List<Job> Jobs = new List<Job>();

        /// <summary>The job whose step is running right now; only valid inside a job.</summary>
        internal static Job Current { get; private set; }
        internal static bool Idle => Jobs.Count == 0;

        internal static void Phase(string name) { if (Current != null) Current.Phase = name; }

        /// <param name="first">Ahead of everything waiting: an admin is looking at the console.</param>
        internal static void Run(string name, IEnumerator body, bool first = false, Action<Exception> onError = null)
        {
            var job = new Job { Name = name, OnError = onError };
            job.Stack.Push(body);
            if (first) Jobs.Insert(0, job); else Jobs.Add(job);
        }

        /// <summary>The world closed: drop everything, letting each job clean up.</summary>
        internal static void Clear()
        {
            var all = Jobs.ToArray();
            Jobs.Clear();
            foreach (var j in all) Dispose(j);
        }

        internal static IEnumerator Loop()
        {
            while (true)
            {
                try { Frame(); }
                catch (Exception e) { Plugin.Log.LogError($"The worker failed: {e}"); }
                yield return null;
            }
            // ReSharper disable once IteratorNeverReturns
        }

        private static void Frame()
        {
            if (Jobs.Count == 0) return;
            double budget = Plugin.MsPerFrame.Value;
            var frame = Stopwatch.StartNew();
            Job counted = null;
            while (frame.Elapsed.TotalMilliseconds < budget)
            {
                Job job = null;
                foreach (var j in Jobs) if (j.ResumeAt <= Time.time) { job = j; break; }
                if (job == null) return;
                if (counted != job) { job.Frames++; counted = job; }
                if (Step(job) == Then.EndFrame) return;
            }
        }

        private enum Then { GoOn, EndFrame }

        private static Then Step(Job job)
        {
            var top = job.Stack.Peek();
            var watch = Stopwatch.StartNew();
            bool more;
            Current = job;
            try { more = top.MoveNext(); }
            catch (Exception e)
            {
                Jobs.Remove(job);
                Dispose(job);
                Plugin.Log.LogError($"{job.Name} failed: {e}");
                try { job.OnError?.Invoke(e); } catch (Exception e2) { Plugin.Log.LogError(e2); }
                return Then.EndFrame;
            }
            finally
            {
                Current = null;
                double ms = watch.Elapsed.TotalMilliseconds;
                job.TotalMs += ms;
                if (ms > job.LongestMs) { job.LongestMs = ms; job.LongestPhase = job.Phase; }
                if (!job.Phases.TryGetValue(job.Phase, out var most) || ms > most) job.Phases[job.Phase] = ms;
            }

            if (!more)
            {
                (job.Stack.Pop() as IDisposable)?.Dispose();
                if (job.Stack.Count == 0) Jobs.Remove(job);
                return Then.GoOn;
            }
            switch (top.Current)
            {
                case IEnumerator inner: job.Stack.Push(inner); return Then.GoOn;
                case Wait w: job.ResumeAt = Time.time + w.Seconds; return Then.GoOn;
                default: return ReferenceEquals(top.Current, NextFrame) ? Then.EndFrame : Then.GoOn;
            }
        }

        private static void Dispose(Job job)
        {
            while (job.Stack.Count > 0)
            {
                try { (job.Stack.Pop() as IDisposable)?.Dispose(); }
                catch (Exception e) { Plugin.Log.LogError($"Cleaning up after {job.Name}: {e}"); }
            }
        }
    }
}
