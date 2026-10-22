using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Theme;

namespace EPU.Research.UI.WinForms.Controls;

public class NotificationsFeedbackControl : UserControl, INavigatable
{
    private ComboBox _cboCategory = null!;
    private ComboBox _cboStatus = null!;
    private FlowLayoutPanel _listPanel = null!;
    private Panel _detailPanel = null!;

    private Label _lblDetailTitle = null!;
    private Label _lblDetailMeta = null!;
    private TextBox _txtDetailContent = null!;
    private FlowLayoutPanel _threadPanel = null!;
    private TextBox _txtReply = null!;
    private Button _btnSendReply = null!;

    private NotificationItem? _selectedNotification;

    /// <summary>Gợi ý trạng thái cho StatusBar của HomeForm.</summary>
    public event EventHandler<string>? StatusHint;

    private readonly List<NotificationItem> _notifications = new()
    {
        new NotificationItem
        {
            Id = 1,
            Title = "Yêu cầu chỉnh sửa minh chứng bài viết PUB-2026-089",
            Category = "Thẩm định bài báo",
            Sender = "Hội đồng NCKH - Khoa CNTT",
            Timestamp = "2026-03-28 14:30",
            IsUnread = true,
            Content = "Bài báo 'High-Performance Grid Scheduling using Deep Reinforcement Learning' cần bổ sung minh chứng chỉ số H-index của Hội nghị và đính kèm bản sao hóa đơn lệ phí đăng bài theo QĐ 412.",
            Thread = new List<FeedbackReply>
            {
                new() { Sender = "TS. Hoàng Minh Trí (Thẩm định viên L1)", Time = "2026-03-28 14:30", Message = "Kính gửi nhóm tác giả, vui lòng cập nhật lại minh chứng trang bìa và biên lai lệ phí trước ngày 05/04/2026." },
                new() { Sender = "Bạn (Tác giả chính)", Time = "2026-03-29 09:15", Message = "Dạ em đã tải bổ sung hóa đơn và file xác nhận chỉ số hội nghị lên mục Tài liệu bổ sung, kính nhờ Thầy kiểm tra lại ạ." }
            }
        },
        new NotificationItem
        {
            Id = 2,
            Title = "Chúc mừng: Đề tài cấp Bộ 'Hệ thống giám sát lưới điện vi mô' được nghiệm thu Xuất sắc",
            Category = "Đề tài NCKH",
            Sender = "Phòng Quản lý KH&CN",
            Timestamp = "2026-03-27 10:00",
            IsUnread = true,
            Content = "Hội đồng nghiệm thu cấp Bộ đã hoàn tất đánh giá và chấm điểm Đề tài mã số B2025-EPU-01 đạt kết quả Xuất sắc (94.5/100). Đề nghị Chủ nhiệm đề tài gửi bản cứng thuyết minh lưu chiểu tại Thư viện.",
            Thread = new List<FeedbackReply>
            {
                new() { Sender = "Phòng Quản lý KH&CN", Time = "2026-03-27 10:00", Message = "Thông báo quyết định công nhận kết quả nghiệm thu đề tài cấp Bộ năm 2025." }
            }
        },
        new NotificationItem
        {
            Id = 3,
            Title = "Nhắc nhở: Hạn nộp Hồ sơ Đăng ký Đề tài NCKH Trọng điểm năm học 2026 - 2027",
            Category = "Hệ thống",
            Sender = "Hội đồng Khoa học Trường",
            Timestamp = "2026-03-25 08:00",
            IsUnread = false,
            Content = "Thời hạn đóng cổng nhận thuyết minh Đề tài NCKH cấp Trường trọng điểm là 17h00 ngày 15/04/2026. Các giảng viên vui lòng hoàn tất biểu mẫu BM-NCKH-01 qua phân hệ Đề tài & Dự án.",
            Thread = new List<FeedbackReply>()
        },
        new NotificationItem
        {
            Id = 4,
            Title = "Yêu cầu kết nối hướng dẫn đề tài NCKH từ SV. Trần Thu Trang",
            Category = "Cổng GV & SV",
            Sender = "Trần Thu Trang (Lớp D16-CNTT1)",
            Timestamp = "2026-03-22 16:45",
            IsUnread = false,
            Content = "Em chào Thầy, nhóm em rất quan tâm đến hướng nghiên cứu 'Phát hiện bất thường mạng SCADA' của Lab. Em xin phép gửi đề xuất nguyện vọng tham gia đề tài cùng Thầy ạ.",
            Thread = new List<FeedbackReply>
            {
                new() { Sender = "Trần Thu Trang", Time = "2026-03-22 16:45", Message = "Em đã đính kèm bảng điểm và CV nhóm qua cổng kết nối." }
            }
        },
        new NotificationItem
        {
            Id = 5,
            Title = "Cảnh báo chỉ tiêu giờ NCKH học kỳ II năm học 2025 - 2026",
            Category = "Giờ NCKH",
            Sender = "Hệ thống tự động",
            Timestamp = "2026-03-15 11:20",
            IsUnread = false,
            Content = "Hiện tại bạn đã đạt 280/350 giờ NCKH định mức (80%). Vui lòng kiểm tra và hoàn thành nghiệm thu các bài báo đang chờ thẩm định để ghi nhận đủ giờ chuẩn trước 30/06.",
            Thread = new List<FeedbackReply>()
        }
    };

