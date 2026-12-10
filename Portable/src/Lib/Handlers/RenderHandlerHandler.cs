// <copyright file="RenderHandlerHandler.cs" company="Syncfusion Inc">
// Copyright (c) 2014 - 2026 Syncfusion Inc.
// // <autoexclude> // </autoexclude>
// </copyright>
// <summary>
// Managed implementation of cef_render_handler_t supplying the off-screen view
// rectangle and capturing OnPaint buffers for image conversion.
// </summary>

namespace Syncfusion.HtmlConverter.Lib.Handlers
{
    using System;
    using System.Runtime.InteropServices;

    /// <summary>
    /// Implementation of <c>cef_render_handler_t</c> for windowless browsers. It
    /// provides the viewport size via <c>get_view_rect</c> and stores the latest
    /// BGRA frame delivered by <c>on_paint</c>.
    /// </summary>
    internal sealed class RenderHandlerHandler : CefHandlerBase
    {
        /// <summary>Delegate for get_accessibility_handler.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate IntPtr GetAccessibilityHandlerDelegate(IntPtr self, IntPtr browser);

        /// <summary>Delegate for get_root_screen_rect.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int GetRootScreenRectDelegate(IntPtr self, IntPtr browser, IntPtr rect);

        /// <summary>Delegate for get_view_rect.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void GetViewRectDelegate(IntPtr self, IntPtr browser, IntPtr rect);

        /// <summary>Delegate for get_screen_point.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int GetScreenPointDelegate(IntPtr self, IntPtr browser, int viewX, int viewY, IntPtr screenX, IntPtr screenY);

        /// <summary>Delegate for get_screen_info.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int GetScreenInfoDelegate(IntPtr self, IntPtr browser, IntPtr screenInfo);

        /// <summary>Delegate for on_popup_show.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnPopupShowDelegate(IntPtr self, IntPtr browser, int show);

        /// <summary>Delegate for on_popup_size.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnPopupSizeDelegate(IntPtr self, IntPtr browser, IntPtr rect);

        /// <summary>Delegate for on_paint.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnPaintDelegate(IntPtr self, IntPtr browser, int type, UIntPtr dirtyRectsCount, IntPtr dirtyRects, IntPtr buffer, int width, int height);

        /// <summary>Delegate for on_accelerated_paint.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnAcceleratedPaintDelegate(IntPtr self, IntPtr browser, int type, UIntPtr dirtyRectsCount, IntPtr dirtyRects, IntPtr info);

        /// <summary>Delegate for get_touch_handle_size.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void GetTouchHandleSizeDelegate(IntPtr self, IntPtr browser, int orientation, IntPtr size);

        /// <summary>Delegate for on_touch_handle_state_changed.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnTouchHandleStateChangedDelegate(IntPtr self, IntPtr browser, IntPtr state);

        /// <summary>Delegate for start_dragging.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int StartDraggingDelegate(IntPtr self, IntPtr browser, IntPtr dragData, int allowedOps, int x, int y);

        /// <summary>Delegate for update_drag_cursor.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void UpdateDragCursorDelegate(IntPtr self, IntPtr browser, int operation);

        /// <summary>Delegate for on_scroll_offset_changed.</summary>
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate void OnScrollOffsetChangedDelegate(IntPtr self, IntPtr browser, double x, double y);

        /// <summary>
        /// Width of the off-screen view in DIP units.
        /// </summary>
        private int viewWidth;

        /// <summary>
        /// Height of the off-screen view in DIP units.
        /// </summary>
        private int viewHeight;

        /// <summary>
        /// Latest frame width in pixels reported by on_paint.
        /// </summary>
        private volatile int frameWidth;

        /// <summary>
        /// Latest frame height in pixels reported by on_paint.
        /// </summary>
        private volatile int frameHeight;

        /// <summary>
        /// Latest BGRA frame buffer copied out of on_paint; null until the first frame.
        /// </summary>
        private volatile byte[] frameBuffer;

        /// <summary>
        /// Value indicating whether on_paint should copy frames. Frame capture is
        /// armed ONLY for image conversions that consume <see cref="FrameBuffer"/>;
        /// PDF conversions never read the buffer, so skipping the per-frame copy
        /// (a width×height×4 allocation at up to the windowless frame rate) avoids
        /// GC churn during multi-second loads of heavy pages with no functional
        /// change. Compositor frame production is not affected: on_paint is still
        /// invoked (and get_view_rect still supplies the viewport), the copy is
        /// simply dropped.
        /// </summary>
        private volatile bool captureFrames;

        /// <summary>
        /// Signals that a new frame arrived.
        /// </summary>
        private System.Threading.AutoResetEvent frameArrived;

