// <copyright file="CefThread.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2026 Syncfusion Inc
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// Dedicated lifecycle thread for the libcef runtime. In external-pump mode
// (multi_threaded_message_loop = 0) the thread that called cef_initialize
// becomes CEF's UI thread, and every subsequent CEF call — including
// cef_browser_host_create_browser_sync which is documented as "callable only
// on the browser process UI thread" — must run on that same thread. Web
// hosts dispatch each request on a different thread-pool thread, so all
// engine work is marshalled onto this single persistent thread instead.
// </summary>

namespace Syncfusion.HtmlConverter.Lib
{
    using System;
    using System.Collections.Concurrent;
    using System.Runtime.ExceptionServices;
    using System.Threading;

    /// <summary>
    /// Owns the single engine ("CEF UI") thread. All CEF lifecycle work —
    /// runtime initialization, browser creation, message pumping, printing and
    /// shutdown — must execute on this thread so it always matches the thread
    /// that initialized CEF, regardless of which thread the host calls from.
    /// </summary>
    internal static class CefThread
    {
        /// <summary>
        /// Guard for lazy thread creation.
        /// </summary>
        private static readonly object SyncRoot = new object();

        /// <summary>
        /// Work queue consumed by the engine thread. Also serializes
        /// concurrent conversions (one browser lifecycle at a time).
        /// </summary>
        private static BlockingCollection<Action> queue;

        /// <summary>
        /// The engine thread instance.
        /// </summary>
        private static Thread thread;

        /// <summary>
        /// Gets a value indicating whether the caller is on the engine thread.
        /// </summary>
        internal static bool IsCurrent
        {
            get
            {
                var current = thread;
                return current != null && ReferenceEquals(current, Thread.CurrentThread);
            }
        }

        /// <summary>
        /// Executes the supplied work on the engine thread, blocking the caller
        /// until it completes and propagating any failure with its original
        /// stack trace and type.
        /// </summary>
        /// <param name="work">Work to execute on the engine thread.</param>
        internal static void Invoke(Action work)
        {
            if (work == null)
            {
                throw new ArgumentNullException("work");
            }

            if (IsCurrent)
            {
                work();
                return;
            }

            Exception failure = null;
            var done = new ManualResetEventSlim(false);
            EnsureThread();
            queue.Add(delegate
            {
                try
                {
                    work();
                }
                catch (Exception ex)
                {
                    failure = ex;
                }
                finally
                {
                    done.Set();
                }
            });

            done.Wait();
            done.Dispose();

            if (failure != null)
            {
                ExceptionDispatchInfo.Capture(failure).Throw();
            }
        }

        /// <summary>
        /// Starts the engine thread on first use.
        /// </summary>
        private static void EnsureThread()
        {
            lock (SyncRoot)
            {
                if (thread != null && thread.IsAlive)
                {
                    return;
                }

                queue = new BlockingCollection<Action>();
                thread = new Thread(ThreadProc)
                {
                    IsBackground = true,
                    Name = "Syncfusion CEF engine thread",
                };
                thread.Start();
            }
        }

        /// <summary>
        /// Body of the engine thread: drains the work queue until the process
        /// exits. The thread never ends, so the CEF UI thread identity is
        /// stable for the whole process lifetime.
        /// </summary>
        private static void ThreadProc()
        {
            foreach (Action work in queue.GetConsumingEnumerable())
            {
                work();
            }
        }
    }
}
