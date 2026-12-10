// <copyright file="CefRuntime.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2026 Syncfusion Inc.
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// Manages the CEF runtime lifecycle for the conversion engine: sub-process boot,
// initialization with settings, external message pumping and shutdown.
// </summary>

namespace Syncfusion.HtmlConverter.Lib
{
    using System;
    using System.IO;
    using System.Runtime.InteropServices;
    using System.Threading;

    /// <summary>
    /// Manages the libcef runtime. CEF must be initialized on the main
    /// application thread and shut down before the process exits. The engine uses
    /// <c>cef_do_message_loop_work</c> based external pumping (no background
    /// thread), matching the single-threaded conversion flow of the wrapper.
    /// </summary>
    internal static class CefRuntime
    {
        /// <summary>
        /// Name of the sub-process executable shipped next to the application.
        /// </summary>
        internal const string SubProcessExecutableName = "Syncfusion.CefBrowserSubProcess";

        /// <summary>
        /// CEF runtime this wrapper's struct layouts are pinned to: CEF 119.4.7
        /// (Chromium 119.0.6045.199 — the same runtime CefSharp 119.4.30 shipped,
        /// the last version known to work in Azure App Service).
        /// </summary>
        internal const string PinnedCefVersion = "119.4.7";

        /// <summary>
        /// Expected platform hash (entry 0) for CEF 119 on Windows, from
        /// cef_api_hash.h of the 119 distribution.
        /// </summary>
        internal const string PinnedCefPlatformHash = "e094f42b7a60d2c8c9bcb3db51907a3b42f51d04";

        /// <summary>
        /// Expected universal hash (entry 1) for CEF 119, from cef_api_hash.h.
        /// </summary>
        internal const string PinnedCefUniversalHash = "ce9401699c6753553cba867b1f5c329f759d2c67";

        /// <summary>
        /// Expected commit hash (entry 2) for CEF 119, from cef_version.h.
        /// </summary>
        internal const string PinnedCefCommitHash = "55e15c8dee189a4fdba69ec6b759065a3131ef2c";

        /// <summary>
        /// Tracks whether cef_initialize succeeded for this process.
        /// </summary>
        private static bool initialized;

        /// <summary>
        /// App handler passed to cef_initialize; kept referenced so the GC
        /// cannot collect the native struct (and its rooted delegates) while
        /// CEF still calls into it (on_before_child_process_launch etc.).
        /// </summary>
        private static Handlers.AppHandler app;

        /// <summary>
        /// Hosts running inside a locked-down worker process (Azure App
        /// Service Windows / in-process IIS) can opt into a CEF-owned UI
        /// thread (CefSharp-style MultiThreadedMessageLoop) by setting the
        /// SYNCEF_MULTI_THREADED_MESSAGE_LOOP environment variable to "1".
        /// The default (external pump on the calling thread) is what the
        /// local smoke-test matrix (24 cases) validated.
        /// </summary>
        internal static bool UseMultiThreadedMessageLoop =>
            string.Equals(
                Environment.GetEnvironmentVariable("SYNCEF_MULTI_THREADED_MESSAGE_LOOP"),
                "1",
                StringComparison.OrdinalIgnoreCase);

        /// <summary>
        /// Tracks whether the C-API hash was verified (pins the DLL surface) for this process.
        /// </summary>
        private static int apiPinned; // 0 = not attempted, 1 = verified, -1 = failed

        /// <summary>
        /// Lock guarding initialization and shutdown.
        /// </summary>
        private static readonly object SyncRoot = new object();

        /// <summary>
        /// Gets a value indicating whether CEF has been initialized in this process.
        /// </summary>
        internal static bool IsInitialized
        {
            get { return Volatile.Read(ref initialized); }
        }

        /// <summary>
        /// Runs the sub-process bootstrap. Must be called at the earliest point of
        /// the executable entry point. Returns the sub-process exit code when the
        /// current process is a CEF sub-process, or -1 when it is the browser
        /// process.
        /// </summary>
        /// <returns>Sub-process exit code; negative when this is the browser process.</returns>
        internal static int ExecuteSubProcess()
        {
            EnsureApiVersionPinned();

            CefMainArgs mainArgs = new CefMainArgs { Instance = GetApplicationInstance() };
            return CefNativeMethods.CefExecuteProcess(ref mainArgs, IntPtr.Zero, IntPtr.Zero);
        }

