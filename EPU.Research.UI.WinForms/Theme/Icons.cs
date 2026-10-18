using System.Drawing;
using System.Drawing.Drawing2D;

namespace EPU.Research.UI.WinForms.Theme;

/// <summary>Id các icon vector cần cho màn hình Trang chủ.</summary>
public enum IconId
{
    None, Home, Search, Bell, Person, ChevronRight, ChevronDown, ChevronLeft,
    Sync, Download, Plus, Book, Trophy, Quote, Group, Flask, Globe, Bulb,
    Link, Clock, FactCheck, Tune, Chart, MenuOpen, Doc, Bolt, Fire, Shield,
    Eye, Copy, ArrowRight, Grad, Award, Keyboard, Grid, Star, Lock, Badge,
    Pencil, Share, FilePdf, ZoomIn, ZoomOut, Expand, Wallet, TrendUp, Mail,
    Database, CheckCircle, ChevronRightSmall
}

/// <summary>
/// Vẽ icon vector thuần GDI+ trong hệ quy chiếu 24x24 rồi scale theo kích thước yêu cầu.
/// Chọn cách này thay vì font "Material Symbols"/"Segoe MDL2" để đảm bảo render
/// đúng trên mọi máy Windows (không phụ thuộc font cài sẵn).
/// </summary>
public static class Icons
{
    /// <summary>Vẽ icon tại gốc (x,y) với kích thước size.</summary>
    public static void Draw(Graphics g, IconId id, int x, int y, int size, Color color)
    {
        if (id == IconId.None || size <= 0) return;
        var state = g.Save();
        try
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(x, y);
            float k = size / 24f;
            g.ScaleTransform(k, k);
            using var pen = new Pen(color, 2f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            using var brush = new SolidBrush(color);
            Paint(g, id, pen, brush);
        }
        finally { g.Restore(state); }
    }

