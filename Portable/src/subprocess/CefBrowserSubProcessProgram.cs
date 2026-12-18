// <copyright file="CefBrowserSubProcessProgram.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2026 Syncfusion Inc.
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// CEF sub-process bootstrap. CEF spawns this executable for renderer, GPU and
// utility processes. It pins the libcef C-API surface to the wrapper's
// pinned version and hands control to cef_execute_process, which never
// returns until the sub-process exits.
// </summary>

namespace Syncfusion.CefBrowserSubProcess
{
    using System;
    using System.Runtime.InteropServices;

    /// <summary>
    /// Entry point. Nothing else may run before the API-version pin:
    /// the first successful cef_api_hash call fixes the DLL's C-API surface
    /// process-wide, and every process (browser AND sub-process) must pin the
    /// same version or the struct layouts mismatch.
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// CEF runtime the wrapper's struct layouts are pinned to.
        /// </summary>
        private const string PinnedCefVersion = "119.4.7";

        /// <summary>
        /// Expected platform hash (entry 0) for CEF 119 on Windows.
        /// </summary>
        private const string PinnedCefPlatformHash = "e094f42b7a60d2c8c9bcb3db51907a3b42f51d04";

        /// <summary>
        /// Expected universal hash (entry 1) for CEF 119.
        /// </summary>
        private const string PinnedCefUniversalHash = "ce9401699c6753553cba867b1f5c329f759d2c67";

        /// <summary>
        /// Expected commit hash (entry 2) for CEF 119.
        /// </summary>
        private const string PinnedCefCommitHash = "55e15c8dee189a4fdba69ec6b759065a3131ef2c";

        /// <summary>
        /// Main entry point of the sub-process executable.
        /// </summary>
        internal static int Main()
        {
            // 1. Verify the CEF 119 runtime hashes FIRST
            //    (see CefRuntime.EnsureApiVersionPinned). 119 uses the legacy
            //    single-int cef_api_hash(entry) signature: 0=platform,
            //    1=universal, 2=commit.
            try
            {
                string platform = ReadHash(0);
                string universal = ReadHash(1);
                string commit = ReadHash(2);

                if (!string.Equals(platform, PinnedCefPlatformHash, StringComparison.Ordinal) ||
                    !string.Equals(universal, PinnedCefUniversalHash, StringComparison.Ordinal) ||
                    !string.Equals(commit, PinnedCefCommitHash, StringComparison.Ordinal))
                {
                    Console.Error.WriteLine(
                        "Syncfusion.CefSubProcessProgram: C-API hash mismatch for CEF " + PinnedCefVersion +
                        ". Expected platform/universal/commit '" + PinnedCefPlatformHash + "' / '" +
                        PinnedCefUniversalHash + "' / '" + PinnedCefCommitHash + "' but got '" +
                        (platform ?? "<null>") + "' / '" + (universal ?? "<null>") + "' / '" +
                        (commit ?? "<null>") + "'.");
                    return CefErrorCodeBadApiVersion;
                }
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine(
                    "Syncfusion.CefSubProcessProgram: unable to load libcef.dll. " + ex.Message);
                return CefErrorCodeLoadFailure;
            }

            // 2. Run the sub-process. cef_execute_process returns >= 0 (exit code)
            //    when this process is a CEF sub-process, or -1 for the browser
            //    process. A negative code other than -1 indicates a failure.
            CefMainArgs mainArgs = new CefMainArgs { Instance = GetModuleHandleW(null) };
            return CefExecuteProcess(ref mainArgs, IntPtr.Zero, IntPtr.Zero);
        }

        /// <summary>
        /// Exit code used when the pinned CEF API version cannot be verified.
        /// </summary>
        private const int CefErrorCodeBadApiVersion = 3001;

        /// <summary>
        /// Exit code used when libcef.dll cannot be loaded.
        /// </summary>
        private const int CefErrorCodeLoadFailure = 3002;

        /// <summary>
        /// cef_main_args_t (Windows): single HINSTANCE field.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct CefMainArgs
        {
            /// <summary>Instance handle of the application (HINSTANCE).</summary>
            public IntPtr Instance;
        }

        /// <summary>
        /// The exe module handle (GetModuleHandle(NULL)) — the canonical
        /// cef_main_args_t.instance value per cef/docs/using_the_capi.md.
        /// </summary>
        [DllImport("kernel32", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandleW(string moduleName);

        /// <summary>
        /// Reads one cef_api_hash(entry) result as an ANSI string.
        /// </summary>
        private static string ReadHash(int entry)
        {
            IntPtr hashPointer = CefApiHash(entry);
            return hashPointer == IntPtr.Zero ? null : Marshal.PtrToStringAnsi(hashPointer);
        }

        /// <summary>
        /// cef_api_hash(int entry): legacy 119 signature — 0 = platform hash,
        /// 1 = universal hash, 2 = commit hash.
        /// </summary>
        [DllImport("libcef", CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_api_hash")]
        private static extern IntPtr CefApiHash(int entry);

        /// <summary>
        /// cef_execute_process: runs the sub-process until exit.
        /// </summary>
        [DllImport("libcef", CallingConvention = CallingConvention.Cdecl, EntryPoint = "cef_execute_process")]
        private static extern int CefExecuteProcess(ref CefMainArgs args, IntPtr application, IntPtr windowsSandboxInfo);
    }
}