        /// <summary>
        /// Initializes CEF with the supplied settings. Safe to call multiple times;
        /// subsequent calls are no-ops when initialization already succeeded.
        /// </summary>
        /// <param name="browserSubprocessPath">Full path of the sub-process executable; may be empty to probe defaults.</param>
        /// <param name="cachePath">Cache directory; empty keeps everything in memory.</param>
        /// <param name="commandLineArguments">Extra command-line switches applied before initialization.</param>
        /// <param name="userAgent">User-Agent header value; empty uses the default.</param>
        /// <param name="acceptLanguageList">Accept-Language list; empty uses the default.</param>
        /// <param name="enableLogging">true to enable debug logging to logFile.</param>
        /// <param name="logFile">Log file path; empty writes next to the executable.</param>
        /// <returns>true when initialization succeeded; false otherwise.</returns>
        internal static bool Initialize(
            string browserSubprocessPath,
            string cachePath,
            string[] commandLineArguments,
            string userAgent,
            string acceptLanguageList,
            bool enableLogging,
            string logFile)
        {
            lock (SyncRoot)
            {
                if (initialized)
                {
                    return true;
                }

                EnsureApiVersionPinned();

                ApplyCommandLineArguments(commandLineArguments);

                CefSettings settings = new CefSettings();
                settings.Size = (UIntPtr)Marshal.SizeOf<CefSettings>();
                settings.NoSandbox = 1;
                settings.WindowlessRenderingEnabled = 1;
                settings.MultiThreadedMessageLoop = UseMultiThreadedMessageLoop ? 1 : 0;
                settings.ExternalMessagePump = 0;
                settings.CommandLineArgsDisabled = 0;

                // Severity honors SYNCEF_LOG_SEVERITY when logging is enabled
                // (0 = INFO ... 4 = ERROR); defaults to ERROR-only to keep the
                // log focused on crashes.
                int defaultSeverity = enableLogging ? 4 /* LOGSEVERITY_ERROR */ : 99 /* LOGSEVERITY_DISABLE */;
                settings.LogSeverity = defaultSeverity;
                string severityOverride = Environment.GetEnvironmentVariable("SYNCEF_LOG_SEVERITY");
                if (enableLogging && !string.IsNullOrEmpty(severityOverride) && int.TryParse(severityOverride, out int parsedSeverity))
                {
                    settings.LogSeverity = parsedSeverity;
                }

                if (!string.IsNullOrEmpty(browserSubprocessPath))
                {
                    settings.BrowserSubprocessPath = CefString.Wrap(browserSubprocessPath);
                }

                if (!string.IsNullOrEmpty(cachePath))
                {
                    settings.CachePath = CefString.Wrap(cachePath);
                }

                if (!string.IsNullOrEmpty(userAgent))
                {
                    settings.UserAgent = CefString.Wrap(userAgent);
                }

                if (!string.IsNullOrEmpty(acceptLanguageList))
                {
                    settings.AcceptLanguageList = CefString.Wrap(acceptLanguageList);
                }

                if (!string.IsNullOrEmpty(logFile))
                {
                    settings.LogFile = CefString.Wrap(logFile);
                }

                // Keep the app handler alive for the whole CEF lifetime: it
                // appends engine switches (notably js-flags) to every child
                // process command line via on_before_child_process_launch.
                app = new Handlers.AppHandler(commandLineArguments);

                CefMainArgs mainArgs = new CefMainArgs { Instance = GetApplicationInstance() };

                try
                {
                    int result = CefNativeMethods.CefInitialize(ref mainArgs, ref settings, app.Pointer, IntPtr.Zero);
                    initialized = result != 0;
                    return initialized;
                }
                finally
                {
                    FreeSettingsStrings(ref settings);
                }
            }
        }

        /// <summary>
        /// Shuts CEF down. Must be called on the same thread that initialized CEF.
        /// </summary>
        internal static void Shutdown()
        {
            lock (SyncRoot)
            {
                if (!initialized)
                {
                    return;
                }

                CefNativeMethods.CefShutdown();
                initialized = false;
            }
        }

        /// <summary>
        /// Detects the path of the CEF sub-process executable shipped with the application.
        /// </summary>
        /// <returns>Full path of the sub-process executable, or null when not found.</returns>
        internal static string FindSubProcessExecutable()
        {
            string baseDirectory = AppContext.BaseDirectory;
            string candidate = Path.Combine(baseDirectory, SubProcessExecutableName + ".exe");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            // Follow the runtimes layout used by the package (runtimes/win-x64/native).
            string runtimes = Path.Combine(baseDirectory, "runtimes", "win-x64", "native", SubProcessExecutableName + ".exe");
            if (File.Exists(runtimes))
            {
                return runtimes;
            }

            return null;
        }

