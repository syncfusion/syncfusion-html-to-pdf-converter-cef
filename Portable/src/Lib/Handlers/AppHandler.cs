// <copyright file="AppHandlerHandler.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2026 Syncfusion Inc.
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// Managed implementation of cef_app_t exposing a browser-process handler whose
// on_before_child_process_launch appends engine switches (notably js-flags) to
// every child process command line.
// </summary>

namespace Syncfusion.HtmlConverter.Lib.Handlers
{
    using System;
    using System.Runtime.InteropServices;

    /// <summary>
    /// Implementation of <c>cef_app_t</c>. Returns a
    /// <see cref="BrowserProcessHandler"/> whose
    /// <c>on_before_child_process_launch</c> appends the supplied switches to
    /// each child process command line. This is required for switches Chromium
    /// does not copy from the (programmatically appended) browser command line —
    /// notably <c>--js-flags</c>, which V8 consumes in the browser but which the
    /// renderer only honors when present on its own command line.
    /// </summary>
    internal sealed class AppHandler : CefHandlerBase
    {
        /// <summary>append_switch delegate.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void AppendSwitchDelegate(IntPtr self, ref CefStringUtf16 name);

        /// <summary>append_switch_with_value delegate.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void AppendSwitchWithValueDelegate(IntPtr self, ref CefStringUtf16 name, ref CefStringUtf16 value);

        /// <summary>Delegate for on_before_command_line_processing.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnBeforeCommandLineProcessingDelegate(IntPtr self, IntPtr processType, IntPtr commandLine);

        /// <summary>Delegate for on_register_custom_schemes.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnRegisterCustomSchemesDelegate(IntPtr self, IntPtr registrar);

        /// <summary>Delegate for get_resource_bundle_handler.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr GetResourceBundleHandlerDelegate(IntPtr self);

        /// <summary>Delegate for get_browser_process_handler.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr GetBrowserProcessHandlerDelegate(IntPtr self);

        /// <summary>Delegate for get_render_process_handler.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr GetRenderProcessHandlerDelegate(IntPtr self);

        /// <summary>
        /// The browser-process handler returned to CEF; kept alive for the
        /// lifetime of this app handler.
        /// </summary>
        private readonly BrowserProcessHandler browserProcessHandler;

        /// <summary>
        /// Initializes a new instance of the <see cref="AppHandler"/> class.
        /// </summary>
        /// <param name="childSwitches">Switches appended to every child process command line.</param>
        public AppHandler(string[] childSwitches)
            : base(Marshal.SizeOf<CefApp>())
        {
            this.browserProcessHandler = new BrowserProcessHandler(childSwitches);
            this.appSwitches = childSwitches ?? new string[0];
            this.WriteBase(Marshal.SizeOf<CefApp>());

            this.WriteFunctionPointer(
                Offset<CefApp>(nameof(CefApp.OnBeforeCommandLineProcessing)),
                this.Root(new OnBeforeCommandLineProcessingDelegate(this.OnBeforeCommandLineProcessing)));
            this.WriteFunctionPointer(
                Offset<CefApp>(nameof(CefApp.GetBrowserProcessHandler)),
                this.Root(new GetBrowserProcessHandlerDelegate(this.OnGetBrowserProcessHandler)));
        }

        /// <summary>
        /// Switches applied to the browser process command line. In the 119
        /// C API the global cef_command_line_t is read-only and NULL until
        /// after cef_initialize, so appending switches there pre-init silently
        /// does nothing (verified: cef_command_line_get_global() == NULL in a
        /// fresh process). on_before_command_line_processing is the sanctioned
        /// pre-processing mutation point for the browser process.
        /// </summary>
        private readonly string[] appSwitches;

