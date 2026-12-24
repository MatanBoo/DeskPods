using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

// Off-screen DirectWrite / Direct2D color-font emoji. WPF DrawString and a tinted
// TextBlock paint Segoe UI Emoji as monochrome; ENABLE_COLOR_FONT keeps COLR/CPAL.
static class ColorEmoji
{
    static readonly object Gate = new object();
    static ID2D1Factory d2d;
    static IDWriteFactory dwrite;
    static IWICImagingFactory wic;
    static bool ready, failed;

    public static BitmapSource Render(string emoji, int size)
    {
        if (string.IsNullOrEmpty(emoji) || size < 8) return null;
        lock (Gate)
        {
            if (!Ensure()) return null;
            IWICBitmap wicBmp = null;
            ID2D1RenderTarget rt = null;
            ID2D1SolidColorBrush brush = null;
            IDWriteTextFormat fmt = null;
            try
            {
                Guid fmtPbgra = GUID_WICPixelFormat32bppPBGRA;
                int hr = wic.CreateBitmap((uint)size, (uint)size, ref fmtPbgra, 1, out wicBmp);
                if (hr < 0 || wicBmp == null) return null;
                var props = new D2D1_RENDER_TARGET_PROPERTIES();
                props.type = 0;
                props.pixelFormat.format = 87; // DXGI_FORMAT_B8G8R8A8_UNORM
                props.pixelFormat.alphaMode = 1; // PREMULTIPLIED
                props.dpiX = 96; props.dpiY = 96;
                hr = d2d.CreateWicBitmapRenderTarget(wicBmp, ref props, out rt);
                if (hr < 0 || rt == null) return null;
                float fontSize = Math.Max(10f, size * 0.72f);
                hr = dwrite.CreateTextFormat("Segoe UI Emoji", null, 400, 0, 5, fontSize, "en-us", out fmt);
                if (hr < 0 || fmt == null)
                    hr = dwrite.CreateTextFormat("Segoe UI Symbol", null, 400, 0, 5, fontSize, "en-us", out fmt);
                if (hr < 0 || fmt == null) return null;
                fmt.SetTextAlignment(2);
                fmt.SetParagraphAlignment(2);
                fmt.SetWordWrapping(1);
                var white = new D2D1_COLOR_F(); white.r = 1; white.g = 1; white.b = 1; white.a = 1;
                hr = rt.CreateSolidColorBrush(ref white, IntPtr.Zero, out brush);
                if (hr < 0 || brush == null) return null;
                rt.BeginDraw();
                var clear = new D2D1_COLOR_F();
                rt.Clear(ref clear);
                var layout = new D2D1_RECT_F();
                layout.right = size; layout.bottom = size;
                rt.DrawText(emoji, (uint)emoji.Length, fmt, ref layout, brush, 0x4, 0); // ENABLE_COLOR_FONT
                ulong t1, t2;
                hr = rt.EndDraw(out t1, out t2);
                if (hr < 0) return null;
                int stride = size * 4;
                var bits = new byte[stride * size];
                hr = wicBmp.CopyPixels(IntPtr.Zero, (uint)stride, (uint)bits.Length, bits);
                if (hr < 0) return null;
                var wb = new WriteableBitmap(size, size, 96, 96, PixelFormats.Pbgra32, null);
                wb.WritePixels(new Int32Rect(0, 0, size, size), bits, stride, 0);
                wb.Freeze();
                return wb;
            }
            catch { return null; }
            finally
            {
                Release(brush); Release(fmt); Release(rt); Release(wicBmp);
            }
        }
    }

