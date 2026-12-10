// <copyright file="PdfPrintCallbackHandler.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2026 Syncfusion Inc.
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// Managed implementation of cef_pdf_print_callback_t used to detect PrintToPDF
// completion inside the CEF message loop.
// </summary>

namespace Syncfusion.HtmlConverter.Lib.Handlers
{
    using System;
    using System.Runtime.InteropServices;
    using System.Threading;

    /// <summary>
    /// Implementation of <c>cef_pdf_print_callback_t</c>. The single method
    /// <c>on_pdf_print_finished</c> is invoked by CEF on the browser process UI
    /// thread once PDF generation finishes (successfully or not).
    /// </summary>
    internal sealed class PdfPrintCallbackHandler : CefHandlerBase
    {
        /// <summary>
        /// Delegate matching cef_pdf_print_callback_t::on_pdf_print_finished.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnPdfPrintFinishedDelegate(IntPtr self, IntPtr path, int ok);

        /// <summary>
        /// Completion flag visible across threads.
        /// </summary>
        private ManualResetEventSlim completed;

        /// <summary>
        /// Result of the PDF print operation.
        /// </summary>
        private bool success;

        /// <summary>
        /// Initializes a new instance of the <see cref="PdfPrintCallbackHandler"/> class.
        /// </summary>
        public PdfPrintCallbackHandler()
            : base(Marshal.SizeOf<CefPdfPrintCallback>())
        {
            this.completed = new ManualResetEventSlim(false);
            this.WriteBase(Marshal.SizeOf<CefPdfPrintCallback>());

            var onPdfPrintFinished = new OnPdfPrintFinishedDelegate(this.OnPdfPrintFinished);
            IntPtr fn = this.Root(onPdfPrintFinished);
            this.WriteFunctionPointer(Offset<CefPdfPrintCallback>(nameof(CefPdfPrintCallback.OnPdfPrintFinished)), fn);
        }

        /// <summary>
        /// Gets a wait handle that is set once PDF printing has finished.
        /// </summary>
        internal ManualResetEventSlim Completed
        {
            get { return this.completed; }
        }

        /// <summary>
        /// Gets a value indicating whether the PDF print operation succeeded.
        /// </summary>
        internal bool Success
        {
            get { return this.success; }
        }

        /// <summary>
        /// Resets the callback so it can be reused for another conversion.
        /// </summary>
        internal void Reset()
        {
            this.success = false;
            this.completed.Reset();
        }

        /// <summary>
        /// on_pdf_print_finished implementation.
        /// </summary>
        private void OnPdfPrintFinished(IntPtr self, IntPtr path, int ok)
        {
            this.success = ok != 0;
            this.completed.Set();
        }

        /// <summary>
        /// Releases the wait handle along with the native struct.
        /// </summary>
        /// <param name="disposing">true when called from Dispose.</param>
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && this.completed != null)
            {
                this.completed.Dispose();
                this.completed = null;
            }
        }
    }
}