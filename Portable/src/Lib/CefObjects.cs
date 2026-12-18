// <copyright file="CefObjects.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2026 Syncfusion Inc.
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// Provides safe, typed accessors over raw CEF object pointers. Each accessor reads
// the embedded function-pointer table of the underlying C structure and invokes
// the requested method with the correct native calling convention.
// </summary>

namespace Syncfusion.HtmlConverter.Lib
{
    using System;
    using System.Runtime.InteropServices;

    /// <summary>
    /// Base class for wrappers over CEF ref-counted objects. Adds a reference on
    /// wrap and releases it on dispose so the native object lifetime is extended
    /// for as long as the wrapper holds the pointer.
    /// </summary>
    internal abstract class CefObject : IDisposable
    {
        /// <summary>
        /// Raw pointer to the native object.
        /// </summary>
        private IntPtr pointer;

        /// <summary>
        /// Initializes a new instance of the <see cref="CefObject"/> class.
        /// </summary>
        /// <param name="pointer">Raw native pointer.</param>
        protected CefObject(IntPtr pointer)
        {
            this.pointer = pointer;
            if (pointer != IntPtr.Zero)
            {
                NativeBase.AddRef(pointer);
            }
        }

        /// <summary>
        /// Gets a value indicating whether the underlying native pointer is valid.
        /// </summary>
        internal bool IsValid
        {
            get { return this.pointer != IntPtr.Zero; }
        }

        /// <summary>
        /// Gets the raw pointer held by this wrapper.
        /// </summary>
        internal IntPtr Pointer
        {
            get { return this.pointer; }
        }