    static bool Ensure()
    {
        if (ready) return true;
        if (failed) return false;
        try
        {
            Guid iidD2d = IID_ID2D1Factory;
            var opt = new D2D1_FACTORY_OPTIONS();
            int hr = D2D1CreateFactory(0, ref iidD2d, ref opt, out d2d);
            if (hr < 0 || d2d == null) { failed = true; return false; }
            Guid iidDw = IID_IDWriteFactory;
            IntPtr dwPtr;
            hr = DWriteCreateFactory(0, ref iidDw, out dwPtr);
            if (hr < 0 || dwPtr == IntPtr.Zero) { failed = true; return false; }
            dwrite = (IDWriteFactory)Marshal.GetObjectForIUnknown(dwPtr);
            Marshal.Release(dwPtr);
            Guid clsid = CLSID_WICImagingFactory;
            Guid iidWic = IID_IWICImagingFactory;
            IntPtr wicPtr;
            hr = CoCreateInstance(ref clsid, IntPtr.Zero, 1, ref iidWic, out wicPtr);
            if (hr < 0 || wicPtr == IntPtr.Zero) { failed = true; return false; }
            wic = (IWICImagingFactory)Marshal.GetObjectForIUnknown(wicPtr);
            Marshal.Release(wicPtr);
            ready = dwrite != null && wic != null;
            if (!ready) failed = true;
            return ready;
        }
        catch { failed = true; return false; }
    }

    static void Release(object o)
    {
        if (o == null) return;
        try { Marshal.ReleaseComObject(o); } catch { }
    }

    static readonly Guid IID_ID2D1Factory = new Guid("06152247-6f50-465a-9245-118bfd3b6007");
    static readonly Guid IID_IDWriteFactory = new Guid("b859ee5a-d838-4b5b-a2e8-1adc7d93db48");
    static readonly Guid CLSID_WICImagingFactory = new Guid("cacaf262-9370-4615-a13b-9f5539da4c0a");
    static readonly Guid IID_IWICImagingFactory = new Guid("ec5ec8a9-c395-4314-9c77-54d7a935ff70");
    static readonly Guid GUID_WICPixelFormat32bppPBGRA = new Guid("6fddc324-4e03-4bfe-b185-3d77768dc910");

    [DllImport("d2d1.dll")]
    static extern int D2D1CreateFactory(int factoryType, ref Guid riid, ref D2D1_FACTORY_OPTIONS options, out ID2D1Factory factory);
    [DllImport("dwrite.dll")]
    static extern int DWriteCreateFactory(int factoryType, ref Guid iid, out IntPtr factory);
    [DllImport("ole32.dll")]
    static extern int CoCreateInstance(ref Guid clsid, IntPtr outer, uint ctx, ref Guid iid, out IntPtr ppv);

    [StructLayout(LayoutKind.Sequential)]
    struct D2D1_FACTORY_OPTIONS { public int debugLevel; }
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

