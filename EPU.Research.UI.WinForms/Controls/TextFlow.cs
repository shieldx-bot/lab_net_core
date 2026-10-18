using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Text;
using EPU.Research.UI.WinForms.Theme;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Bộ gõ văn bản đa dòng cho các khối nội dung dài của Màn hình 4 (abstract,
/// preview bản thảo, banner giải ngân...). Gfx.String chỉ vẽ 1 dòng không wrap,
/// nên mọi chỗ cần "chữ chạy nhiều dòng" đều đi qua TextFlow:
///   • Wrap(g, text, font, width) → danh sách dòng (ngắt tại khoảng trắng).
///   • ParseRich / DrawRich: hỗ trợ cú pháp **in đậm** trong chuỗi để nhấn
///     số liệu ("4.8 milliseconds", "99.42%") đúng như thiết kế HTML gốc.
/// </summary>
public static class TextFlow
{
    /// <summary>Ngắt văn bản thành các dòng vừa bề rộng cho trước.</summary>
    public static List<string> Wrap(Graphics g, string text, Font font, int maxWidth)
    {
        var lines = new List<string>();
        if (string.IsNullOrEmpty(text)) return lines;

        foreach (var paragraph in text.Split('\n'))
        {
            var words = paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0) { lines.Add(string.Empty); continue; }

            string current = string.Empty;
            foreach (var word in words)
            {
                string candidate = current.Length == 0 ? word : current + " " + word;
                float w = Gfx.Measure(g, candidate, font).Width;
                if (w <= maxWidth)
                {
                    current = candidate;
                }
                else
                {
                    if (current.Length > 0) lines.Add(current);
                    // Từ đơn dài hơn maxWidth: cắt cứng theo ký tự
                    if (Gfx.Measure(g, word, font).Width > maxWidth)
                    {
                        string chunk = string.Empty;
                        foreach (var ch in word)
                        {
                            if (Gfx.Measure(g, chunk + ch, font).Width > maxWidth && chunk.Length > 0)
                            {
                                lines.Add(chunk);
                                chunk = ch.ToString();
                            }
                            else chunk += ch;
                        }
                        current = chunk;
                    }
                    else current = word;
                }
            }
            if (current.Length > 0) lines.Add(current);
        }
        return lines;
    }

    /// <summary>Chiều cao vùng chữ khi đã wrap: lines * lineHeight.</summary>
    public static int HeightOf(int lineCount, int lineHeight) => lineCount * lineHeight;

    /// <summary>
    /// Vẽ văn bản đơn sắc tự wrap trong hộp cho trước (mỗi dòng 17px) —
    /// tiện cho các mô tả ngắn trong thẻ của Màn hình 5.
    /// </summary>
    public static void DrawSimple(Graphics g, string text, Font font, Color color, Rectangle box)
    {
        var lines = Wrap(g, text, font, box.Width);
        int y = box.Y;
        foreach (var line in lines)
        {
            if (y + 17 > box.Bottom) break;
            Gfx.String(g, line, font, color, new Rectangle(box.X, y, box.Width, 17), StringAlignment.Near);
            y += 17;
        }
    }

    // ----------------------------------------------------------------------
    // Rich text: hỗ trợ **đậm** (phần nhấn màu accent của thiết kế)
    // ----------------------------------------------------------------------
    public readonly struct RichRun
    {
        public RichRun(string text, bool bold) { Text = text; Bold = bold; }
        public string Text { get; }
        public bool Bold { get; }
    }

    /// <summary>"**Abstract:** The growing..." → [(đậm,"Abstract:"), (thường," The growing...")].</summary>
    public static List<RichRun> ParseRich(string text)
    {
        var runs = new List<RichRun>();
        if (string.IsNullOrEmpty(text)) return runs;

        var segments = text.Split("**");
        for (int i = 0; i < segments.Length; i++)
        {
            if (segments[i].Length == 0) continue;
            runs.Add(new RichRun(segments[i], bold: i % 2 == 1));
        }
        return runs;
    }

    /// <summary>
    /// Vẽ rich text wrap theo bề rộng. Trả về tổng chiều cao đã dùng (px).
    /// Run in đậm dùng fontBold + màu emphasis; còn lại font thường + màu body.
    /// </summary>
    public static int DrawRich(
        Graphics g,
        string text,
        Font bodyFont, Font boldFont,
        Color bodyColor, Color emphasisColor,
        Rectangle box,
        int lineHeight,
        bool justify = false)
    {
        var runs = ParseRich(text);

        // 1. Tách run thành từ để wrap liền mạch giữa các run
        var words = new List<(string Text, bool Bold, string Trail)>();
        foreach (var run in runs)
        {
            var parts = run.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                bool trail = i == parts.Length - 1;
                words.Add((parts[i], run.Bold, trail && run.Text.EndsWith(' ') ? " " : ""));
            }
        }

        // 2. Gom dòng greedy
        var lines = new List<List<(string Text, bool Bold, string Trail)>>();
        var line = new List<(string, bool, string)>();
        float x = 0;
        foreach (var word in words)
        {
            var f = word.Bold ? boldFont : bodyFont;
            float w = Gfx.Measure(g, word.Text + (word.Trail.Length > 0 ? "" : " "), f).Width;
            if (x + w > box.Width && line.Count > 0)
            {
                lines.Add(line);
                line = new List<(string, bool, string)>();
                x = 0;
            }
            line.Add(word);
            x += w;
        }
        if (line.Count > 0) lines.Add(line);

        // 3. Vẽ từng dòng (justify: dãn khoảng cách từ cuối dòng)
        float y = box.Y;
        using var brushBody = new SolidBrush(bodyColor);
        using var brushEmph = new SolidBrush(emphasisColor);
        using var fmt = new StringFormat(StringFormat.GenericTypographic)
        {
            FormatFlags = StringFormatFlags.NoWrap,
            Trimming = StringTrimming.None
        };

        for (int li = 0; li < lines.Count; li++)
        {
            var l = lines[li];
            float totalW = 0;
            foreach (var (t, bold, _) in l)
                totalW += Gfx.Measure(g, t + " ", bold ? boldFont : bodyFont).Width;

            bool stretch = justify && li < lines.Count - 1 && l.Count > 1 && box.Width > totalW;
            float gap = stretch ? (box.Width - totalW) / (l.Count - 1) : 0f;
            float cx = box.X;

            foreach (var (t, bold, trail) in l)
            {
                var f = bold ? boldFont : bodyFont;
                using var b = bold ? new SolidBrush(emphasisColor) : (SolidBrush)brushBody.Clone();
                g.DrawString(t, f, b, new PointF(cx, y), fmt);
                cx += Gfx.Measure(g, t + " ", f).Width + (trail.Length > 0 ? 0 : gap);
            }
            y += lineHeight;
        }

        return (int)(y - box.Y);
    }

    /// <summary>Đo chiều cao rich text mà không vẽ (dùng trong ComputeHeight).</summary>
    public static int MeasureRich(Graphics g, string text, Font bodyFont, Font boldFont, int maxWidth, int lineHeight)
    {
        var ghost = new Bitmap(1, 1);
        using var gg = Graphics.FromImage(ghost);
        return DrawRich(gg, text, bodyFont, boldFont, Color.Black, Color.Black,
            new Rectangle(0, 0, Math.Max(1, maxWidth), int.MaxValue / 2), lineHeight);
    }

    /// <summary>Vẽ watermark xoay nghiêng (EPU ARCHIVE VERIFIED) trên trang xem trước.</summary>
    public static void DrawWatermark(Graphics g, string text, Font font, Color color, Rectangle canvas)
    {
        var state = g.Save();
        try
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.TranslateTransform(canvas.X + canvas.Width / 2f, canvas.Y + canvas.Height / 2f);
            g.RotateTransform(-30f);
            var sz = Gfx.Measure(g, text, font);
            using var b = new SolidBrush(Color.FromArgb(14, color));
            var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(text, font, b, new PointF(0, 0), fmt);
        }
        finally { g.Restore(state); }
    }
}