        /// <summary>
        /// on_before_command_line_processing: appends the engine switches to
        /// the browser process command line before Chromium processes it.
        /// This is where --proxy-server, --disable-gpu and friends actually
        /// take effect in the browser process; OnBeforeResourceLoad-era
        /// global-commandline appends never worked on 119. js-flags is
        /// renderer-only (see BrowserProcessHandler) and is excluded here.
        /// </summary>
        private void OnBeforeCommandLineProcessing(IntPtr self, IntPtr processType, IntPtr commandLine)
        {
            if (commandLine == IntPtr.Zero)
            {
                return;
            }

            // Only handle the browser process (process_type == NULL/empty).
            // Child processes receive the switches via
            // on_before_child_process_launch instead.
            if (processType != IntPtr.Zero)
            {
                var typeUserFree = Marshal.PtrToStructure<CefString.UserFree>(processType);
                string typeText = CefString.Read(
                    new CefStringUtf16 { Str = typeUserFree.Str, Length = typeUserFree.Length, Dtor = IntPtr.Zero });
                if (!string.IsNullOrEmpty(typeText))
                {
                    return;
                }
            }

            IntPtr appendSwitch = Marshal.ReadIntPtr(commandLine, Offset<CefCommandLine>(nameof(CefCommandLine.AppendSwitch)));
            IntPtr appendSwitchWithValue = Marshal.ReadIntPtr(commandLine, Offset<CefCommandLine>(nameof(CefCommandLine.AppendSwitchWithValue)));

            AppendSwitches(commandLine, appendSwitch, appendSwitchWithValue, includeJsFlags: false);
        }