    [ComImport, Guid("06152247-6f50-465a-9245-118bfd3b6007"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ID2D1Factory
    {
        [PreserveSig] int ReloadSystemMetrics();
        [PreserveSig] int GetDesktopDpi(out float dpiX, out float dpiY);
        [PreserveSig] int CreateRectangleGeometry(IntPtr rectangle, out IntPtr geometry);
        [PreserveSig] int CreateRoundedRectangleGeometry(IntPtr roundedRectangle, out IntPtr geometry);
        [PreserveSig] int CreateEllipseGeometry(IntPtr ellipse, out IntPtr geometry);
        [PreserveSig] int CreateGeometryGroup(int fillMode, IntPtr geometries, uint count, out IntPtr group);
        [PreserveSig] int CreateTransformedGeometry(IntPtr source, IntPtr transform, out IntPtr geometry);
        [PreserveSig] int CreatePathGeometry(out IntPtr geometry);
        [PreserveSig] int CreateStrokeStyle(IntPtr props, IntPtr dashes, uint dashesCount, out IntPtr style);
        [PreserveSig] int CreateDrawingStateBlock(IntPtr desc, IntPtr textParams, out IntPtr block);
        [PreserveSig] int CreateWicBitmapRenderTarget(IWICBitmap target, ref D2D1_RENDER_TARGET_PROPERTIES props, out ID2D1RenderTarget rt);
    }

    [ComImport, Guid("2cd90694-12e2-11dc-9fed-001143a055f9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ID2D1RenderTarget
    {
        void GetFactory(out ID2D1Factory factory);
        [PreserveSig] int CreateBitmap(IntPtr size, IntPtr src, uint pitch, IntPtr props, out IntPtr bmp);
        [PreserveSig] int CreateBitmapFromWicBitmap(IntPtr wic, IntPtr props, out IntPtr bmp);
        [PreserveSig] int CreateSharedBitmap(ref Guid riid, IntPtr data, IntPtr props, out IntPtr bmp);
        [PreserveSig] int CreateBitmapBrush(IntPtr bitmap, IntPtr bitmapProps, IntPtr brushProps, out IntPtr brush);
        [PreserveSig] int CreateSolidColorBrush(ref D2D1_COLOR_F color, IntPtr brushProps, out ID2D1SolidColorBrush brush);
        [PreserveSig] int CreateGradientStopCollection(IntPtr stops, uint count, int gamma, int extend, out IntPtr coll);
        [PreserveSig] int CreateLinearGradientBrush(IntPtr props, IntPtr brushProps, IntPtr stops, out IntPtr brush);
        [PreserveSig] int CreateRadialGradientBrush(IntPtr props, IntPtr brushProps, IntPtr stops, out IntPtr brush);
        [PreserveSig] int CreateCompatibleRenderTarget(IntPtr desiredSize, IntPtr desiredPixelSize, IntPtr desiredFormat, int options, out IntPtr rt);
        [PreserveSig] int CreateLayer(IntPtr size, out IntPtr layer);
        void CreateMesh(out IntPtr mesh);
        void DrawLine(IntPtr p0, IntPtr p1, IntPtr brush, float width, IntPtr style);
        void DrawRectangle(ref D2D1_RECT_F rect, IntPtr brush, float width, IntPtr style);
        void FillRectangle(ref D2D1_RECT_F rect, IntPtr brush);
        void DrawRoundedRectangle(IntPtr rect, IntPtr brush, float width, IntPtr style);
        void FillRoundedRectangle(IntPtr rect, IntPtr brush);
        void DrawEllipse(IntPtr ellipse, IntPtr brush, float width, IntPtr style);
        void FillEllipse(IntPtr ellipse, IntPtr brush);
        void DrawGeometry(IntPtr geometry, IntPtr brush, float width, IntPtr style);
        void FillGeometry(IntPtr geometry, IntPtr brush, IntPtr opacity);
        void FillMesh(IntPtr mesh, IntPtr brush);
        void FillOpacityMask(IntPtr mask, IntPtr brush, int content, IntPtr dest, IntPtr src);
        void DrawBitmap(IntPtr bmp, IntPtr dest, float opacity, int mode, IntPtr src);
        void DrawText([MarshalAs(UnmanagedType.LPWStr)] string str, uint length, IDWriteTextFormat format, ref D2D1_RECT_F layout, ID2D1SolidColorBrush brush, int options, int measuring);
        void DrawTextLayout(IntPtr origin, IntPtr layout, IntPtr brush, int options);
        void DrawGlyphRun(IntPtr origin, IntPtr run, IntPtr brush, int measuring);
        void SetTransform(IntPtr transform);
        void GetTransform(IntPtr transform);
        void SetAntialiasMode(int mode);
        void GetAntialiasMode(out int mode);
        void SetTextAntialiasMode(int mode);
        void GetTextAntialiasMode(out int mode);
        void SetTextRenderingParams(IntPtr p);
        void GetTextRenderingParams(out IntPtr p);
        void SetTags(ulong a, ulong b);
        void GetTags(out ulong a, out ulong b);
        void PushLayer(IntPtr p, IntPtr layer);
        void PopLayer();
        void Flush(out ulong a, out ulong b);
        void SaveDrawingState(IntPtr block);
        void RestoreDrawingState(IntPtr block);
        void PushAxisAlignedClip(ref D2D1_RECT_F clip, int mode);
        void PopAxisAlignedClip();
        void Clear(ref D2D1_COLOR_F color);
        void BeginDraw();
        [PreserveSig] int EndDraw(out ulong tag1, out ulong tag2);
    }

    [ComImport, Guid("2cd906a9-12e2-11dc-9fed-001143a055f9"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ID2D1SolidColorBrush
    {
        void GetFactory(out IntPtr factory);
        void SetOpacity(float opacity);
        void SetTransform(IntPtr transform);
        void GetOpacity();
        void GetTransform(IntPtr transform);
        void SetColor(D2D1_COLOR_F color);
        void GetColor(out D2D1_COLOR_F color);
    }

    [ComImport, Guid("b859ee5a-d838-4b5b-a2e8-1adc7d93db48"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDWriteFactory
    {
        [PreserveSig] int GetSystemFontCollection(out IntPtr coll, bool check);
        [PreserveSig] int CreateCustomFontCollection(IntPtr loader, IntPtr key, int keySize, out IntPtr coll);
        [PreserveSig] int RegisterFontCollectionLoader(IntPtr loader);
        [PreserveSig] int UnregisterFontCollectionLoader(IntPtr loader);
        [PreserveSig] int CreateFontFileReference([MarshalAs(UnmanagedType.LPWStr)] string path, IntPtr time, out IntPtr file);
        [PreserveSig] int CreateCustomFontFileReference(IntPtr key, uint keySize, IntPtr loader, out IntPtr file);
        [PreserveSig] int CreateFontFace(int type, int files, IntPtr fontFiles, int face, int sim, out IntPtr faceOut);
        [PreserveSig] int CreateRenderingParams(out IntPtr p);
        [PreserveSig] int CreateMonitorRenderingParams(IntPtr monitor, out IntPtr p);
        [PreserveSig] int CreateCustomRenderingParams(float gamma, float contrast, float clearType, int geometry, int mode, out IntPtr p);
        [PreserveSig] int RegisterFontFileLoader(IntPtr loader);
        [PreserveSig] int UnregisterFontFileLoader(IntPtr loader);
        [PreserveSig] int CreateTextFormat([MarshalAs(UnmanagedType.LPWStr)] string family, IDWriteFontCollection coll, int weight, int style, int stretch, float size, [MarshalAs(UnmanagedType.LPWStr)] string locale, out IDWriteTextFormat format);
    }

    [ComImport, Guid("9c906818-31d7-4fd3-a151-7c5e225db55a"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDWriteTextFormat
    {
        [PreserveSig] int SetTextAlignment(int align);
        [PreserveSig] int SetParagraphAlignment(int align);
        [PreserveSig] int SetWordWrapping(int wrap);
    }

    [ComImport, Guid("e8c0d0d0-0000-0000-0000-000000000000"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDWriteFontCollection { }

    [ComImport, Guid("ec5ec8a9-c395-4314-9c77-54d7a935ff70"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IWICImagingFactory
    {
        [PreserveSig] int CreateDecoderFromFilename(IntPtr a, IntPtr b, int c, int d, out IntPtr e);
        [PreserveSig] int CreateDecoderFromStream(IntPtr a, IntPtr b, int c, out IntPtr d);
        [PreserveSig] int CreateDecoderFromFileHandle(IntPtr a, IntPtr b, int c, out IntPtr d);
        [PreserveSig] int CreateComponentInfo(ref Guid a, out IntPtr b);
        [PreserveSig] int CreateDecoder(ref Guid a, IntPtr b, out IntPtr c);
        [PreserveSig] int CreateEncoder(ref Guid a, IntPtr b, out IntPtr c);
        [PreserveSig] int CreatePalette(out IntPtr a);
        [PreserveSig] int CreateFormatConverter(out IntPtr a);
        [PreserveSig] int CreateBitmapScaler(out IntPtr a);
        [PreserveSig] int CreateBitmapClipper(out IntPtr a);
        [PreserveSig] int CreateBitmapFlipRotator(out IntPtr a);
        [PreserveSig] int CreateStream(out IntPtr a);
        [PreserveSig] int CreateColorContext(out IntPtr a);
        [PreserveSig] int CreateColorTransformer(out IntPtr a);
        [PreserveSig] int CreateBitmap(uint w, uint h, ref Guid format, int option, out IWICBitmap bmp);
    }

    [ComImport, Guid("00000121-a8f2-4877-ba0a-fd2b6645fb94"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IWICBitmap
    {
        [PreserveSig] int GetSize(out uint w, out uint h);
        [PreserveSig] int GetPixelFormat(out Guid fmt);
        [PreserveSig] int GetResolution(out double x, out double y);
        [PreserveSig] int CopyPalette(IntPtr pal);
        [PreserveSig] int CopyPixels(IntPtr rect, uint stride, uint size, [Out, MarshalAs(UnmanagedType.LPArray)] byte[] bits);
    }
}