        /// <summary>
        /// Initializes a new instance of the <see cref="RenderHandlerHandler"/> class.
        /// </summary>
        /// <param name="viewWidth">Initial viewport width in DIP units.</param>
        /// <param name="viewHeight">Initial viewport height in DIP units.</param>
        public RenderHandlerHandler(int viewWidth, int viewHeight)
            : base(Marshal.SizeOf<CefRenderHandler>())
        {
            this.viewWidth = viewWidth;
            this.viewHeight = viewHeight;
            this.frameArrived = new System.Threading.AutoResetEvent(false);
            this.WriteBase(Marshal.SizeOf<CefRenderHandler>());

            // get_accessibility_handler returns NULL to use defaults.
            this.WriteFunctionPointer(
                Offset<CefRenderHandler>(nameof(CefRenderHandler.GetAccessibilityHandler)),
                this.Root(new GetAccessibilityHandlerDelegate(this.OnGetAccessibilityHandler)));
            this.WriteFunctionPointer(
                Offset<CefRenderHandler>(nameof(CefRenderHandler.GetRootScreenRect)),
                this.Root(new GetRootScreenRectDelegate(this.OnGetRootScreenRect)));
            this.WriteFunctionPointer(
                Offset<CefRenderHandler>(nameof(CefRenderHandler.GetViewRect)),
                this.Root(new GetViewRectDelegate(this.OnGetViewRect)));
            this.WriteFunctionPointer(
                Offset<CefRenderHandler>(nameof(CefRenderHandler.GetScreenPoint)),
                this.Root(new GetScreenPointDelegate(this.OnGetScreenPoint)));
            this.WriteFunctionPointer(
                Offset<CefRenderHandler>(nameof(CefRenderHandler.GetScreenInfo)),
                this.Root(new GetScreenInfoDelegate(this.OnGetScreenInfo)));
            this.WriteFunctionPointer(
                Offset<CefRenderHandler>(nameof(CefRenderHandler.OnPopupShow)),
                this.Root(new OnPopupShowDelegate(this.OnPopupShow)));
            this.WriteFunctionPointer(
                Offset<CefRenderHandler>(nameof(CefRenderHandler.OnPopupSize)),
                this.Root(new OnPopupSizeDelegate(this.OnPopupSize)));
            this.WriteFunctionPointer(
                Offset<CefRenderHandler>(nameof(CefRenderHandler.OnPaint)),
                this.Root(new OnPaintDelegate(this.OnPaint)));
            this.WriteFunctionPointer(
                Offset<CefRenderHandler>(nameof(CefRenderHandler.OnAcceleratedPaint)),
                this.Root(new OnAcceleratedPaintDelegate(this.OnAcceleratedPaint)));
            this.WriteFunctionPointer(
                Offset<CefRenderHandler>(nameof(CefRenderHandler.GetTouchHandleSize)),
                this.Root(new GetTouchHandleSizeDelegate(this.OnGetTouchHandleSize)));
            this.WriteFunctionPointer(
                Offset<CefRenderHandler>(nameof(CefRenderHandler.OnTouchHandleStateChanged)),
                this.Root(new OnTouchHandleStateChangedDelegate(this.OnTouchHandleStateChanged)));
            this.WriteFunctionPointer(
                Offset<CefRenderHandler>(nameof(CefRenderHandler.StartDragging)),
                this.Root(new StartDraggingDelegate(this.OnStartDragging)));
            this.WriteFunctionPointer(
                Offset<CefRenderHandler>(nameof(CefRenderHandler.UpdateDragCursor)),
                this.Root(new UpdateDragCursorDelegate(this.OnUpdateDragCursor)));
            this.WriteFunctionPointer(
                Offset<CefRenderHandler>(nameof(CefRenderHandler.OnScrollOffsetChanged)),
                this.Root(new OnScrollOffsetChangedDelegate(this.OnScrollOffsetChanged)));
        }

        /// <summary>
        /// Gets or sets the viewport width in DIP units.
        /// </summary>
        internal int ViewWidth
        {
            get { return this.viewWidth; }
            set { this.viewWidth = value; }
        }

        /// <summary>
        /// Gets or sets the viewport height in DIP units.
        /// </summary>
        internal int ViewHeight
        {
            get { return this.viewHeight; }
            set { this.viewHeight = value; }
        }

        /// <summary>
        /// Gets the latest captured frame buffer, if any.
        /// </summary>
        internal byte[] FrameBuffer
        {
            get { return this.frameBuffer; }
        }

        /// <summary>
        /// Gets the width in pixels of the latest captured frame.
        /// </summary>
        internal int FrameWidth
        {
            get { return this.frameWidth; }
        }

        /// <summary>
        /// Gets the height in pixels of the latest captured frame.
        /// </summary>
        internal int FrameHeight
        {
            get { return this.frameHeight; }
        }

        /// <summary>
        /// Waits until the next frame arrives on the paint callback.
        /// </summary>
        /// <param name="millisecondsTimeout">Wait timeout in milliseconds.</param>
        /// <returns>true when a frame arrived; false on timeout.</returns>
        internal bool WaitForFrame(int millisecondsTimeout)
        {
            return this.frameArrived.WaitOne(millisecondsTimeout);
        }