        /// <summary>
        /// Performs a single message-loop iteration. Called by the engine while
        /// waiting for asynchronous CEF work. Under
        /// SYNCEF_MULTI_THREADED_MESSAGE_LOOP=1 the UI thread runs the real
        /// message loop internally, so cef_do_message_loop_work must NOT be
        /// called from other threads — turn the pump into a small wait.
        /// </summary>
        internal static void PumpMessageLoop()
        {
            if (UseMultiThreadedMessageLoop)
            {
                Thread.Sleep(10);
                return;
            }

            CefNativeMethods.CefDoMessageLoopWork();
        }

        /// <summary>
        /// Verifies the loaded libcef.dll is the pinned CEF 119 runtime by
        /// checking <c>cef_api_hash(entry)</c> for the platform (0), universal
        /// (1) and commit (2) entries against the 119 header constants. 119 has
        /// no API-version pinning machinery (that landed much later, ~132+); the
        /// legacy single-int signature is used. Idempotent: succeed-once
        /// process-wide.
        /// </summary>
        private static void EnsureApiVersionPinned()
        {
            if (Volatile.Read(ref apiPinned) == 1)
            {
                return;
            }

            lock (SyncRoot)
            {
                if (apiPinned == 1)
                {
                    return;
                }

                if (apiPinned == -1)
                {
                    // A previous verification failed; do not retry.
                    throw new InvalidOperationException(BuildApiHashErrorMessage(null));
                }

                string platform = null;
                try
                {
                    platform = CefApiHashEntry(0);
                    string universal = CefApiHashEntry(1);
                    string commit = CefApiHashEntry(2);

                    if (!string.Equals(platform, PinnedCefPlatformHash, StringComparison.Ordinal) ||
                        !string.Equals(universal, PinnedCefUniversalHash, StringComparison.Ordinal) ||
                        !string.Equals(commit, PinnedCefCommitHash, StringComparison.Ordinal))
                    {
                        apiPinned = -1;
                        throw new InvalidOperationException(BuildApiHashMismatchMessage(platform, universal, commit));
                    }
                }
                catch (InvalidOperationException)
                {
                    apiPinned = -1;
                    throw;
                }
                catch (Exception ex)
                {
                    apiPinned = -1;
                    throw new InvalidOperationException(BuildApiHashErrorMessage(ex.Message), ex);
                }

                apiPinned = 1;
            }
        }

        /// <summary>
        /// Reads one cef_api_hash(entry) result as an ANSI string.
        /// </summary>
        private static string CefApiHashEntry(int entry)
        {
            IntPtr hashPointer = CefNativeMethods.CefApiHash(entry);
            return hashPointer == IntPtr.Zero ? null : Marshal.PtrToStringAnsi(hashPointer);
        }

        /// <summary>
        /// Builds the failure message used when the pinned API hash cannot be verified.
        /// </summary>
        private static string BuildApiHashErrorMessage(string details)
        {
            string suffix = string.IsNullOrEmpty(details) ? string.Empty : " Details: " + details;
            return "Unable to verify the libcef C-API hash for CEF " + PinnedCefVersion +
                ". Ensure a compatible libcef.dll is present next to the application or under 'runtimes/win-x64/native'." + suffix;
        }

        /// <summary>
        /// Builds the failure message used when the binary exposes different hashes than the pinned 119 runtime.
        /// </summary>
        private static string BuildApiHashMismatchMessage(string platform, string universal, string commit)
        {
            return "The loaded libcef.dll is not the pinned CEF " + PinnedCefVersion +
                " runtime. Expected platform/universal/commit hashes '" +
                PinnedCefPlatformHash + "' / '" + PinnedCefUniversalHash + "' / '" + PinnedCefCommitHash +
                "' but got '" + (platform ?? "<null>") + "' / '" + (universal ?? "<null>") + "' / '" +
                (commit ?? "<null>") + "'. The binary and this wrapper's struct layouts are incompatible; " +
                "use the matching libcef runtime (CEF 119.4.7 / Chromium 119.0.6045.199).";
        }

