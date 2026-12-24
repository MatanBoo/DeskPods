using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Off-screen DirectWrite / Direct2D color-font emoji.
// Calls go through raw COM vtables so x64 .NET Framework 4 does not depend on
// C# COM struct marshalling (CreateWicBitmapRenderTarget, CreateSolidColorBrush, DrawText).
static class ColorEmoji
{
    public static string LastError = "";

    static readonly object Gate = new object();
    static IntPtr d2d, dwrite, wic;
    static bool ready, failed;

    public static BitmapSource Render(string emoji, int size)
    {
        if (string.IsNullOrEmpty(emoji) || size < 8) { Fail("empty emoji"); return null; }
        lock (Gate)
        {
            if (!Ensure()) return null;
            IntPtr wicBmp = IntPtr.Zero, rt = IntPtr.Zero, dc = IntPtr.Zero, brush = IntPtr.Zero, fmt = IntPtr.Zero;
            try
            {
                Guid fmtPbgra = GUID_WICPixelFormat32bppPBGRA;
                int hr = CallCreateBitmap(wic, (uint)size, (uint)size, ref fmtPbgra, 1, out wicBmp);
                if (hr < 0 || wicBmp == IntPtr.Zero) { Fail("CreateBitmap hr=0x" + hr.ToString("X8")); return null; }

                var props = new D2D1_RENDER_TARGET_PROPERTIES();
                props.type = 1; // D2D1_RENDER_TARGET_TYPE_SOFTWARE — reliable on CI VMs
                props.pixelFormat.format = 87; // DXGI_FORMAT_B8G8R8A8_UNORM
                props.pixelFormat.alphaMode = 1; // D2D1_ALPHA_MODE_PREMULTIPLIED
                props.dpiX = 96; props.dpiY = 96;
                hr = CallCreateWicRt(d2d, wicBmp, ref props, out rt);
                if (hr < 0 || rt == IntPtr.Zero)
                {
                    props.type = 0; // DEFAULT
                    hr = CallCreateWicRt(d2d, wicBmp, ref props, out rt);
                }
                if (hr < 0 || rt == IntPtr.Zero) { Fail("CreateWicBitmapRenderTarget hr=0x" + hr.ToString("X8")); return null; }

                Guid iidDc = IID_ID2D1DeviceContext;
                if (Qi(rt, ref iidDc, out dc) < 0) dc = IntPtr.Zero;
                IntPtr target = dc != IntPtr.Zero ? dc : rt;

                float fontSize = Math.Max(10f, size * 0.72f);
                hr = CallCreateTextFormat(dwrite, "Segoe UI Emoji", IntPtr.Zero, 400, 0, 5, fontSize, "en-us", out fmt);
                if (hr < 0 || fmt == IntPtr.Zero)
                    hr = CallCreateTextFormat(dwrite, "Segoe UI Symbol", IntPtr.Zero, 400, 0, 5, fontSize, "en-us", out fmt);
                if (hr < 0 || fmt == IntPtr.Zero) { Fail("CreateTextFormat hr=0x" + hr.ToString("X8")); return null; }
                CallSetInt(fmt, 3, 2); // CENTER
                CallSetInt(fmt, 4, 2);
                CallSetInt(fmt, 5, 1); // NO_WRAP

                var white = new D2D1_COLOR_F(); white.r = 1; white.g = 1; white.b = 1; white.a = 1;
                hr = CallCreateBrush(target, ref white, IntPtr.Zero, out brush);
                if (hr < 0 || brush == IntPtr.Zero) { Fail("CreateSolidColorBrush hr=0x" + hr.ToString("X8")); return null; }

                CallBeginDraw(target);
                var clear = new D2D1_COLOR_F();
                CallClear(target, ref clear);
                var layout = new D2D1_RECT_F();
                layout.right = size; layout.bottom = size;
                CallDrawText(target, emoji, (uint)emoji.Length, fmt, ref layout, brush, 0x4, 0); // ENABLE_COLOR_FONT
                ulong t1, t2;
                hr = CallEndDraw(target, out t1, out t2);
                if (hr < 0) { Fail("EndDraw hr=0x" + hr.ToString("X8")); return null; }

                int stride = size * 4;
                var bits = new byte[stride * size];
                GCHandle pin = GCHandle.Alloc(bits, GCHandleType.Pinned);
                try { hr = CallCopyPixels(wicBmp, IntPtr.Zero, (uint)stride, (uint)bits.Length, pin.AddrOfPinnedObject()); }
                finally { pin.Free(); }
                if (hr < 0) { Fail("CopyPixels hr=0x" + hr.ToString("X8")); return null; }

                int colorful = 0, visible = 0;
                for (int i = 0; i + 3 < bits.Length; i += 4)
                {
                    if (bits[i + 3] < 16) continue;
                    visible++;
                    int b = bits[i], g = bits[i + 1], r = bits[i + 2];
                    int max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
                    if (max - min > 18) colorful++;
                }
                if (visible < 8) { Fail("no pixels drawn (visible " + visible + ")"); return null; }
                if (colorful == 0) Fail("drew monochrome (visible " + visible + ", dc " + (dc != IntPtr.Zero) + ")");
                else LastError = "";

                var wb = new WriteableBitmap(size, size, 96, 96, PixelFormats.Pbgra32, null);
                wb.WritePixels(new Int32Rect(0, 0, size, size), bits, stride, 0);
                wb.Freeze();
                return wb;
            }
            catch (Exception ex) { Fail(ex.GetType().Name + ": " + ex.Message); return null; }
            finally
            {
                Release(brush); Release(fmt); Release(dc); Release(rt); Release(wicBmp);
            }
        }
    }

