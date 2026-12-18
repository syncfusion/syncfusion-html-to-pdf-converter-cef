// <copyright file="ClientHandler.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2026 Syncfusion Inc.
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// Managed implementation of cef_client_t that aggregates the load, life span,
// render and request handlers used by the conversion engine.
// </summary>

namespace Syncfusion.HtmlConverter.Lib.Handlers
{
    using System;
    using System.Runtime.InteropServices;

    /// <summary>
    /// Implementation of <c>cef_client_t</c>. Every getter returns a native
    /// struct pointer owned by a child handler; getters for unsupported
    /// handlers return <see cref="IntPtr.Zero"/> so CEF falls back to defaults.
    /// </summary>
    internal sealed class ClientHandler : CefHandlerBase
    {
        /// <summary>Delegate for get_audio_handler.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr GetHandlerDelegate(IntPtr self);

        /// <summary>Delegate for on_process_message_received.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int OnProcessMessageReceivedDelegate(IntPtr self, IntPtr browser, IntPtr frame, int sourceProcess, IntPtr message);

        /// <summary>
        /// Load handler instance owned by this client.
        /// </summary>
        private LoadHandlerHandler loadHandler;

        /// <summary>
        /// Render handler instance owned by this client.
        /// </summary>
        private RenderHandlerHandler renderHandler;

        /// <summary>
        /// Life span handler instance owned by this client.
        /// </summary>
        private LifeSpanHandlerHandler lifeSpanHandler;

        /// <summary>
        /// Request handler instance owned by this client.
        /// </summary>
        private RequestHandlerHandler requestHandler;

        /// <summary>
        /// Initializes a new instance of the <see cref="ClientHandler"/> class.
        /// </summary>
        /// <param name="loadHandler">Load handler the client exposes.</param>
        /// <param name="renderHandler">Render handler the client exposes; may be null.</param>
        /// <param name="lifeSpanHandler">Life span handler the client exposes; may be null.</param>
        /// <param name="requestHandler">Request handler the client exposes; may be null.</param>
        public ClientHandler(
            LoadHandlerHandler loadHandler,
            RenderHandlerHandler renderHandler,
            LifeSpanHandlerHandler lifeSpanHandler,
            RequestHandlerHandler requestHandler)
            : base(Marshal.SizeOf<CefClient>())
        {
            this.loadHandler = loadHandler;
            this.renderHandler = renderHandler;
            this.lifeSpanHandler = lifeSpanHandler;
            this.requestHandler = requestHandler;
            this.WriteBase(Marshal.SizeOf<CefClient>());

            // All 19 getters plus on_process_message_received follow the base in cef_client_t.
            // Each getter is bound to a shared dispatcher that returns the requested handler pointer.
            string[] getterNames = new string[]
            {
                nameof(CefClient.GetAudioHandler),
                nameof(CefClient.GetCommandHandler),
                nameof(CefClient.GetContextMenuHandler),
                nameof(CefClient.GetDialogHandler),
                nameof(CefClient.GetDisplayHandler),
                nameof(CefClient.GetDownloadHandler),
                nameof(CefClient.GetDragHandler),
                nameof(CefClient.GetFindHandler),
                nameof(CefClient.GetFocusHandler),
                nameof(CefClient.GetFrameHandler),
                nameof(CefClient.GetPermissionHandler),
                nameof(CefClient.GetJsDialogHandler),
                nameof(CefClient.GetKeyboardHandler),
                nameof(CefClient.GetLifeSpanHandler),
                nameof(CefClient.GetLoadHandler),
                nameof(CefClient.GetPrintHandler),
                nameof(CefClient.GetRenderHandler),
                nameof(CefClient.GetRequestHandler),
            };

            for (int i = 0; i < getterNames.Length; i++)
            {
                string getter = getterNames[i];
                var dispatch = new GetHandlerDelegate((self) => this.DispatchHandler(getter));
                this.WriteFunctionPointer(Offset<CefClient>(getter), this.Root(dispatch));
            }

            this.WriteFunctionPointer(
                Offset<CefClient>(nameof(CefClient.OnProcessMessageReceived)),
                this.Root(new OnProcessMessageReceivedDelegate(this.OnProcessMessageReceived)));
        }

        /// <summary>
        /// Gets the load handler owned by this client.
        /// </summary>
        internal LoadHandlerHandler LoadHandler
        {
            get { return this.loadHandler; }
        }

        /// <summary>
        /// Gets the render handler owned by this client.
        /// </summary>
        internal RenderHandlerHandler RenderHandler
        {
            get { return this.renderHandler; }
        }

        /// <summary>
        /// Gets the life span handler owned by this client.
        /// </summary>
        internal LifeSpanHandlerHandler LifeSpanHandler
        {
            get { return this.lifeSpanHandler; }
        }

        /// <summary>
        /// Gets the request handler owned by this client.
        /// </summary>
        internal RequestHandlerHandler RequestHandler
        {
            get { return this.requestHandler; }
        }

        /// <summary>
        /// Returns the native pointer for a handler getter based on which getter is being called.
        /// </summary>
        private IntPtr DispatchHandler(string getter)
        {
            switch (getter)
            {
                case nameof(CefClient.GetLoadHandler):
                    return this.loadHandler != null ? this.loadHandler.Pointer : IntPtr.Zero;
                case nameof(CefClient.GetRenderHandler):
                    return this.renderHandler != null ? this.renderHandler.Pointer : IntPtr.Zero;
                case nameof(CefClient.GetLifeSpanHandler):
                    return this.lifeSpanHandler != null ? this.lifeSpanHandler.Pointer : IntPtr.Zero;
                case nameof(CefClient.GetRequestHandler):
                    return this.requestHandler != null ? this.requestHandler.Pointer : IntPtr.Zero;
                default:
                    return IntPtr.Zero;
            }
        }

        /// <summary>
        /// on_process_message_received: not used by this engine.
        /// </summary>
        private int OnProcessMessageReceived(IntPtr self, IntPtr browser, IntPtr frame, int sourceProcess, IntPtr message)
        {
            return 0;
        }
    }
}