    private static void Paint(Graphics g, IconId id, Pen p, Brush b)
    {
        switch (id)
        {
            case IconId.Home: // mái nhà + thân + cửa
                g.DrawLines(p, P(3, 11.5, 12, 4, 21, 11.5));
                g.DrawLines(p, P(5.5, 10, 5.5, 20, 18.5, 20, 18.5, 10));
                g.DrawLine(p, 10f, 20f, 10f, 14.5f); g.DrawLine(p, 10f, 14.5f, 14f, 14.5f); g.DrawLine(p, 14f, 14.5f, 14f, 20f);
                break;

            case IconId.Search: // kính lúp
                g.DrawArc(p, 4f, 4f, 11f, 11f, 0, 360);
                g.DrawLine(p, 13.6f, 13.6f, 20f, 20f);
                break;

            case IconId.Bell:
                g.DrawCurve(p, P(5, 17, 5, 9, 12, 4, 19, 9, 19, 17), 0.5f);
                g.DrawLine(p, 4f, 17f, 20f, 17f);
                g.DrawArc(p, 9.8f, 18.5f, 4.4f, 3.6f, 0, 180);
                break;

            case IconId.Person:
                g.DrawArc(p, 8.2f, 4f, 7.6f, 7.6f, 0, 360);
                g.DrawCurve(p, P(4, 20, 5.5, 14.2, 12, 13.6, 18.5, 14.2, 20, 20), 0.4f);
                break;

            case IconId.ChevronRight: g.DrawLines(p, P(9, 5, 16, 12, 9, 19)); break;
            case IconId.ChevronDown: g.DrawLines(p, P(5, 9, 12, 16, 19, 9)); break;
            case IconId.ChevronLeft: g.DrawLines(p, P(15, 5, 8, 12, 15, 19)); break;

            case IconId.Sync: // hai mũi tên vòng
                g.DrawArc(p, 4.5f, 4.5f, 15f, 15f, 110, 250);
                g.DrawArc(p, 4.5f, 4.5f, 15f, 15f, -70, 250);
                g.FillPolygon(b, P(17.5, 2.5, 21.5, 6.5, 16, 7.5));
                g.FillPolygon(b, P(6.5, 21.5, 2.5, 17.5, 8, 16.5));
                break;

            case IconId.Download:
                g.DrawLine(p, 12f, 3.5f, 12f, 14.5f);
                g.DrawLines(p, P(7, 10, 12, 15, 17, 10));
                g.DrawLines(p, P(4, 19.5, 4, 21, 20, 21, 20, 19.5));
                break;

            case IconId.Plus:
                g.DrawLine(p, 12f, 4f, 12f, 20f); g.DrawLine(p, 4f, 12f, 20f, 12f);
                break;

            case IconId.Book: // sách mở
                g.DrawLines(p, P(12, 6.5, 12, 20));
                g.DrawCurve(p, P(12, 6.5, 15, 4, 19.5, 4.4, 20, 5, 20, 18.5, 14.5, 19.6, 12, 20), 0.3f);
                g.DrawCurve(p, P(12, 6.5, 9, 4, 4.5, 4.4, 4, 5, 4, 18.5, 9.5, 19.6, 12, 20), 0.3f);
                break;

            case IconId.Trophy:
                g.DrawCurve(p, P(7, 4, 7, 12, 12, 13.5, 17, 12, 17, 4, 7, 4), 0.15f);
                g.DrawArc(p, 4.2f, 5f, 4.6f, 7f, -70, 160);
                g.DrawArc(p, 15.2f, 5f, 4.6f, 7f, -90, 160);
                g.DrawLine(p, 12f, 13.5f, 12f, 17f);
                g.DrawLines(p, P(8, 20.5, 8, 19, 16, 19, 16, 20.5));
                break;

            case IconId.Quote:
                g.FillRectangle(b, 4f, 7f, 6.6f, 6.6f); g.FillRectangle(b, 4f, 11f, 2.6f, 6f);
                g.FillRectangle(b, 13.4f, 7f, 6.6f, 6.6f); g.FillRectangle(b, 13.4f, 11f, 2.6f, 6f);
                break;

            case IconId.Group: // 2 người
                g.DrawArc(p, 4.4f, 5.4f, 6.4f, 6.4f, 0, 360);
                g.DrawCurve(p, P(2.5, 19.5, 4, 14.4, 9, 14, 13.6, 14.8), 0.4f);
                g.DrawArc(p, 14.2f, 6.4f, 5.4f, 5.4f, -80, 220);
                g.DrawCurve(p, P(15, 14.2, 18.4, 14.6, 20.6, 16.4, 21.3, 19.5), 0.4f);
                break;

            case IconId.Flask: // bình tam giác
                g.DrawLines(p, P(9.5, 3.5, 9.5, 9.5, 4.5, 18, 6, 20.5, 18, 20.5, 19.5, 18, 14.5, 9.5, 14.5, 3.5));
                g.DrawLine(p, 8f, 3.5f, 16f, 3.5f);
                g.FillPolygon(b, P(8.4, 14.5, 6.6, 17.8, 7.4, 19, 16.6, 19, 17.4, 17.8, 15.6, 14.5));
                break;

            case IconId.Globe:
                g.DrawArc(p, 3.5f, 3.5f, 17f, 17f, 0, 360);
                g.DrawArc(p, 8.4f, 3.5f, 7.2f, 17f, 0, 360);
                g.DrawLine(p, 3.5f, 12f, 20.5f, 12f);
                g.DrawArc(p, 3.5f, 7.4f, 17f, 9.2f, 190, 160);
                break;

            case IconId.Bulb:
                g.DrawCurve(p, P(8, 14, 6.8, 12.4, 6.6, 9.6, 9, 6.4, 15, 6.4, 17.4, 9.6, 17.2, 12.4, 16, 14), 0.3f);
                g.DrawLine(p, 9.4f, 16.4f, 14.6f, 16.4f); g.DrawLine(p, 10f, 19f, 14f, 19f);
                break;

            case IconId.Link: // 2 mắt xích chéo
                g.DrawArc(p, 3f, 10f, 8.6f, 8.6f, 45, 180);
                g.DrawArc(p, 12.4f, 5.4f, 8.6f, 8.6f, 225, 180);
                g.DrawLine(p, 9f, 15f, 15f, 9f);
                break;

            case IconId.Clock:
                g.DrawArc(p, 3.5f, 3.5f, 17f, 17f, 0, 360);
                g.DrawLines(p, P(12, 7, 12, 12.6, 16, 14.6));
                break;

            case IconId.FactCheck: // tài liệu + tích
                g.DrawLines(p, P(5, 3.5, 14, 3.5, 19, 8.5, 19, 20.5, 5, 20.5, 5, 3.5));
                g.DrawLines(p, P(14, 3.5, 14, 8.5, 19, 8.5));
                g.DrawLines(p, P(8, 14.6, 10.2, 17, 15.6, 11.6));
                break;

            case IconId.Tune: // 3 thanh trượt
                g.DrawLine(p, 4f, 7f, 20f, 7f); g.FillEllipse(b, 9f, 5f, 4f, 4f);
                g.DrawLine(p, 4f, 12f, 20f, 12f); g.FillEllipse(b, 14f, 10f, 4f, 4f);
                g.DrawLine(p, 4f, 17f, 20f, 17f); g.FillEllipse(b, 7f, 15f, 4f, 4f);
                break;

            case IconId.Chart: // cột biểu đồ
                g.DrawLine(p, 4f, 20.5f, 20.5f, 20.5f);
                g.FillRectangle(b, 6f, 13f, 3.4f, 7f); g.FillRectangle(b, 11f, 8.5f, 3.4f, 11.5f); g.FillRectangle(b, 16f, 4.5f, 3.4f, 15.5f);
                break;

            case IconId.MenuOpen: // panel + mũi tên thu gọn
                g.DrawLines(p, P(3.5, 4, 3.5, 20, 20.5, 20, 20.5, 4, 3.5, 4));
                g.DrawLine(p, 9.5f, 4f, 9.5f, 20f);
                g.DrawLines(p, P(16, 9, 13, 12, 16, 15));
                break;

            case IconId.Doc:
                g.DrawLines(p, P(6, 3.5, 14.5, 3.5, 19, 8, 19, 20.5, 6, 20.5, 6, 3.5));
                g.DrawLines(p, P(14.5, 3.5, 14.5, 8, 19, 8));
                g.DrawLine(p, 9f, 12f, 16f, 12f); g.DrawLine(p, 9f, 15.5f, 16f, 15.5f);
                break;

            case IconId.Bolt:
                g.FillPolygon(b, P(13, 2.5, 5.5, 13.5, 10.6, 13.5, 9.6, 21.5, 18.5, 9.8, 13.2, 9.8));
                break;

            case IconId.Fire: // ngọn lửa
                g.FillPolygon(b, P(12, 2.8, 15.2, 8, 17.2, 6.4, 18.6, 12.6, 18.6, 14.4, 12, 21.2, 5.4, 14.4, 5.4, 12, 8.4, 6.8, 10.4, 8.4));
                break;

            case IconId.Shield:
                g.DrawCurve(p, P(12, 3, 5, 5.4, 5, 11, 6.2, 16.4, 12, 21, 17.8, 16.4, 19, 11, 19, 5.4, 12, 3), 0.2f);
                g.DrawLines(p, P(8.6, 11.4, 11, 14, 15.6, 9));
                break;

            case IconId.Eye:
                g.DrawCurve(p, P(2.5, 12, 7, 6.4, 17, 6.4, 21.5, 12, 17, 17.6, 7, 17.6, 2.5, 12), 0.4f);
                g.DrawArc(p, 9.4f, 9.4f, 5.2f, 5.2f, 0, 360);
                break;

            case IconId.Copy:
                g.DrawLines(p, P(8.5, 8.5, 20, 8.5, 20, 20, 8.5, 20, 8.5, 8.5));
                g.DrawCurve(p, P(15.5, 8.5, 15.5, 4, 13.5, 4, 4, 4, 4, 15.5, 8.5, 15.5), 0.1f);
                break;

            case IconId.ArrowRight:
                g.DrawLine(p, 4f, 12f, 19f, 12f);
                g.DrawLines(p, P(13.5, 6.5, 19.5, 12, 13.5, 17.5));
                break;

            case IconId.Grad: // mũ tốt nghiệp
                g.FillPolygon(b, P(12, 4, 22, 8.6, 12, 13.2, 2, 8.6));
                g.DrawCurve(p, P(6.4, 10.8, 6.4, 15.6, 12, 17.8, 17.6, 15.6, 17.6, 10.8), 0.2f);
                g.DrawLine(p, 19.6f, 10f, 19.6f, 15.6f);
                break;

            case IconId.Award: // huy chương
                g.DrawArc(p, 7.4f, 3.4f, 9.2f, 9.2f, 0, 360);
                g.FillPolygon(b, P(8.2, 11.6, 6, 21, 12, 17.6, 18, 21, 15.8, 11.6));
                break;

            case IconId.Keyboard:
                g.DrawLines(p, P(2.5, 6.5, 21.5, 6.5, 21.5, 17.5, 2.5, 17.5, 2.5, 6.5));
                g.DrawLine(p, 6f, 10f, 6.01f, 10f); g.DrawLine(p, 9.4f, 10f, 9.41f, 10f); g.DrawLine(p, 12.8f, 10f, 12.81f, 10f); g.DrawLine(p, 16.2f, 10f, 16.21f, 10f); g.DrawLine(p, 19.6f, 10f, 19.61f, 10f);
                g.DrawLine(p, 7f, 14.4f, 17f, 14.4f);
                break;

            case IconId.Grid:
                g.FillRectangle(b, 4f, 4f, 7f, 7f); g.FillRectangle(b, 13f, 4f, 7f, 7f);
                g.FillRectangle(b, 4f, 13f, 7f, 7f); g.FillRectangle(b, 13f, 13f, 7f, 7f);
                break;

            case IconId.Star:
                g.FillPolygon(b, P(12, 3, 14.6, 8.8, 21, 9.5, 16.2, 13.8, 17.6, 20.2, 12, 16.9, 6.4, 20.2, 7.8, 13.8, 3, 9.5, 9.4, 8.8));
                break;

            case IconId.Lock: // ổ khóa
                g.DrawArc(p, 8f, 3.5f, 8f, 7.5f, 180, 180);
                g.DrawLines(p, P(5.5, 11, 5.5, 20, 18.5, 20, 18.5, 11, 5.5, 11));
                g.FillEllipse(b, 10.8f, 13.8f, 2.4f, 2.4f);
                g.DrawLine(p, 12f, 15.6f, 12f, 17.6f);
                break;

            case IconId.Badge: // thẻ nhân diện
                g.DrawLines(p, P(4, 5.5, 20, 5.5, 20, 19.5, 4, 19.5, 4, 5.5));
                g.DrawLine(p, 4f, 9.5f, 20f, 9.5f);
                g.DrawArc(p, 7.4f, 11.8f, 4.6f, 4.6f, 0, 360);
                g.DrawCurve(p, P(6.2, 17.6, 7.6, 15.4, 11.8, 15.2, 13.2, 17.6), 0.4f);
                g.DrawLine(p, 15.4f, 13f, 18f, 13f); g.DrawLine(p, 15.4f, 16f, 18f, 16f);
                break;

            case IconId.Pencil: // bút chỉnh sửa (edit_document)
                g.DrawLines(p, P(14.2, 4.8, 19.2, 9.8, 8.6, 20.4, 3.2, 20.4, 3.2, 15.2, 14.2, 4.8));
                g.DrawLine(p, 12.4f, 6.6f, 17.4f, 11.6f);
                break;

            case IconId.Share: // chia sẻ 3 điểm nối
                g.DrawArc(p, 3.4f, 9.6f, 4.8f, 4.8f, 0, 360);
                g.DrawArc(p, 15.8f, 3.6f, 4.8f, 4.8f, 0, 360);
                g.DrawArc(p, 15.8f, 15.6f, 4.8f, 4.8f, 0, 360);
                g.DrawLine(p, 8f, 10.8f, 16f, 6.6f);
                g.DrawLine(p, 8f, 13.2f, 16f, 17.4f);
                break;

            case IconId.FilePdf: // tài liệu PDF (picture_as_pdf)
                g.DrawLines(p, P(6, 3, 14, 3, 18, 7, 18, 21, 6, 21, 6, 3));
                g.DrawLines(p, P(14, 3, 14, 7, 18, 7));
                g.DrawLine(p, 8.6f, 12f, 15.4f, 12f);
                g.DrawLine(p, 8.6f, 15f, 13.2f, 15f);
                break;

            case IconId.ZoomIn: // kính lúp +
                g.DrawArc(p, 3.6f, 3.6f, 10.8f, 10.8f, 0, 360);
                g.DrawLine(p, 13.8f, 13.8f, 20.4f, 20.4f);
                g.DrawLine(p, 6f, 9f, 12f, 9f); g.DrawLine(p, 9f, 6f, 9f, 12f);
                break;

            case IconId.ZoomOut: // kính lúp −
                g.DrawArc(p, 3.6f, 3.6f, 10.8f, 10.8f, 0, 360);
                g.DrawLine(p, 13.8f, 13.8f, 20.4f, 20.4f);
                g.DrawLine(p, 6f, 9f, 12f, 9f);
                break;

            case IconId.Expand: // toàn màn hình (4 góc)
                g.DrawLines(p, P(3.5, 9, 3.5, 3.5, 9, 3.5));
                g.DrawLines(p, P(15, 3.5, 20.5, 3.5, 20.5, 9));
                g.DrawLines(p, P(20.5, 15, 20.5, 20.5, 15, 20.5));
                g.DrawLines(p, P(9, 20.5, 3.5, 20.5, 3.5, 15));
                break;

            case IconId.Wallet: // ví giải ngân
                g.DrawLines(p, P(3.5, 7, 20.5, 7, 20.5, 19, 3.5, 19, 3.5, 7));
                g.DrawLines(p, P(3.5, 7, 6, 4, 17, 4, 20.5, 7));
                g.FillEllipse(b, 15.4f, 11.6f, 2.6f, 2.6f);
                break;

            case IconId.TrendUp: // tăng trưởng trích dẫn
                g.DrawLines(p, P(3, 17, 9.2, 10.8, 13.2, 14.8, 21, 7));
                g.DrawLines(p, P(15.6, 7, 21, 7, 21, 12.4));
                break;

            case IconId.Mail: // thư tác giả liên hệ
                g.DrawLines(p, P(3, 5.5, 21, 5.5, 21, 18.5, 3, 18.5, 3, 5.5));
                g.DrawLines(p, P(3.6, 6.4, 12, 13, 20.4, 6.4));
                break;

            case IconId.Database: // metadata (CSDL)
                g.DrawArc(p, 5f, 3.6f, 14f, 4.8f, 0, 360);
                g.DrawArc(p, 5f, 15.6f, 14f, 4.8f, 0, 180);
                g.DrawLine(p, 5f, 6f, 5f, 18f); g.DrawLine(p, 19f, 6f, 19f, 18f);
                g.DrawArc(p, 5f, 9.6f, 14f, 4.8f, 0, 180);
                break;

            case IconId.CheckCircle: // tròn + tích xác thực
                g.DrawArc(p, 3.6f, 3.6f, 16.8f, 16.8f, 0, 360);
                g.DrawLines(p, P(7.6, 12.2, 10.6, 15.2, 16.4, 9));
                break;

            default: break; // IconId.None
        }
    }

    /// <summary>Mảng điểm PointF[] cho DrawLines / DrawCurve / FillPolygon (cặp x,y — đơn vị 24px).</summary>
    private static PointF[] P(params double[] v)
    {
        var pts = new PointF[v.Length / 2];
        for (int i = 0; i < pts.Length; i++)
            pts[i] = new PointF((float)v[2 * i], (float)v[2 * i + 1]);
        return pts;
    }
}
