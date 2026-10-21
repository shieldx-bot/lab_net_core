using System.Drawing;

namespace EPU.Research.UI.WinForms.Theme;

/// <summary>
/// Bảng màu chuẩn của EPU Research Hub — trích nguyên xi từ tailwind.config
/// của thiết kế Stitch (screen: EPU Research Reporting Center).
/// Mọi control đều lấy màu tại đây để bảo đảm nhất quán UI/UX.
/// </summary>
public static class EpuTheme
{
    // ---- Màu nền chính (Material 3 palette của Stitch) ----
    public static readonly Color Primary        = FromHex("#002045"); // Navy đậm: top bar, hero, sidebar active
    public static readonly Color PrimaryDeep    = FromHex("#00152F"); // Navy tối hơn (gradient hero)
    public static readonly Color PrimaryCont    = FromHex("#1A365D"); // Navy nhạt hơn: gradient hero, ô search
    public static readonly Color PrimaryLine    = FromHex("#2D476F"); // Viền input trên nền navy
    public static readonly Color InversePrimary = FromHex("#ADC7F7"); // Chữ xanh nhạt trên hero
    public static readonly Color OnPrimaryCont  = FromHex("#86A0CD"); // Chữ phụ trên nền navy

    // ---- Bề mặt ----
    public static readonly Color Surface      = FromHex("#F7F9FB"); // Nền app
    public static readonly Color Card         = FromHex("#FFFFFF"); // Nền thẻ
    public static readonly Color SurfaceAlt   = FromHex("#EDF2F7"); // Hover / tile phụ
    public static readonly Color SurfaceLow   = FromHex("#F2F4F6");
    public static readonly Color Border       = FromHex("#E2E8F0"); // Viền thẻ
    public static readonly Color BorderStrong = FromHex("#C4C6CF");

    // ---- Chữ ----
    public static readonly Color TextPrimary = FromHex("#0F172A");
    public static readonly Color TextBody    = FromHex("#191C1E");
    public static readonly Color TextSecond  = FromHex("#43474E");
    public static readonly Color TextMuted   = FromHex("#74777F");

    // ---- Màu nhấn (CTA đỏ crimson) ----
    public static readonly Color Secondary      = FromHex("#B52426"); // Nút "Khám phá ngay", "Thêm bài báo"
    public static readonly Color SecondaryHover = FromHex("#920212");
    public static readonly Color Error          = FromHex("#BA1A1A");
    public static readonly Color ErrorCont      = FromHex("#FFDAD6");
    public static readonly Color OnErrorCont    = FromHex("#93000A");

    // ---- Badge hạng Q (theo config Stitch) ----
    public static readonly Color BadgeQ1 = FromHex("#821A1A");
    public static readonly Color BadgeQ2 = FromHex("#1E4E8C");
    public static readonly Color BadgeQ3 = FromHex("#1C6944");
    public static readonly Color BadgeQ4 = FromHex("#3D4852");

    // ---- Màu chức năng ----
    public static readonly Color Success    = FromHex("#1C6944");
    public static readonly Color SuccessTint= FromHex("#E7F6EC");
    public static readonly Color Info       = FromHex("#1E4E8C");
    public static readonly Color InfoTint   = FromHex("#E8F0FB");
    public static readonly Color Warning    = FromHex("#F57D32");
    public static readonly Color WarningTint= FromHex("#FFDBCA");
    public static readonly Color Gold       = FromHex("#E8A80C");
    public static readonly Color GoldTint   = FromHex("#FDF3D7");
    public static readonly Color Purple     = FromHex("#6D28D9");
    public static readonly Color PurpleTint = FromHex("#EFE9FD");
    public static readonly Color Teal       = FromHex("#0E7490");
    public static readonly Color TealTint   = FromHex("#E0F4F8");

    // ---- Thước bố cục (px, thiết kế gốc 1536px) ----
    public const int TopBarH   = 56;
    public const int StatusH   = 30;
    public const int SideNavW  = 248;
    public const int ContentPad= 24;
    public const int Gap       = 16;
    public const int RadiusCard= 12;
    public const int RadiusBtn = 8;

