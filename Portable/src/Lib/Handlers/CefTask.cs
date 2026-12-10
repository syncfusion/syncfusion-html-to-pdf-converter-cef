// <copyright file="CefTask.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2026 Syncfusion Inc.
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// Managed implementation of cef_task_t used to marshal work onto CEF's UI
// thread via cef_post_task(CEF_UIT). Required under multi-threaded message
// loop mode, where the UI thread is owned by CEF and DevTools calls
// (execute_dev_tools_method) silently no-op (return 0) from any other thread.
// </summary>

namespace Syncfusion.HtmlConverter.Lib.Handlers
{
    using System;
    using System.Runtime.InteropServices;
    using System.Threading;

    /// <summary>
    /// Managed <c>cef_task_t</c>. Allocates the native struct (base ref-counted
    /// header + execute function pointer), roots the execute delegate and runs
    /// the supplied action when CEF executes the task on the target thread.
    /// The caller keeps the instance rooted until <see cref="Wait"/> returns;
    /// CEF add_refs the task while it is queued so the native struct must stay
    /// valid until execution completes.
    /// </summary>
    internal sealed class CefTask : CefHandlerBase
    {
        /// <summary>
        /// Managed layout of <c>cef_task_t</c> (119 cef_task_capi.h): base +
        /// execute. Sequential layout with function-pointer-sized alignment.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        internal struct CefTaskStruct
        {
            /// <summary>cef_base_ref_counted_t: size + 4 function pointers.</summary>
            public CefBaseRefCounted Base;

            /// <summary>void (CEF_CALLBACK* execute)(cef_task_t* self).</summary>
            public IntPtr Execute;
        }

        /// <summary>Delegate for cef_task_t::execute.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void ExecuteDelegate(IntPtr self);

        /// <summary>Work to run on the CEF target thread.</summary>
        private readonly Action work;

        /// <summary>Signals when the task has executed or failed to post.</summary>
        private readonly ManualResetEventSlim done = new ManualResetEventSlim(false);

        /// <summary>Failure captured inside execute, rethrown on the waiting thread.</summary>
        private Exception failure;

        /// <summary>
        /// Initializes the task and writes the native struct.
        /// </summary>
        /// <param name="work">Action executed on the CEF target thread.</param>
        public CefTask(Action work)
            : base(Marshal.SizeOf<CefTaskStruct>())
        {
            this.work = work ?? throw new ArgumentNullException("work");
            int size = Marshal.SizeOf<CefTaskStruct>();
            this.WriteBase(size);
            this.WriteFunctionPointer(
                Offset<CefTaskStruct>(nameof(CefTaskStruct.Execute)),
                this.Root(new ExecuteDelegate(this.OnExecute)));
        }

        /// <summary>
        /// Posts the task to the specified CEF thread and blocks the caller
        /// until the task has executed. When the post fails (returns 0) the
        /// action runs inline on the calling thread as a fallback so callers
        /// observe uniform success/failure semantics.
        /// </summary>
        /// <param name="threadId">Target CEF thread (e.g. TID_UI).</param>
        internal void PostAndWait(CefThreadId threadId)
        {
            int posted = CefNativeMethods.CefPostTask(threadId, this.Pointer);

            if (posted == 0)
            {
                // Post rejected (e.g. message loop already shut down): run
                // inline so the caller still gets deterministic behavior.
                try
                {
                    this.work();
                }
                catch (Exception ex)
                {
                    this.failure = ex;
                }
                finally
                {
                    this.done.Set();
                }
            }

            this.done.Wait();
            if (this.failure != null)
            {
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(this.failure).Throw();
            }
        }

        /// <summary>
        /// execute() implementation; runs on the CEF target thread.
        /// </summary>
        private void OnExecute(IntPtr self)
        {
            try
            {
                this.work();
            }
            catch (Exception ex)
            {
                this.failure = ex;
            }
            finally
            {
                this.done.Set();
            }
        }

        /// <summary>
        /// Disposes the wait handle and frees the native struct.
        /// </summary>
        /// <param name="disposing">true when called from Dispose.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                this.done.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}