        /// <summary>
        /// Releases the native reference held by this wrapper.
        /// </summary>
        public void Dispose()
        {
            if (this.pointer != IntPtr.Zero)
            {
                NativeBase.Release(this.pointer);
                this.pointer = IntPtr.Zero;
            }

            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// Helper aggregating the cef_base_ref_counted_t inline functions.
        /// </summary>
        internal static class NativeBase
        {
            /// <summary>
            /// Reads the size field of any ref-counted CEF object.
            /// </summary>
            internal static UIntPtr GetSize(IntPtr pointer)
            {
                return Marshal.PtrToStructure<NativeBaseLayout>(pointer).Size;
            }

            /// <summary>
            /// Increments the reference count of the object.
            /// </summary>
            internal static void AddRef(IntPtr pointer)
            {
                var layout = Marshal.PtrToStructure<NativeBaseLayout>(pointer);
                if (layout.AddRef != IntPtr.Zero)
                {
                    Marshal.GetDelegateForFunctionPointer<CefAddRefDelegate>(layout.AddRef)(pointer);
                }
            }

            /// <summary>
            /// Decrements the reference count; the object self-deletes at zero.
            /// </summary>
            internal static void Release(IntPtr pointer)
            {
                var layout = Marshal.PtrToStructure<NativeBaseLayout>(pointer);
                if (layout.Release != IntPtr.Zero)
                {
                    Marshal.GetDelegateForFunctionPointer<CefReleaseDelegate>(layout.Release)(pointer);
                }
            }

            [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
            private delegate void CefAddRefDelegate(IntPtr self);

            [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
            private delegate int CefReleaseDelegate(IntPtr self);

            [StructLayout(LayoutKind.Sequential)]
            private struct NativeBaseLayout
            {
                public UIntPtr Size;
                public IntPtr AddRef;
                public IntPtr Release;
                public IntPtr HasOneRef;
                public IntPtr HasAtLeastOneRef;
            }
        }
    }

    /// <summary>
    /// Typed wrapper over a cef_browser_t pointer.
    /// </summary>
    internal sealed class CefBrowserObject : CefObject
    {
        /// <summary>
        /// Delegate for cef_browser_t::get_host.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr GetHostDelegate(IntPtr self);

        /// <summary>
        /// Delegate for cef_browser_t::get_main_frame.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr GetMainFrameDelegate(IntPtr self);

        /// <summary>
        /// Delegate for cef_browser_t::get_identifier.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int GetIdentifierDelegate(IntPtr self);

        /// <summary>
        /// Delegate for cef_browser_t::has_document.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int HasDocumentDelegate(IntPtr self);

        /// <summary>
        /// Initializes a new instance of the <see cref="CefBrowserObject"/> class.
        /// </summary>
        /// <param name="pointer">Raw cef_browser_t pointer.</param>
        internal CefBrowserObject(IntPtr pointer)
            : base(pointer)
        {
        }

        /// <summary>
        /// Returns the browser host object wrapper.
        /// </summary>
        /// <returns>A <see cref="CefBrowserHostObject"/> instance.</returns>
        internal CefBrowserHostObject GetHost()
        {
            var fn = this.GetFunctionPointer(offsetof_browser_get_host);
            var host = Marshal.GetDelegateForFunctionPointer<GetHostDelegate>(fn)(this.Pointer);
            return new CefBrowserHostObject(host);
        }

        /// <summary>
        /// Returns the main (top-level) frame wrapper.
        /// </summary>
        /// <returns>A <see cref="CefFrameObject"/> instance.</returns>
        internal CefFrameObject GetMainFrame()
        {
            var fn = this.GetFunctionPointer(offsetof_browser_get_main_frame);
            var frame = Marshal.GetDelegateForFunctionPointer<GetMainFrameDelegate>(fn)(this.Pointer);
            return new CefFrameObject(frame);
        }

        /// <summary>
        /// Returns the globally unique identifier for this browser.
        /// </summary>
        /// <returns>The browser identifier.</returns>
        internal int GetIdentifier()
        {
            var fn = this.GetFunctionPointer(offsetof_browser_get_identifier);
            return Marshal.GetDelegateForFunctionPointer<GetIdentifierDelegate>(fn)(this.Pointer);
        }

        /// <summary>
        /// Returns true if a document has been loaded in the browser.
        /// </summary>
        /// <returns>true when a document is loaded; otherwise false.</returns>
        internal bool HasDocument()
        {
            var fn = this.GetFunctionPointer(offsetof_browser_has_document);
            return Marshal.GetDelegateForFunctionPointer<HasDocumentDelegate>(fn)(this.Pointer) != 0;
        }

        /// <summary>
        /// Reads the embedded function pointer at the supplied slot index.
        /// </summary>
        /// <param name="slot">Byte offset of the function pointer inside the struct.</param>
        /// <returns>The native function pointer.</returns>
        private IntPtr GetFunctionPointer(int slot)
        {
            IntPtr table = this.Pointer;
            return Marshal.ReadIntPtr(table, slot);
        }

        // Pre-computed offsets (bytes) of function pointers within cef_browser_t.
        private static readonly int offsetof_browser_get_host = OffsetOfBrowserField(nameof(CefBrowser.GetHost));
        private static readonly int offsetof_browser_get_main_frame = OffsetOfBrowserField(nameof(CefBrowser.GetMainFrame));
        private static readonly int offsetof_browser_get_identifier = OffsetOfBrowserField(nameof(CefBrowser.GetIdentifier));
        private static readonly int offsetof_browser_has_document = OffsetOfBrowserField(nameof(CefBrowser.HasDocument));

        /// <summary>
        /// Computes the byte offset of a function pointer slot within the browser vtable.
        /// </summary>
        private static int OffsetOfBrowserField(string field)
        {
            return CefVTableOffset.GetOffset<CefBrowser>(field);
        }
    }

    /// <summary>
    /// Typed wrapper over a cef_browser_host_t pointer.
    /// </summary>
    internal sealed class CefBrowserHostObject : CefObject
    {
        /// <summary>
        /// Delegate for cef_browser_host_t::close_browser.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void CloseBrowserDelegate(IntPtr self, int forceClose);

        /// <summary>
        /// Delegate for cef_browser_host_t::print_to_pdf.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void PrintToPdfDelegate(IntPtr self, ref CefStringUtf16 path, IntPtr settings, IntPtr callback);

        /// <summary>
        /// Delegate for cef_browser_host_t::was_resized.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void WasResizedDelegate(IntPtr self);

        /// <summary>
        /// Delegate for cef_browser_host_t::was_hidden.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void WasHiddenDelegate(IntPtr self, int hidden);

        /// <summary>
        /// Delegate for cef_browser_host_t::get_windowless_frame_rate.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int GetWindowlessFrameRateDelegate(IntPtr self);

        /// <summary>
        /// Delegate for cef_browser_host_t::set_windowless_frame_rate.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void SetWindowlessFrameRateDelegate(IntPtr self, int frameRate);

        /// <summary>
        /// Delegate for cef_browser_host_t::send_external_begin_frame.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void SendExternalBeginFrameDelegate(IntPtr self);

        /// <summary>
        /// Delegate for cef_browser_host_t::send_dev_tools_message.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int SendDevToolsMessageDelegate(IntPtr self, IntPtr message, UIntPtr messageSize);

        /// <summary>
        /// Delegate for cef_browser_host_t::execute_dev_tools_method.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int ExecuteDevToolsMethodDelegate(IntPtr self, int messageId, ref CefStringUtf16 method, IntPtr paramsPtr);

        /// <summary>
        /// Initializes a new instance of the <see cref="CefBrowserHostObject"/> class.
        /// </summary>
        /// <param name="pointer">Raw cef_browser_host_t pointer.</param>
        internal CefBrowserHostObject(IntPtr pointer)
            : base(pointer)
        {
        }

        /// <summary>
        /// Requests that the browser close.
        /// </summary>
        /// <param name="forceClose">Set true to skip unload handlers and user prompts.</param>
        internal void CloseBrowser(bool forceClose)
        {
            var fn = this.ReadFunctionPointer(OffsetOfHostField(nameof(CefBrowserHost.CloseBrowser)));
            Marshal.GetDelegateForFunctionPointer<CloseBrowserDelegate>(fn)(this.Pointer, forceClose ? 1 : 0);
        }

        /// <summary>
        /// Prints the browser contents to a PDF file and executes |callback| on completion.
        /// </summary>
        /// <param name="pdfPath">Full path of the PDF to generate.</param>
        /// <param name="settings">marshalled CefPdfPrintSettings struct reference.</param>
        /// <param name="callback">PDF print callback implementation pointer (cef_pdf_print_callback_t).</param>
        internal void PrintToPdf(string pdfPath, ref CefPdfPrintSettings settings, IntPtr callback)
        {
            CefStringUtf16 path = CefString.Wrap(pdfPath);
            IntPtr settingsPtr = Marshal.AllocHGlobal(Marshal.SizeOf<CefPdfPrintSettings>());
            try
            {
                // NOTE: HeaderTemplate/FooterTemplate (and PageRanges) are
                // embedded CefStringUtf16 buffers ALREADY WRAPPED and kept
                // alive by the caller's settings struct — do NOT reset them
                // to default here; zeroing them makes Chromium fall back to
                // its DEFAULT header/footer (date/title/url/page number),
                // silently discarding the user's HTML header/footer
                // templates (found by the combination matrix, furniture
                // cases: text was <date/title/url> instead of the custom
                // template markers).
                Marshal.StructureToPtr(settings, settingsPtr, false);
                var fn = this.ReadFunctionPointer(OffsetOfHostField(nameof(CefBrowserHost.PrintToPdf)));
                Marshal.GetDelegateForFunctionPointer<PrintToPdfDelegate>(fn)(this.Pointer, ref path, settingsPtr, callback);
            }
            finally
            {
                Marshal.FreeHGlobal(settingsPtr);
                CefString.Free(ref path);
            }
        }

        /// <summary>
        /// Notifies the browser that the widget has been resized.
        /// </summary>
        internal void WasResized()
        {
            var fn = this.ReadFunctionPointer(OffsetOfHostField(nameof(CefBrowserHost.WasResized)));
            Marshal.GetDelegateForFunctionPointer<WasResizedDelegate>(fn)(this.Pointer);
        }

        /// <summary>
        /// Notifies the browser that it has been hidden or shown.
        /// </summary>
        /// <param name="hidden">true to hide the browser; false to show.</param>
        internal void WasHidden(bool hidden)
        {
            var fn = this.ReadFunctionPointer(OffsetOfHostField(nameof(CefBrowserHost.WasHidden)));
            Marshal.GetDelegateForFunctionPointer<WasHiddenDelegate>(fn)(this.Pointer, hidden ? 1 : 0);
        }

        /// <summary>
        /// Issues a BeginFrame request to Chromium (external begin frame mode).
        /// </summary>
        internal void SendExternalBeginFrame()
        {
            var fn = this.ReadFunctionPointer(OffsetOfHostField(nameof(CefBrowserHost.SendExternalBeginFrame)));
            Marshal.GetDelegateForFunctionPointer<SendExternalBeginFrameDelegate>(fn)(this.Pointer);
        }

        /// <summary>
        /// Returns true when window rendering is disabled (windowless browser).
        /// </summary>
        internal bool IsWindowRenderingDisabled()
        {
            var fn = this.ReadFunctionPointer(OffsetOfHostField(nameof(CefBrowserHost.IsWindowRenderingDisabled)));
            return Marshal.GetDelegateForFunctionPointer<IntReturnDelegate>(fn)(this.Pointer) != 0;
        }

        /// <summary>Delegate for host methods returning int and taking only self.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int IntReturnDelegate(IntPtr self);

        /// <summary>
        /// Executes a function call over the DevTools protocol.
        /// </summary>
        /// <param name="messageId">Incremental identifier for the message.</param>
        /// <param name="method">DevTools method name.</param>
        /// <param name="paramsPtr">Pointer to a cef_dictionary_value_t with parameters, or IntPtr.Zero.</param>
        /// <returns>The assigned message id when submitted for validation, otherwise 0.</returns>
        internal int ExecuteDevToolsMethod(int messageId, string method, IntPtr paramsPtr)
        {
            CefStringUtf16 methodString = CefString.Wrap(method);
            try
            {
                var fn = this.ReadFunctionPointer(OffsetOfHostField(nameof(CefBrowserHost.ExecuteDevToolsMethod)));
                return Marshal.GetDelegateForFunctionPointer<ExecuteDevToolsMethodDelegate>(fn)(this.Pointer, messageId, ref methodString, paramsPtr);
            }
            finally
            {
                CefString.Free(ref methodString);
            }
        }

        /// <summary>
        /// Sends a raw DevTools protocol call encoded as UTF-8 JSON.
        /// </summary>
        /// <param name="message">UTF-8 JSON dictionary with id/function/params.</param>
        /// <returns>true if submitted on the UI thread; false otherwise.</returns>
        internal bool SendDevToolsMessage(byte[] message)
        {
            if (message == null || message.Length == 0)
            {
                return false;
            }

            IntPtr buffer = Marshal.AllocHGlobal(message.Length);
            try
            {
                Marshal.Copy(message, 0, buffer, message.Length);
                var fn = this.ReadFunctionPointer(OffsetOfHostField(nameof(CefBrowserHost.SendDevToolsMessage)));
                return Marshal.GetDelegateForFunctionPointer<SendDevToolsMessageDelegate>(fn)(this.Pointer, buffer, (UIntPtr)message.Length) != 0;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        /// <summary>
        /// Reads the embedded function pointer at the supplied byte offset.
        /// </summary>
        /// <param name="offset">Byte offset of the slot.</param>
        /// <returns>The native function pointer.</returns>
        private IntPtr ReadFunctionPointer(int offset)
        {
            return Marshal.ReadIntPtr(this.Pointer, offset);
        }

        /// <summary>
        /// Computes the byte offset of a function pointer slot within the host vtable.
        /// </summary>
        private static int OffsetOfHostField(string field)
        {
            return CefVTableOffset.GetOffset<CefBrowserHost>(field);
        }
    }

    /// <summary>
    /// Typed wrapper over a cef_frame_t pointer.
    /// </summary>
    internal sealed class CefFrameObject : CefObject
    {
        /// <summary>
        /// Delegate for cef_frame_t::load_url.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void LoadUrlDelegate(IntPtr self, ref CefStringUtf16 url);

        /// <summary>
        /// Delegate for cef_frame_t::load_request.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void LoadRequestDelegate(IntPtr self, IntPtr request);

        /// <summary>
        /// Delegate for cef_frame_t::execute_java_script.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void ExecuteJavaScriptDelegate(IntPtr self, ref CefStringUtf16 code, ref CefStringUtf16 scriptUrl, int startLine);

        /// <summary>
        /// Delegate for cef_frame_t::is_main.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int IsMainDelegate(IntPtr self);

        /// <summary>
        /// Delegate for cef_frame_t::get_url.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr GetUrlDelegate(IntPtr self);

        /// <summary>
        /// Initializes a new instance of the <see cref="CefFrameObject"/> class.
        /// </summary>
        /// <param name="pointer">Raw cef_frame_t pointer.</param>
        internal CefFrameObject(IntPtr pointer)
            : base(pointer)
        {
        }

        /// <summary>
        /// Loads the specified URL in this frame.
        /// </summary>
        /// <param name="url">URL to load.</param>
        internal void LoadUrl(string url)
        {
            CefStringUtf16 nativeUrl = CefString.Wrap(url);
            try
            {
                var fn = this.ReadFunctionPointer(OffsetOfFrameField(nameof(CefFrame.LoadUrl)));
                Marshal.GetDelegateForFunctionPointer<LoadUrlDelegate>(fn)(this.Pointer, ref nativeUrl);
            }
            finally
            {
                CefString.Free(ref nativeUrl);
            }
        }

        /// <summary>
        /// Loads the navigation represented by the supplied request object.
        /// The request must be created via cef_request_create (writable) and is
        /// the canonical way to drive a POST navigation; the request objects
        /// handed to on_before_browse are read-only in CEF 119 and mutations
        /// made in on_before_resource_load cannot replace the upload stream of
        /// an already-started navigation.
        /// </summary>
        /// <param name="request">Raw cef_request_t pointer to navigate with.</param>
        internal void LoadRequest(IntPtr request)
        {
            var fn = this.ReadFunctionPointer(OffsetOfFrameField(nameof(CefFrame.LoadRequest)));
            Marshal.GetDelegateForFunctionPointer<LoadRequestDelegate>(fn)(this.Pointer, request);
        }

        /// <summary>
        /// Executes a string of JavaScript code in this frame.
        /// </summary>
        /// <param name="code">JavaScript source to execute.</param>
        /// <param name="scriptUrl">URL where the script can be found; used for error reporting.</param>
        /// <param name="startLine">Base line number used for error reporting.</param>
        internal void ExecuteJavaScript(string code, string scriptUrl, int startLine)
        {
            CefStringUtf16 nativeCode = CefString.Wrap(code);
            CefStringUtf16 nativeScriptUrl = CefString.Wrap(scriptUrl);
            try
            {
                var fn = this.ReadFunctionPointer(OffsetOfFrameField(nameof(CefFrame.ExecuteJavaScript)));
                Marshal.GetDelegateForFunctionPointer<ExecuteJavaScriptDelegate>(fn)(this.Pointer, ref nativeCode, ref nativeScriptUrl, startLine);
            }
            finally
            {
                CefString.Free(ref nativeCode);
                CefString.Free(ref nativeScriptUrl);
            }
        }

        /// <summary>
        /// Returns true if this is the main (top-level) frame.
        /// </summary>
        /// <returns>true for the main frame; false otherwise.</returns>
        internal bool IsMain()
        {
            var fn = this.ReadFunctionPointer(OffsetOfFrameField(nameof(CefFrame.IsMain)));
            return Marshal.GetDelegateForFunctionPointer<IsMainDelegate>(fn)(this.Pointer) != 0;
        }

        /// <summary>
        /// Returns the URL currently loaded in this frame.
        /// </summary>
        /// <returns>The frame URL.</returns>
        internal string GetUrl()
        {
            var fn = this.ReadFunctionPointer(OffsetOfFrameField(nameof(CefFrame.GetUrl)));
            var ptr = Marshal.GetDelegateForFunctionPointer<GetUrlDelegate>(fn)(this.Pointer);
            if (ptr == IntPtr.Zero)
            {
                return string.Empty;
            }

            var userFree = Marshal.PtrToStructure<CefString.UserFree>(ptr);
            string result = CefString.Read(new CefStringUtf16 { Str = userFree.Str, Length = userFree.Length, Dtor = IntPtr.Zero });
            // cef_string_userfree_utf16_free takes the raw native pointer
            // by value, not a struct ref (double indirection AVs).
            CefNativeMethods.CefStringUserFreeFree(ptr);
            return result;
        }

        /// <summary>
        /// Reads the embedded function pointer at the supplied byte offset.
        /// </summary>
        /// <param name="offset">Byte offset of the slot.</param>
        /// <returns>The native function pointer.</returns>
        private IntPtr ReadFunctionPointer(int offset)
        {
            return Marshal.ReadIntPtr(this.Pointer, offset);
        }

        /// <summary>
        /// Computes the byte offset of a function pointer slot within the frame vtable.
        /// </summary>
        private static int OffsetOfFrameField(string field)
        {
            return CefVTableOffset.GetOffset<CefFrame>(field);
        }
    }

    /// <summary>
    /// Computes byte offsets of vtable slots inside CEF object structs.
    /// </summary>
    internal static class CefVTableOffset
    {
        /// <summary>
        /// Returns the byte offset of the named function pointer field within T.
        /// </summary>
        /// <typeparam name="T">Struct type annotated with StructLayout(Sequential).</typeparam>
        /// <param name="field">Name of the function pointer field.</param>
        /// <returns>Byte offset of the field.</returns>
        internal static int GetOffset<T>(string field) where T : struct
        {
            return Marshal.OffsetOf<T>(field).ToInt32();
        }
    }
}