    public static Color FromHex(string hex)
    {
        hex = hex.TrimStart('#');
        return Color.FromArgb(
            Convert.ToInt32(hex[..2], 16),
            Convert.ToInt32(hex[2..4], 16),
            Convert.ToInt32(hex[4..6], 16));
    }

    /// <summary>Pha màu với alpha (0..255) — dùng cho hiệu ứng phủ trên hero navy.</summary>
    public static Color WithAlpha(Color c, int alpha) => Color.FromArgb(alpha, c);

    /// <summary>Hoán sắc giữa hai màu (t=0 → a, t=1 → b).</summary>
    public static Color Blend(Color a, Color b, float t)
    {
        t = Math.Clamp(t, 0f, 1f);
        return Color.FromArgb(
            (int)(a.R + (b.R - a.R) * t),
            (int)(a.G + (b.G - a.G) * t),
            (int)(a.B + (b.B - a.B) * t));
    }
    // ---- Bảng màu tương thích tiện ích mở rộng ----
    public static readonly Color Background    = Surface;
    public static readonly Color TextSecondary = TextSecond;
    public static readonly Color TextHint      = TextMuted;
    public static readonly Color PrimaryLight  = InfoTint;
    public static readonly Color Danger        = Error;
    public static readonly Color DangerTint    = ErrorCont;
    public static readonly Color BorderLight   = Border;
}

/// <summary>
/// Bộ font dùng chung — Segoe UI hỗ trợ đầy đủ tiếng Việt, có sẵn trên Windows 10/11.
/// Dùng đơn vị Pixel để khớp kích thước thiết kế web gốc (px).
/// </summary>
public static class EpuFonts
{
    private const string Fam = "Segoe UI";
    private const string FamBd = "Segoe UI"; // Segoe UI có sẵn weight bold qua FontStyle

    public static readonly Font Micro      = new(Fam, 9f,   FontStyle.Regular, GraphicsUnit.Pixel);
    public static readonly Font MicroBold  = new(FamBd, 9f,  FontStyle.Bold,    GraphicsUnit.Pixel);
    public static readonly Font Caption    = new(Fam, 10f,  FontStyle.Regular, GraphicsUnit.Pixel);
    public static readonly Font CaptionBd  = new(FamBd, 10f, FontStyle.Bold,    GraphicsUnit.Pixel);
    public static readonly Font Small      = new(Fam, 11f,  FontStyle.Regular, GraphicsUnit.Pixel);
    public static readonly Font SmallBd    = new(FamBd, 11f, FontStyle.Bold,    GraphicsUnit.Pixel);
    public static readonly Font Body       = new(Fam, 12.5f, FontStyle.Regular, GraphicsUnit.Pixel);
    public static readonly Font BodyMedium = new(FamBd, 12.5f, FontStyle.Bold,   GraphicsUnit.Pixel);
    public static readonly Font BodyBold   = new(FamBd, 12.5f, FontStyle.Bold,   GraphicsUnit.Pixel);
    public static readonly Font BodyBd     = new(FamBd, 12.5f, FontStyle.Bold,   GraphicsUnit.Pixel);
    public static readonly Font Button     = new(FamBd, 12.5f, FontStyle.Bold,   GraphicsUnit.Pixel);
    public static readonly Font Title      = new(FamBd, 15f,  FontStyle.Bold,    GraphicsUnit.Pixel);
    public static readonly Font H3         = new(FamBd, 16f,  FontStyle.Bold,    GraphicsUnit.Pixel);
    public static readonly Font H2         = new(FamBd, 20f,  FontStyle.Bold,    GraphicsUnit.Pixel);
    public static readonly Font H1         = new(FamBd, 24f,  FontStyle.Bold,    GraphicsUnit.Pixel);
    public static readonly Font Hero       = new(FamBd, 27f,  FontStyle.Bold,    GraphicsUnit.Pixel);
    public static readonly Font StatNum    = new(FamBd, 27f,  FontStyle.Bold,    GraphicsUnit.Pixel);
}