        /// <summary>
        /// Appends the configured switches to a cef_command_line_t.
        /// </summary>
        private void AppendSwitches(IntPtr commandLine, IntPtr appendSwitch, IntPtr appendSwitchWithValue, bool includeJsFlags)
        {
            foreach (string entry in this.appSwitches)
            {
                if (string.IsNullOrWhiteSpace(entry))
                {
                    continue;
                }

                if (!includeJsFlags && entry.Trim().StartsWith("js-flags=", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string trimmed = entry.Trim();
                int separator = trimmed.IndexOf('=');
                string name = separator > 0 ? trimmed.Substring(0, separator) : trimmed;
                string value = separator > 0 ? trimmed.Substring(separator + 1) : null;

                CefStringUtf16 nameString = CefString.Wrap(name);
                try
                {
                    if (value == null)
                    {
                        var append = Marshal.GetDelegateForFunctionPointer<AppendSwitchDelegate>(appendSwitch);
                        append(commandLine, ref nameString);
                    }
                    else
                    {
                        CefStringUtf16 valueString = CefString.Wrap(value);
                        try
                        {
                            var append = Marshal.GetDelegateForFunctionPointer<AppendSwitchWithValueDelegate>(appendSwitchWithValue);
                            append(commandLine, ref nameString, ref valueString);
                        }
                        finally
                        {
                            CefString.Free(ref valueString);
                        }
                    }
                }
                finally
                {
                    CefString.Free(ref nameString);
                }
            }
        }

        /// <summary>
        /// get_browser_process_handler: supply the child-launch handler.
        /// </summary>
        private IntPtr OnGetBrowserProcessHandler(IntPtr self)
        {
            return this.browserProcessHandler.Pointer;
        }

        /// <summary>
        /// Implementation of <c>cef_browser_process_handler_t</c> appending the
        /// configured switches to each child process command line.
        /// </summary>
        internal sealed class BrowserProcessHandler : CefHandlerBase
        {
            /// <summary>Delegate for on_register_custom_preferences.</summary>
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
            private delegate void OnRegisterCustomPreferencesDelegate(IntPtr self, int type, IntPtr registrar);

            /// <summary>Delegate for on_context_initialized.</summary>
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
            private delegate void OnContextInitializedDelegate(IntPtr self);

            /// <summary>Delegate for on_before_child_process_launch.</summary>
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
            private delegate void OnBeforeChildProcessLaunchDelegate(IntPtr self, IntPtr commandLine);

            /// <summary>Delegate for on_schedule_message_pump_work.</summary>
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
            private delegate void OnScheduleMessagePumpWorkDelegate(IntPtr self, long delayMs);

            /// <summary>Delegate for get_default_client.</summary>
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
            private delegate IntPtr GetDefaultClientDelegate(IntPtr self);

            /// <summary>
            /// Switches appended to child command lines. Prefixed "--" per
            /// Chromium switch grammar; entries may carry "=value".
            /// </summary>
            private readonly string[] childSwitches;

            /// <summary>
            /// Initializes a new instance of the <see cref="BrowserProcessHandler"/> class.
            /// </summary>
            /// <param name="childSwitches">Switches appended to child command lines.</param>
            public BrowserProcessHandler(string[] childSwitches)
                : base(Marshal.SizeOf<CefBrowserProcessHandler>())
            {
                this.childSwitches = childSwitches ?? new string[0];
                this.WriteBase(Marshal.SizeOf<CefBrowserProcessHandler>());

                this.WriteFunctionPointer(
                    Offset<CefBrowserProcessHandler>(nameof(CefBrowserProcessHandler.OnBeforeChildProcessLaunch)),
                    this.Root(new OnBeforeChildProcessLaunchDelegate(this.OnBeforeChildProcessLaunch)));
            }

            /// <summary>
            /// Delegate for get_switch_value (returns cef_string_userfree_t the
            /// caller must free via cef_string_userfree_utf16_free).
            /// </summary>
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
            private delegate IntPtr GetSwitchValueDelegate(IntPtr self, ref CefStringUtf16 name);

            /// <summary>
            /// on_before_child_process_launch: append the engine switches to the
            /// child's command line. Renderer-only switches (js-flags) are added
            /// only to --type=renderer children: propagating js-flags=--jitless
            /// to the GPU process disables V8 JIT there and breaks OSR frame
            /// production (on_paint never fires, screenshots starve).
            /// </summary>
            private void OnBeforeChildProcessLaunch(IntPtr self, IntPtr commandLine)
            {
                if (this.childSwitches.Length == 0 || commandLine == IntPtr.Zero)
                {
                    return;
                }

                // cef_command_line_t table applies via typed offsets for safety.
                IntPtr appendSwitch = Marshal.ReadIntPtr(commandLine, Offset<CefCommandLine>(nameof(CefCommandLine.AppendSwitch)));
                IntPtr appendSwitchWithValue = Marshal.ReadIntPtr(commandLine, Offset<CefCommandLine>(nameof(CefCommandLine.AppendSwitchWithValue)));

                // Renderer-only switches (js-flags) must NOT reach the GPU process.
                bool isRenderer = false;
                if (Array.Exists(this.childSwitches, s => s != null && s.Trim().StartsWith("js-flags=", StringComparison.OrdinalIgnoreCase)))
                {
                    IntPtr getSwitchValue = Marshal.ReadIntPtr(commandLine, Offset<CefCommandLine>(nameof(CefCommandLine.GetSwitchValue)));
                    CefStringUtf16 typeString = CefString.Wrap("type");
                    try
                    {
                        var getValue = Marshal.GetDelegateForFunctionPointer<GetSwitchValueDelegate>(getSwitchValue);
                        IntPtr typePtr = getValue(commandLine, ref typeString);
                        if (typePtr != IntPtr.Zero)
                        {
                            var typeValue = Marshal.PtrToStructure<CefString.UserFree>(typePtr);
                            try
                            {
                                string typeText = CefString.Read(
                                    new CefStringUtf16 { Str = typeValue.Str, Length = typeValue.Length, Dtor = IntPtr.Zero });
                                isRenderer = string.Equals(typeText, "renderer", StringComparison.OrdinalIgnoreCase);
                            }
                            finally
                            {
                                // cef_string_userfree_utf16_free takes the raw
                                // native pointer by value, not a struct ref.
                                CefNativeMethods.CefStringUserFreeFree(typePtr);
                            }
                        }
                    }
                    finally
                    {
                        CefString.Free(ref typeString);
                    }
                }

                foreach (string entry in this.childSwitches)
                {
                    if (string.IsNullOrWhiteSpace(entry))
                    {
                        continue;
                    }

                    // js-flags is renderer-only (see comment above).
                    if (entry.Trim().StartsWith("js-flags=", StringComparison.OrdinalIgnoreCase) && !isRenderer)
                    {
                        continue;
                    }

                    string trimmed = entry.Trim();
                    int separator = trimmed.IndexOf('=');
                    string name = separator > 0 ? trimmed.Substring(0, separator) : trimmed;
                    string value = separator > 0 ? trimmed.Substring(separator + 1) : null;

                    CefStringUtf16 nameString = CefString.Wrap(name);
                    try
                    {
                        if (value == null)
                        {
                            var append = Marshal.GetDelegateForFunctionPointer<AppendSwitchDelegate>(appendSwitch);
                            append(commandLine, ref nameString);
                        }
                        else
                        {
                            CefStringUtf16 valueString = CefString.Wrap(value);
                            try
                            {
                                var append = Marshal.GetDelegateForFunctionPointer<AppendSwitchWithValueDelegate>(appendSwitchWithValue);
                                append(commandLine, ref nameString, ref valueString);
                            }
                            finally
                            {
                                CefString.Free(ref valueString);
                            }
                        }
                    }
                    finally
                    {
                        CefString.Free(ref nameString);
                    }
                }
            }

            /// <summary>append_switch/append_switch_with_value delegates are
            /// declared on the containing AppHandler class.</summary>
        }
    }
}