        /// <summary>
        /// Applies the supplied command-line switches on the global command line
        /// object before initialization. NOTE: on the 119 C API the global
        /// cef_command_line_t is read-only and NULL until cef_initialize has
        /// run, so this path silently no-ops there — the switches actually
        /// reach the browser process via AppHandler.on_before_command_line_
        /// processing (see Handlers/AppHandler.cs). Retained for runtimes where
        /// the global object is available pre-init.
        /// </summary>
        private static void ApplyCommandLineArguments(string[] commandLineArguments)
        {
            if (commandLineArguments == null || commandLineArguments.Length == 0)
            {
                return;
            }

            IntPtr commandLine = CefNativeMethods.CefCommandLineGetGlobal();
            if (commandLine == IntPtr.Zero)
            {
                return;
            }

            var appendSwitchPointer = Marshal.ReadIntPtr(commandLine, OffsetOfCommandLine(nameof(CefCommandLine.AppendSwitch)));
            var appendSwitchWithValuePointer = Marshal.ReadIntPtr(commandLine, OffsetOfCommandLine(nameof(CefCommandLine.AppendSwitchWithValue)));

            foreach (string argument in commandLineArguments)
            {
                if (string.IsNullOrWhiteSpace(argument))
                {
                    continue;
                }

                string trimmed = argument.Trim();
                int separator = trimmed.IndexOf('=');
                string name = separator > 0 ? trimmed.Substring(0, separator) : trimmed;
                string value = separator > 0 ? trimmed.Substring(separator + 1) : null;

                CefStringUtf16 nameString = CefString.Wrap(name);
                try
                {
                    if (value == null)
                    {
                        var appendSwitch = Marshal.GetDelegateForFunctionPointer<AppendSwitchDelegate>(appendSwitchPointer);
                        appendSwitch(commandLine, ref nameString);
                    }
                    else
                    {
                        CefStringUtf16 valueString = CefString.Wrap(value);
                        try
                        {
                            var appendSwitchWithValue = Marshal.GetDelegateForFunctionPointer<AppendSwitchWithValueDelegate>(appendSwitchWithValuePointer);
                            appendSwitchWithValue(commandLine, ref nameString, ref valueString);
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
        /// Delegate for cef_command_line_t::append_switch.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void AppendSwitchDelegate(IntPtr self, ref CefStringUtf16 name);

        /// <summary>
        /// Delegate for cef_command_line_t::append_switch_with_value.
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void AppendSwitchWithValueDelegate(IntPtr self, ref CefStringUtf16 name, ref CefStringUtf16 value);

        /// <summary>
        /// Computes the byte offset of a function pointer slot within the command line vtable.
        /// </summary>
        private static int OffsetOfCommandLine(string field)
        {
            return Marshal.OffsetOf<CefCommandLine>(field).ToInt32();
        }

        /// <summary>
        /// Gets the HINSTANCE cef_main_args_t expects on Windows: the module
        /// handle of the executable (GetModuleHandle(NULL)), per the canonical
        /// C-API pattern in cef/docs/using_the_capi.md. Using a DLL's hinstance
        /// instead makes Chromium resolve resources/command line against the
        /// wrong module and crash during cef_initialize/cef_execute_process.
        /// </summary>
        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandleW(string moduleName);

        /// <summary>
        /// Returns the executable's module instance for cef_main_args_t.
        /// </summary>
        private static IntPtr GetApplicationInstance()
        {
            IntPtr instance = GetModuleHandleW(null);
            if (instance == IntPtr.Zero)
            {
                // Fall back to the managed entry assembly's hinstance.
                instance = Marshal.GetHINSTANCE(typeof(CefRuntime).Module);
            }

            return instance;
        }

        /// <summary>
        /// Frees all native strings inside a settings struct.
        /// </summary>
        private static void FreeSettingsStrings(ref CefSettings settings)
        {
            CefString.Free(ref settings.BrowserSubprocessPath);
            CefString.Free(ref settings.FrameworkDirPath);
            CefString.Free(ref settings.MainBundlePath);
            CefString.Free(ref settings.CachePath);
            CefString.Free(ref settings.RootCachePath);
            CefString.Free(ref settings.UserAgent);
            CefString.Free(ref settings.UserAgentProduct);
            CefString.Free(ref settings.Locale);
            CefString.Free(ref settings.LogFile);
            CefString.Free(ref settings.JavascriptFlags);
            CefString.Free(ref settings.ResourcesDirPath);
            CefString.Free(ref settings.LocalesDirPath);
            CefString.Free(ref settings.AcceptLanguageList);
            CefString.Free(ref settings.CookieableSchemesList);
            CefString.Free(ref settings.ChromePolicyId);
        }
    }
}