        /// <summary>
        /// Clears the captured frame.
        /// </summary>
        internal void ResetFrame()
        {
            this.frameBuffer = null;
            this.frameWidth = 0;
            this.frameHeight = 0;
        }

        /// <summary>
        /// Arms or disarms frame capture in on_paint. Armed only by image
        /// conversions that consume <see cref="FrameBuffer"/>; PDF conversions
        /// leave it off so per-frame buffer copies do not churn the managed heap.
        /// </summary>
        /// <param name="capture">true to copy frames in on_paint; false to drop them.</param>
        internal void SetFrameCapture(bool capture)
        {
            this.captureFrames = capture;
        }

        /// <summary>
        /// get_accessibility_handler: return NULL for default handling.
        /// </summary>
        private IntPtr OnGetAccessibilityHandler(IntPtr self, IntPtr browser)
        {
            return IntPtr.Zero;
        }

        /// <summary>
        /// get_root_screen_rect: not provided.
        /// </summary>
        private int OnGetRootScreenRect(IntPtr self, IntPtr browser, IntPtr rect)
        {
            return 0;
        }

        /// <summary>
        /// get_view_rect: supply the configured viewport.
        /// </summary>
        private void OnGetViewRect(IntPtr self, IntPtr browser, IntPtr rect)
        {
            int width = this.viewWidth > 0 ? this.viewWidth : 1024;
            int height = this.viewHeight > 0 ? this.viewHeight : 600;
            Marshal.WriteInt32(rect, 0, 0);
            Marshal.WriteInt32(rect, 4, 0);
            Marshal.WriteInt32(rect, 8, width);
            Marshal.WriteInt32(rect, 12, height);
        }

        /// <summary>
        /// get_screen_point: not provided.
        /// </summary>
        private int OnGetScreenPoint(IntPtr self, IntPtr browser, int viewX, int viewY, IntPtr screenX, IntPtr screenY)
        {
            return 0;
        }

        /// <summary>
        /// get_screen_info: not provided.
        /// </summary>
        private int OnGetScreenInfo(IntPtr self, IntPtr browser, IntPtr screenInfo)
        {
            return 0;
        }

        /// <summary>
        /// on_popup_show: no popup surface is maintained.
        /// </summary>
        private void OnPopupShow(IntPtr self, IntPtr browser, int show)
        {
        }

        /// <summary>
        /// on_popup_size: no popup surface is maintained.
        /// </summary>
        private void OnPopupSize(IntPtr self, IntPtr browser, IntPtr rect)
        {
        }

        /// <summary>
        /// on_paint: copy the frame away immediately (buffer is only valid here).
        /// </summary>
        private void OnPaint(IntPtr self, IntPtr browser, int type, UIntPtr dirtyRectsCount, IntPtr dirtyRects, IntPtr buffer, int width, int height)
        {
            if (type != 0)
            {
                // Only capture the view, not the popup widget.
                return;
            }

            if (!this.captureFrames)
            {
                // No consumer armed for this conversion (PDF path): skip the
                // frame copy entirely instead of allocating per frame.
                return;
            }

            int length = width * height * 4;
            if (length <= 0)
            {
                return;
            }

            byte[] frame = new byte[length];
            Marshal.Copy(buffer, frame, 0, length);
            this.frameBuffer = frame;
            this.frameWidth = width;
            this.frameHeight = height;
            this.frameArrived.Set();
        }

        /// <summary>
        /// on_accelerated_paint: ignored, shared textures are not used.
        /// </summary>
        private void OnAcceleratedPaint(IntPtr self, IntPtr browser, int type, UIntPtr dirtyRectsCount, IntPtr dirtyRects, IntPtr info)
        {
        }

        /// <summary>
        /// get_touch_handle_size: not provided.
        /// </summary>
        private void OnGetTouchHandleSize(IntPtr self, IntPtr browser, int orientation, IntPtr size)
        {
        }

        /// <summary>
        /// on_touch_handle_state_changed: not provided.
        /// </summary>
        private void OnTouchHandleStateChanged(IntPtr self, IntPtr browser, IntPtr state)
        {
        }

        /// <summary>
        /// start_dragging: decline the drag.
        /// </summary>
        private int OnStartDragging(IntPtr self, IntPtr browser, IntPtr dragData, int allowedOps, int x, int y)
        {
            return 0;
        }

        /// <summary>
        /// update_drag_cursor: no action required.
        /// </summary>
        private void OnUpdateDragCursor(IntPtr self, IntPtr browser, int operation)
        {
        }

        /// <summary>
        /// on_scroll_offset_changed: no action required.
        /// </summary>
        private void OnScrollOffsetChanged(IntPtr self, IntPtr browser, double x, double y)
        {
        }

        /// <summary>
        /// Releases the frame event along with the native struct.
        /// </summary>
        /// <param name="disposing">true when called from Dispose.</param>
        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing && this.frameArrived != null)
            {
                this.frameArrived.Dispose();
                this.frameArrived = null;
            }
        }
    }
}