    static bool Ensure()
    {
        if (ready) return true;
        if (failed) return false;
        try
        {
            try { CoInitializeEx(IntPtr.Zero, 2); } catch { }
            Guid iidD2d = IID_ID2D1Factory;
            int hr = D2D1CreateFactory(0, ref iidD2d, IntPtr.Zero, out d2d);
            if (hr < 0 || d2d == IntPtr.Zero) { failed = true; Fail("D2D1CreateFactory hr=0x" + hr.ToString("X8")); return false; }
            Guid iidDw = IID_IDWriteFactory;
            hr = DWriteCreateFactory(0, ref iidDw, out dwrite);
            if (hr < 0 || dwrite == IntPtr.Zero) { failed = true; Fail("DWriteCreateFactory hr=0x" + hr.ToString("X8")); return false; }
            Guid clsid = CLSID_WICImagingFactory;
            Guid iidWic = IID_IWICImagingFactory;
            hr = CoCreateInstance(ref clsid, IntPtr.Zero, 1, ref iidWic, out wic);
            if (hr < 0 || wic == IntPtr.Zero) { failed = true; Fail("WIC factory hr=0x" + hr.ToString("X8")); return false; }
            ready = true;
            return true;
        }
        catch (Exception ex) { failed = true; Fail("Ensure " + ex.GetType().Name + ": " + ex.Message); return false; }
    }

    static void Fail(string why) { LastError = why ?? ""; }

    static IntPtr Slot(IntPtr obj, int index)
    {
        IntPtr vtbl = Marshal.ReadIntPtr(obj);
        return Marshal.ReadIntPtr(vtbl, index * IntPtr.Size);
    }
    static Delegate Fn(IntPtr obj, int slot, Type t)
    {
        return Marshal.GetDelegateForFunctionPointer(Slot(obj, slot), t);
    }
    static int Qi(IntPtr obj, ref Guid iid, out IntPtr ppv)
    {
        ppv = IntPtr.Zero;
        return ((QiDlg)Fn(obj, 0, typeof(QiDlg)))(obj, ref iid, out ppv);
    }
    static void Release(IntPtr obj)
    {
        if (obj == IntPtr.Zero) return;
        try { ((ReleaseDlg)Fn(obj, 2, typeof(ReleaseDlg)))(obj); } catch { }
    }

    static int CallCreateBitmap(IntPtr factory, uint w, uint h, ref Guid format, int option, out IntPtr bmp)
    {
        return ((CreateBitmapDlg)Fn(factory, 17, typeof(CreateBitmapDlg)))(factory, w, h, ref format, option, out bmp);
    }
    static int CallCreateWicRt(IntPtr factory, IntPtr bmp, ref D2D1_RENDER_TARGET_PROPERTIES props, out IntPtr rt)
    {
        return ((CreateWicRtDlg)Fn(factory, 13, typeof(CreateWicRtDlg)))(factory, bmp, ref props, out rt);
    }
    static int CallCreateTextFormat(IntPtr factory, string family, IntPtr coll, int weight, int style, int stretch, float size, string locale, out IntPtr fmt)
    {
        return ((CreateTextFormatDlg)Fn(factory, 15, typeof(CreateTextFormatDlg)))(factory, family, coll, weight, style, stretch, size, locale, out fmt);
    }
    static void CallSetInt(IntPtr fmt, int slot, int value)
    {
        ((SetIntDlg)Fn(fmt, slot, typeof(SetIntDlg)))(fmt, value);
    }
    static int CallCreateBrush(IntPtr rt, ref D2D1_COLOR_F color, IntPtr props, out IntPtr brush)
    {
        return ((CreateBrushDlg)Fn(rt, 8, typeof(CreateBrushDlg)))(rt, ref color, props, out brush);
    }
    static void CallBeginDraw(IntPtr rt) { ((BeginDrawDlg)Fn(rt, 48, typeof(BeginDrawDlg)))(rt); }
    static void CallClear(IntPtr rt, ref D2D1_COLOR_F color) { ((ClearDlg)Fn(rt, 47, typeof(ClearDlg)))(rt, ref color); }
    static void CallDrawText(IntPtr rt, string text, uint len, IntPtr fmt, ref D2D1_RECT_F layout, IntPtr brush, int options, int measuring)
    {
        ((DrawTextDlg)Fn(rt, 27, typeof(DrawTextDlg)))(rt, text, len, fmt, ref layout, brush, options, measuring);
    }
    static int CallEndDraw(IntPtr rt, out ulong t1, out ulong t2)
    {
        return ((EndDrawDlg)Fn(rt, 49, typeof(EndDrawDlg)))(rt, out t1, out t2);
    }
    static int CallCopyPixels(IntPtr bmp, IntPtr rect, uint stride, uint size, IntPtr bits)
    {
        return ((CopyPixelsDlg)Fn(bmp, 7, typeof(CopyPixelsDlg)))(bmp, rect, stride, size, bits);
    }

