using System.Drawing;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Theme;
using static EPU.Research.UI.WinForms.Theme.EpuTheme;
using static EPU.Research.UI.WinForms.Theme.EpuFonts;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>Khung thẻ trắng bo góc có viền — dùng chung cho các trang Xếp hạng, Báo cáo, Người dùng, Nhập bài.</summary>
public class CardPanel : EpuPanel
{
    public CardPanel()
    {
        BackColor = Card;
        Padding = new Padding(16);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        Gfx.DrawRR(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), RadiusCard, Border);
    }
}

/// <summary>Hàm dựng control dùng chung để các trang mới gọn và đồng bộ giao diện.</summary>
public static class PageKit
{
    /// <summary>Tiêu đề trang (H2) + mô tả, đặt Dock Top.</summary>
    public static Panel Header(string title, string subtitle)
    {
        var p = new EpuPanel { Dock = DockStyle.Top, Height = 64 };
        p.Controls.Add(new Label { Text = subtitle, Font = Body, ForeColor = TextSecond, AutoSize = true, Location = new Point(0, 36) });
        p.Controls.Add(new Label { Text = title, Font = H2, ForeColor = Primary, AutoSize = true, Location = new Point(0, 4) });
        return p;
    }

    public static Label Text(string text, Font? font = null, Color? color = null) =>
        new() { Text = text, Font = font ?? Small, ForeColor = color ?? TextSecond, AutoSize = true, Margin = new Padding(0, 8, 6, 0) };

    public static FlatButton Button(string text, bool primary = false, int width = 130, IconId icon = IconId.None) => new()
    {
        Text = text, Width = width, Icon = icon,
        Fill = primary ? Secondary : Card,
        HoverFill = primary ? SecondaryHover : null,
        TextColor = primary ? Color.White : TextPrimary,
        BorderColor = primary ? null : BorderStrong,
        TextFont = SmallBd,
        Margin = new Padding(0, 0, 8, 0)
    };

    public static ComboBox Combo(int width, params object[] items)
    {
        var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = width, Font = Body, Margin = new Padding(0, 2, 12, 0) };
        c.Items.AddRange(items);
        if (c.Items.Count > 0) c.SelectedIndex = 0;
        return c;
    }

    /// <summary>Hàng công cụ ngang (Dock Top) chứa nhãn, combo, nút.</summary>
    public static FlowLayoutPanel Toolbar(params Control[] items)
    {
        var f = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, WrapContents = false, BackColor = Surface, Padding = new Padding(0, 4, 0, 0) };
        f.Controls.AddRange(items);
        return f;
    }

    /// <summary>DataGridView chỉ đọc, phẳng, theo bảng màu EPU.</summary>
    public static DataGridView Grid()
    {
        var g = new DataGridView
        {
            Dock = DockStyle.Fill,
            BackgroundColor = Card,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            GridColor = Border,
            RowHeadersVisible = false,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            ReadOnly = true,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            ColumnHeadersHeight = 36,
            EnableHeadersVisualStyles = false,
            Font = Body
        };
        g.RowTemplate.Height = 34;
        g.ColumnHeadersDefaultCellStyle.BackColor = SurfaceLow;
        g.ColumnHeadersDefaultCellStyle.ForeColor = TextSecond;
        g.ColumnHeadersDefaultCellStyle.Font = SmallBd;
        g.ColumnHeadersDefaultCellStyle.SelectionBackColor = SurfaceLow;
        g.DefaultCellStyle.SelectionBackColor = InfoTint;
        g.DefaultCellStyle.SelectionForeColor = TextPrimary;
        g.DefaultCellStyle.ForeColor = TextBody;
        g.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
        return g;
    }

    /// <summary>Thêm cột chữ; weight = tỉ lệ độ rộng, align phải cho số.</summary>
    public static DataGridViewTextBoxColumn Col(this DataGridView g, string header, float weight = 100, bool number = false)
    {
        var c = new DataGridViewTextBoxColumn { HeaderText = header, FillWeight = weight, SortMode = DataGridViewColumnSortMode.NotSortable };
        if (number) c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        g.Columns.Add(c);
        return c;
    }

    /// <summary>
    /// Gọi cuối constructor của trang: cho các control con được dock theo đúng thứ tự đã Add
    /// (WinForms mặc định dock control thêm sau cùng trước), và tắt mnemonic để Label hiện ký tự '&amp;'.
    /// </summary>
    public static void FinishLayout(Control page)
    {
        foreach (Control c in page.Controls.Cast<Control>().ToList()) c.BringToFront();
        DisableMnemonics(page);
    }

    private static void DisableMnemonics(Control root)
    {
        foreach (Control c in root.Controls)
        {
            if (c is Label l) l.UseMnemonic = false;
            DisableMnemonics(c);
        }
    }

    /// <summary>Lề chuẩn cho vùng nội dung trang.</summary>
    public static readonly Padding PagePadding = new(ContentPad, 16, ContentPad, 16);
}
