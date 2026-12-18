// <copyright file="CefCallbackRegistry.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2026 Syncfusion Inc.
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// Infrastructure for client-side CEF handler structs implemented in managed code.
// Each handler allocates native memory for the C struct, binds managed delegates
// as the struct's function pointers and keeps those delegates rooted for the
// lifetime of the handler.
// </summary>

namespace Syncfusion.HtmlConverter.Lib.Handlers
{
    using System;
    using System.Runtime.InteropServices;

    /// <summary>
    /// Base class for client-managed CEF handler structs.
    /// </summary>
    internal abstract class CefHandlerBase : IDisposable
    {
        /// <summary>
        /// Keeps instance delegates alive while native code holds the struct pointer.
        /// </summary>
        private readonly System.Collections.Generic.List<Delegate> rootedDelegates =
            new System.Collections.Generic.List<Delegate>();

        /// <summary>
        /// Native delegate instances for the base ref-counted functions.
        /// </summary>
        private AddRefDelegate addRefDelegate;
        private ReleaseDelegate releaseDelegate;
        private HasOneRefDelegate hasOneRefDelegate;
        private HasAtLeastOneRefDelegate hasAtLeastOneRefDelegate;

        /// <summary>
        /// Tracks the reference count controlled by CEF via add_ref/release.
        /// </summary>
        private int refCount;

        /// <summary>
        /// Pointer to the unmanaged struct.
        /// </summary>
        private IntPtr pointer;

        /// <summary>
        /// Initializes a new instance of the <see cref="CefHandlerBase"/> class.
        /// </summary>
        /// <param name="structSize">Size in bytes of the native struct.</param>
        protected CefHandlerBase(int structSize)
        {
            this.pointer = Marshal.AllocHGlobal(structSize);
            if (this.pointer == IntPtr.Zero)
            {
                throw new OutOfMemoryException("Failed to allocate client handler structure.");
            }

            NativeMethods.ZeroMemory(this.pointer, structSize);
            this.refCount = 1;
        }

        /// <summary>
        /// Delegate for add_ref(self).
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        protected delegate void AddRefDelegate(IntPtr self);

        /// <summary>
        /// Delegate for release(self).
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        protected delegate int ReleaseDelegate(IntPtr self);

        /// <summary>
        /// Delegate for has_one_ref(self).
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        protected delegate int HasOneRefDelegate(IntPtr self);

        /// <summary>
        /// Delegate for has_at_least_one_ref(self).
        /// </summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        protected delegate int HasAtLeastOneRefDelegate(IntPtr self);

        /// <summary>
        /// Gets the native struct pointer that can be passed to CEF.
        /// </summary>
        internal IntPtr Pointer
        {
            get { return this.pointer; }
        }

        /// <summary>
        /// Writes the cef_base_ref_counted_t header (size plus the four ref-count
        /// functions) at the start of the struct and roots the delegates.
        /// </summary>
        /// <param name="structSize">Total size of the struct in bytes.</param>
        protected void WriteBase(int structSize)
        {
            this.addRefDelegate = this.OnAddRef;
            this.releaseDelegate = this.OnRelease;
            this.hasOneRefDelegate = this.OnHasOneRef;
            this.hasAtLeastOneRefDelegate = this.OnHasAtLeastOneRef;
            this.Root(this.addRefDelegate);
            this.Root(this.releaseDelegate);
            this.Root(this.hasOneRefDelegate);
            this.Root(this.hasAtLeastOneRefDelegate);

            Marshal.WriteIntPtr(this.pointer, 0, (IntPtr)structSize);
            Marshal.WriteIntPtr(this.pointer, IntPtr.Size, Marshal.GetFunctionPointerForDelegate(this.addRefDelegate));
            Marshal.WriteIntPtr(this.pointer, 2 * IntPtr.Size, Marshal.GetFunctionPointerForDelegate(this.releaseDelegate));
            Marshal.WriteIntPtr(this.pointer, 3 * IntPtr.Size, Marshal.GetFunctionPointerForDelegate(this.hasOneRefDelegate));
            Marshal.WriteIntPtr(this.pointer, 4 * IntPtr.Size, Marshal.GetFunctionPointerForDelegate(this.hasAtLeastOneRefDelegate));
        }

        /// <summary>
        /// Roots a delegate so the GC cannot collect it while native code can reach it.
        /// </summary>
        /// <typeparam name="T">Delegate type.</typeparam>
        /// <param name="instance">Delegate instance.</param>
        /// <returns>The native function pointer for the delegate.</returns>
        protected IntPtr Root<T>(T instance)
        {
            Delegate d = (Delegate)(object)instance;
            this.rootedDelegates.Add(d);
            return Marshal.GetFunctionPointerForDelegate(d);
        }

        /// <summary>
        /// Writes a function pointer into the struct at the supplied byte offset.
        /// </summary>
        /// <param name="offset">Byte offset of the slot within the struct.</param>
        /// <param name="functionPointer">Native function pointer to store.</param>
        protected void WriteFunctionPointer(int offset, IntPtr functionPointer)
        {
            Marshal.WriteIntPtr(this.pointer, offset, functionPointer);
        }

        /// <summary>
        /// Computes the byte offset of a function pointer field within a struct layout type.
        /// </summary>
        /// <typeparam name="T">Managed struct describing the layout.</typeparam>
        /// <param name="field">Field name.</param>
        /// <returns>Byte offset of the field.</returns>
        protected static int Offset<T>(string field) where T : struct
        {
            return Marshal.OffsetOf<T>(field).ToInt32();
        }

        /// <summary>
        /// add_ref implementation; must not throw into native code.
        /// </summary>
        private void OnAddRef(IntPtr self)
        {
            System.Threading.Interlocked.Increment(ref this.refCount);
        }

        /// <summary>
        /// release implementation; frees the struct when the count reaches zero.
        /// </summary>
        private int OnRelease(IntPtr self)
        {
            return System.Threading.Interlocked.Decrement(ref this.refCount) == 0 ? 1 : 0;
        }

        /// <summary>
        /// has_one_ref implementation.
        /// </summary>
        private int OnHasOneRef(IntPtr self)
        {
            return System.Threading.Volatile.Read(ref this.refCount) == 1 ? 1 : 0;
        }

        /// <summary>
        /// has_at_least_one_ref implementation.
        /// </summary>
        private int OnHasAtLeastOneRef(IntPtr self)
        {
            return System.Threading.Volatile.Read(ref this.refCount) > 0 ? 1 : 0;
        }

        /// <summary>
        /// Releases the native struct memory.
        /// </summary>
        /// <param name="disposing">true when called from Dispose; false from the finalizer.</param>
        protected virtual void Dispose(bool disposing)
        {
            if (this.pointer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(this.pointer);
                this.pointer = IntPtr.Zero;
            }

            if (disposing)
            {
                this.rootedDelegates.Clear();
            }
        }

        /// <summary>
        /// Releases the native struct memory.
        /// </summary>
        public void Dispose()
        {
            this.Dispose(true);
            GC.SuppressFinalize(this);
        }
    }

    /// <summary>
    /// Small native memory helpers used by the handler infrastructure.
    /// </summary>
    internal static class NativeMethods
    {
        /// <summary>
        /// Zeroes a block of native memory.
        /// </summary>
        /// <param name="pointer">Start of the block.</param>
        /// <param name="size">Number of bytes to zero.</param>
        internal static unsafe void ZeroMemory(IntPtr pointer, int size)
        {
            byte* p = (byte*)pointer;
            for (int i = 0; i < size; i++)
            {
                p[i] = 0;
            }
        }
    }
}