    public NotificationsFeedbackControl()
    {
        DoubleBuffered = true;
        Dock = DockStyle.Fill;
        BackColor = EpuTheme.Background;
        BuildUi();
        ApplyFilter();
    }

    public void OnNavigatedTo(object? parameter = null)
    {
        ApplyFilter();
    }

    private void BuildUi()
    {
        var mainLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 2,
            BackColor = Color.Transparent,
            Padding = new Padding(24, 20, 24, 24)
        };
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45f));
        mainLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55f));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 70f));
        mainLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

        // Header panel
        var header = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 10) };
        var lblTitle = new Label
        {
            Text = "Thông báo & Phản hồi thẩm định",
            Font = EpuFonts.H2,
            ForeColor = EpuTheme.TextPrimary,
            AutoSize = true,
            Location = new Point(0, 4)
        };
        var lblSub = new Label
        {
            Text = "Trao đổi 2 chiều giữa Tác giả, Hội đồng Thẩm định & Phòng QL KH&CN",
            Font = EpuFonts.Caption,
            ForeColor = EpuTheme.TextSecondary,
            AutoSize = true,
            Location = new Point(0, 34)
        };
        header.Controls.AddRange(new Control[] { lblTitle, lblSub });
        mainLayout.SetColumnSpan(header, 2);
        mainLayout.Controls.Add(header, 0, 0);

        // Left Container (Filter + List)
        var leftContainer = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 12, 0) };

        var filterBar = new Panel { Dock = DockStyle.Top, Height = 40 };
        _cboCategory = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = EpuFonts.Body,
            Width = 160,
            Location = new Point(0, 4)
        };
        _cboCategory.Items.AddRange(new object[] { "Tất cả danh mục", "Thẩm định bài báo", "Đề tài NCKH", "Cổng GV & SV", "Giờ NCKH", "Hệ thống" });
        _cboCategory.SelectedIndex = 0;
        _cboCategory.SelectedIndexChanged += (s, e) => ApplyFilter();

        _cboStatus = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = EpuFonts.Body,
            Width = 130,
            Location = new Point(170, 4)
        };
        _cboStatus.Items.AddRange(new object[] { "Tất cả trạng thái", "Chưa đọc", "Đã đọc" });
        _cboStatus.SelectedIndex = 0;
        _cboStatus.SelectedIndexChanged += (s, e) => ApplyFilter();

        var btnMarkAllRead = new Button
        {
            Text = "Đánh dấu tất cả đã đọc",
            Font = EpuFonts.Caption,
            ForeColor = EpuTheme.Primary,
            FlatStyle = FlatStyle.Flat,
            Height = 28,
            Width = 150,
            Location = new Point(310, 4),
            Cursor = Cursors.Hand
        };
        btnMarkAllRead.FlatAppearance.BorderSize = 0;
        btnMarkAllRead.Click += (s, e) =>
        {
            foreach (var n in _notifications) n.IsUnread = false;
            ApplyFilter();
            StatusHint?.Invoke(this, "Đã đánh dấu toàn bộ thông báo là đã đọc — FR-NOTIF-01");
        };

        filterBar.Controls.AddRange(new Control[] { _cboCategory, _cboStatus, btnMarkAllRead });

        _listPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Color.Transparent
        };

        leftContainer.Controls.Add(_listPanel);
        leftContainer.Controls.Add(filterBar);
        mainLayout.Controls.Add(leftContainer, 0, 1);

        // Right Container (Detail & Reply Thread)
        _detailPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = EpuTheme.Card,
            Padding = new Padding(20),
            Margin = new Padding(12, 0, 0, 0)
        };
        _detailPanel.Paint += (s, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Gfx.DrawRR(e.Graphics, new Rectangle(0, 0, _detailPanel.Width - 1, _detailPanel.Height - 1), 8, EpuTheme.Border, 1f);
        };

        BuildDetailSection();
        mainLayout.Controls.Add(_detailPanel, 1, 1);

        Controls.Add(mainLayout);
    }

    private void BuildDetailSection()
    {
        _lblDetailTitle = new Label
        {
            Dock = DockStyle.Top,
            Font = EpuFonts.H3,
            ForeColor = EpuTheme.TextPrimary,
            Height = 44,
            Text = "Chọn một thông báo để xem chi tiết và trao đổi phản hồi"
        };

        _lblDetailMeta = new Label
        {
            Dock = DockStyle.Top,
            Font = EpuFonts.Caption,
            ForeColor = EpuTheme.TextSecondary,
            Height = 24
        };

        _txtDetailContent = new TextBox
        {
            Dock = DockStyle.Top,
            Multiline = true,
            ReadOnly = true,
            BackColor = EpuTheme.SurfaceAlt,
            ForeColor = EpuTheme.TextPrimary,
            BorderStyle = BorderStyle.None,
            Font = EpuFonts.Body,
            Height = 80,
            Margin = new Padding(0, 8, 0, 12)
        };

        var threadContainer = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 12, 0, 0) };

        var lblThreadHeader = new Label
        {
            Text = "Chuỗi trao đổi & Phản hồi (Feedback Loop)",
            Font = EpuFonts.BodyMedium,
            ForeColor = EpuTheme.Primary,
            Dock = DockStyle.Top,
            Height = 26
        };

        _threadPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 6, 10, 6)
        };

        var replyBox = new Panel { Dock = DockStyle.Bottom, Height = 76, Padding = new Padding(0, 8, 0, 8) };
        _btnSendReply = new Button
        {
            Text = "Gửi",
            Font = EpuFonts.Button,
            BackColor = EpuTheme.Primary,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Dock = DockStyle.Right,
            Width = 90,
            Cursor = Cursors.Hand
        };
        _btnSendReply.FlatAppearance.BorderSize = 0;
        _btnSendReply.Click += BtnSendReply_Click;

        var replyTextHolder = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 10, 0) };
        _txtReply = new TextBox
        {
            Multiline = true,
            Font = EpuFonts.Body,
            Dock = DockStyle.Fill,
            PlaceholderText = "Nhập câu trả lời hoặc giải trình gửi Hội đồng thẩm định..."
        };
        replyTextHolder.Controls.Add(_txtReply);

        replyBox.Controls.AddRange(new Control[] { replyTextHolder, _btnSendReply });

        threadContainer.Controls.Add(_threadPanel);
        threadContainer.Controls.Add(lblThreadHeader);
        threadContainer.Controls.Add(replyBox);

        _detailPanel.Controls.Add(threadContainer);
        _detailPanel.Controls.Add(_txtDetailContent);
        _detailPanel.Controls.Add(_lblDetailMeta);
        _detailPanel.Controls.Add(_lblDetailTitle);
        _threadPanel.Resize += (s, e) =>
        {
            if (_selectedNotification != null)
                RenderThread(_selectedNotification.Thread);
        };
    }

    private void ApplyFilter()
    {
        _listPanel.SuspendLayout();
        _listPanel.Controls.Clear();

        var cat = _cboCategory.SelectedItem?.ToString() ?? "Tất cả danh mục";
        var status = _cboStatus.SelectedItem?.ToString() ?? "Tất cả trạng thái";

        var filtered = _notifications.AsEnumerable();
        if (cat != "Tất cả danh mục") filtered = filtered.Where(x => x.Category == cat);
        if (status == "Chưa đọc") filtered = filtered.Where(x => x.IsUnread);
        if (status == "Đã đọc") filtered = filtered.Where(x => !x.IsUnread);

        var list = filtered.ToList();
        int cardWidth = Math.Max(380, _listPanel.ClientSize.Width - 24);

        foreach (var item in list)
        {
            var card = CreateNotificationCard(item, cardWidth);
            _listPanel.Controls.Add(card);
        }

        _listPanel.ResumeLayout();

        if (list.Count > 0 && (_selectedNotification == null || !list.Contains(_selectedNotification)))
        {
            SelectNotification(list[0]);
        }
    }

    private Control CreateNotificationCard(NotificationItem item, int width)
    {
        var pnl = new Panel
        {
            Width = width,
            Height = 78,
            BackColor = item == _selectedNotification ? EpuTheme.PrimaryLight : EpuTheme.Card,
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 0, 0, 8)
        };

        pnl.Paint += (s, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var color = item == _selectedNotification ? EpuTheme.Primary : EpuTheme.Border;
            float widthPen = item == _selectedNotification ? 1.5f : 1f;
            Gfx.DrawRR(e.Graphics, new Rectangle(0, 0, pnl.Width - 1, pnl.Height - 1), 6, color, widthPen);

            if (item.IsUnread)
            {
                using var brush = new SolidBrush(EpuTheme.Secondary);
                e.Graphics.FillEllipse(brush, 8, 12, 8, 8);
            }
        };

        var lblCat = new Label
        {
            Text = $"[{item.Category}] - {item.Sender}",
            Font = EpuFonts.Caption,
            ForeColor = EpuTheme.TextSecondary,
            Location = new Point(22, 8),
            AutoSize = true
        };

        var lblTitle = new Label
        {
            Text = item.Title,
            Font = item.IsUnread ? EpuFonts.BodyMedium : EpuFonts.Body,
            ForeColor = item.IsUnread ? EpuTheme.TextPrimary : EpuTheme.TextSecondary,
            Location = new Point(22, 28),
            Width = width - 36,
            Height = 24,
            AutoEllipsis = true
        };

        var lblTime = new Label
        {
            Text = item.Timestamp,
            Font = EpuFonts.Caption,
            ForeColor = EpuTheme.TextHint,
            Location = new Point(22, 52),
            AutoSize = true
        };

        pnl.Controls.AddRange(new Control[] { lblCat, lblTitle, lblTime });

        void OnClick(object? sender, EventArgs e) => SelectNotification(item);
        pnl.Click += OnClick;
        lblCat.Click += OnClick;
        lblTitle.Click += OnClick;
        lblTime.Click += OnClick;

        return pnl;
    }

    private void SelectNotification(NotificationItem item)
    {
        _selectedNotification = item;
        item.IsUnread = false;

        _lblDetailTitle.Text = item.Title;
        _lblDetailMeta.Text = $"Từ: {item.Sender} | Phân loại: {item.Category} | Thời gian: {item.Timestamp}";
        _txtDetailContent.Text = item.Content;

        RenderThread(item.Thread);
        _listPanel.Invalidate(true);
        StatusHint?.Invoke(this, $"Đang xem thông báo: {item.Title} — FR-NOTIF-01");
    }

    private void RenderThread(List<FeedbackReply> thread)
    {
        _threadPanel.SuspendLayout();
        _threadPanel.Controls.Clear();

        int width = Math.Max(350, _threadPanel.ClientSize.Width - 30);

        if (thread.Count == 0)
        {
            var lblEmpty = new Label
            {
                Text = "Chưa có phản hồi nào trong luồng thông báo này.",
                Font = EpuFonts.Caption,
                ForeColor = EpuTheme.TextHint,
                AutoSize = true,
                Margin = new Padding(12)
            };
            _threadPanel.Controls.Add(lblEmpty);
        }
        else
        {
            foreach (var reply in thread)
            {
                bool isMe = reply.Sender.Contains("Bạn");
                var bubble = new Panel
                {
                    Width = width,
                    BackColor = isMe ? Color.FromArgb(235, 245, 255) : EpuTheme.SurfaceAlt,
                    Padding = new Padding(14, 10, 14, 10),
                    Margin = new Padding(0, 0, 0, 10)
                };

                var meta = new Label
                {
                    Text = $"{reply.Sender} • {reply.Time}",
                    Font = EpuFonts.Caption,
                    ForeColor = isMe ? EpuTheme.Primary : EpuTheme.TextSecondary,
                    Dock = DockStyle.Top,
                    Height = 20,
                    AutoSize = false
                };

                var msg = new Label
                {
                    Text = reply.Message,
                    Font = EpuFonts.Body,
                    ForeColor = EpuTheme.TextPrimary,
                    Dock = DockStyle.Fill,
                    AutoSize = false
                };

                // Measure height
                using var g = bubble.CreateGraphics();
                var sz = g.MeasureString(reply.Message, EpuFonts.Body, width - 28);
                bubble.Height = Math.Max(64, (int)sz.Height + 36);

                bubble.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    Gfx.DrawRR(e.Graphics, new Rectangle(0, 0, bubble.Width - 1, bubble.Height - 1), 6, isMe ? EpuTheme.PrimaryCont : EpuTheme.Border, 1f);
                };

                bubble.Controls.Add(msg);
                bubble.Controls.Add(meta);
                _threadPanel.Controls.Add(bubble);
            }
        }

        _threadPanel.ResumeLayout();
    }

    private void BtnSendReply_Click(object? sender, EventArgs e)
    {
        if (_selectedNotification == null || string.IsNullOrWhiteSpace(_txtReply.Text)) return;

        var newReply = new FeedbackReply
        {
            Sender = "Bạn (Tác giả chính)",
            Time = DateTime.Now.ToString("yyyy-MM-dd HH:mm"),
            Message = _txtReply.Text.Trim()
        };

        _selectedNotification.Thread.Add(newReply);
        _txtReply.Clear();
        RenderThread(_selectedNotification.Thread);
        StatusHint?.Invoke(this, "Đã gửi phản hồi vào luồng trao đổi thẩm định — FR-NOTIF-01");
    }

    private class NotificationItem
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Category { get; set; } = "";
        public string Sender { get; set; } = "";
        public string Timestamp { get; set; } = "";
        public bool IsUnread { get; set; }
        public string Content { get; set; } = "";
        public List<FeedbackReply> Thread { get; set; } = new();
    }

    private class FeedbackReply
    {
        public string Sender { get; set; } = "";
        public string Time { get; set; } = "";
        public string Message { get; set; } = "";
    }
}