    static readonly Guid IID_ID2D1Factory = new Guid("06152247-6f50-465a-9245-118bfd3b6007");
    static readonly Guid IID_ID2D1DeviceContext = new Guid("e8f7fe7a-191c-466d-ad95-975678bda998");
    static readonly Guid IID_IDWriteFactory = new Guid("b859ee5a-d838-4b5b-a2e8-1adc7d93db48");
    static readonly Guid CLSID_WICImagingFactory = new Guid("cacaf262-9370-4615-a13b-9f5539da4c0a");
    static readonly Guid IID_IWICImagingFactory = new Guid("ec5ec8a9-c395-4314-9c77-54d7a935ff70");
    static readonly Guid GUID_WICPixelFormat32bppPBGRA = new Guid("6fddc324-4e03-4bfe-b185-3d77768dc910");

    [DllImport("d2d1.dll")]
    static extern int D2D1CreateFactory(int factoryType, ref Guid riid, IntPtr options, out IntPtr factory);
    [DllImport("dwrite.dll")]
    static extern int DWriteCreateFactory(int factoryType, ref Guid iid, out IntPtr factory);
    [DllImport("ole32.dll")]
    static extern int CoCreateInstance(ref Guid clsid, IntPtr outer, uint ctx, ref Guid iid, out IntPtr ppv);
    [DllImport("ole32.dll")]
    static extern int CoInitializeEx(IntPtr reserved, int coInit);

    [StructLayout(LayoutKind.Sequential)]
    struct D2D1_PIXEL_FORMAT { public uint format; public uint alphaMode; }
    [StructLayout(LayoutKind.Sequential)]
    struct D2D1_RENDER_TARGET_PROPERTIES
    {
        public int type;
        public D2D1_PIXEL_FORMAT pixelFormat;
        public float dpiX, dpiY;
        public int usage, minLevel;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct D2D1_COLOR_F { public float r, g, b, a; }
    [StructLayout(LayoutKind.Sequential)]
    struct D2D1_RECT_F { public float left, top, right, bottom; }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int QiDlg(IntPtr self, ref Guid iid, out IntPtr ppv);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate uint ReleaseDlg(IntPtr self);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int CreateBitmapDlg(IntPtr self, uint w, uint h, ref Guid format, int option, out IntPtr bmp);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int CreateWicRtDlg(IntPtr self, IntPtr bmp, ref D2D1_RENDER_TARGET_PROPERTIES props, out IntPtr rt);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int CreateTextFormatDlg(IntPtr self, [MarshalAs(UnmanagedType.LPWStr)] string family, IntPtr coll, int weight, int style, int stretch, float size, [MarshalAs(UnmanagedType.LPWStr)] string locale, out IntPtr fmt);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int SetIntDlg(IntPtr self, int value);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int CreateBrushDlg(IntPtr self, ref D2D1_COLOR_F color, IntPtr props, out IntPtr brush);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate void BeginDrawDlg(IntPtr self);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate void ClearDlg(IntPtr self, ref D2D1_COLOR_F color);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate void DrawTextDlg(IntPtr self, [MarshalAs(UnmanagedType.LPWStr)] string text, uint len, IntPtr fmt, ref D2D1_RECT_F layout, IntPtr brush, int options, int measuring);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int EndDrawDlg(IntPtr self, out ulong t1, out ulong t2);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    delegate int CopyPixelsDlg(IntPtr self, IntPtr rect, uint stride, uint size, IntPtr bits);
}
