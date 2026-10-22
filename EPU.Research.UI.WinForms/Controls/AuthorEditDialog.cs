using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using EPU.Research.UI.WinForms.Data;
using EPU.Research.UI.WinForms.Services;

namespace EPU.Research.UI.WinForms.Controls;

/// <summary>
/// Dialog chỉnh sửa hồ sơ tác giả &amp; phân định vai trò CRediT (Màn hình 5 — FR-PUB-01).
/// Danh sách vai trò = đủ 14 vai trò chuẩn CRediT (credit.niso.org) dạng checklist,
/// mỗi vai trò kèm mô tả tiếng Việt; tỷ lệ đóng góp tự tính lại giờ/thưởng theo QĐ 412.
/// </summary>
public class AuthorEditDialog : Form
{
    private readonly TextBox _txtName = new();
    private readonly TextBox _txtId = new();
    private readonly TextBox _txtAffiliation = new();
    private readonly TextBox _txtStaffCode = new();
    private readonly NumericUpDown _numPercent = new()
    {
        Minimum = 0, Maximum = 100, DecimalPlaces = 1, Increment = 5m, Width = 110
    };
    private readonly CheckBox _chkCorresponding = new() { Text = "Tác giả liên hệ (Corresponding)", AutoSize = true };
    private readonly CheckBox _chkExternal = new() { Text = "Tác giả ngoài EPU (không tính giờ/thưởng QĐ 412)", AutoSize = true };
    private readonly CheckedListBox _lstRoles = new()
    {
        CheckOnClick = true, IntegralHeight = false, BorderStyle = BorderStyle.FixedSingle,
        Font = new Font("Segoe UI", 9f)
    };
    private readonly Label _lblRoleDesc = new()
    {
        Height = 34, AutoSize = false, ForeColor = Color.DimGray,
        Font = new Font("Segoe UI", 8.5f, FontStyle.Italic)
    };
    private readonly Label _lblPreview = new() { AutoSize = true, ForeColor = Color.FromArgb(0, 32, 69) };

    private readonly AuthorRowModel _row;
    private readonly bool _isFirstAuthor;

    public AuthorEditDialog(AuthorRowModel row, bool isFirstAuthor)
    {
        _row = row;
        _isFirstAuthor = isFirstAuthor;

        Text = $"Chỉnh sửa tác giả — {row.FullName}";
        Size = new Size(760, 620);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Font = new Font("Segoe UI", 9.5f);
        BackColor = Color.White;

        BuildUi();
        LoadRow();
    }

    private void BuildUi()
    {
        var main = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(18) };
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42f));
        main.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58f));

        // ----- Cột trái: định danh + tỷ lệ -----
        var left = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true
        };
        left.Controls.Add(MakeLabel("Họ và tên *"));
        _txtName.Width = 270; left.Controls.Add(_txtName);
        left.Controls.Add(MakeLabel("ORCID / Scopus ID / Email"));
        _txtId.Width = 270; left.Controls.Add(_txtId);
        left.Controls.Add(MakeLabel("Đơn vị công tác"));
        _txtAffiliation.Width = 270; left.Controls.Add(_txtAffiliation);
        left.Controls.Add(MakeLabel("Mã CB / Mã NCS"));
        _txtStaffCode.Width = 270; left.Controls.Add(_txtStaffCode);
        left.Controls.Add(MakeLabel("Tỷ lệ đóng góp (%) — tổng mọi tác giả phải = 100%"));
        left.Controls.Add(_numPercent);
        left.Controls.Add(_chkCorresponding);
        left.Controls.Add(_chkExternal);
        left.Controls.Add(MakeLabel(""));
        left.Controls.Add(_lblPreview);

        // ----- Cột phải: 14 vai trò CRediT -----
        var right = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3 };
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        right.Controls.Add(MakeLabel("Vai trò CRediT (chuẩn 14 vai trò NISO) — chọn nhiều vai trò nếu cần"), 0, 0);
        var rolesHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 2, 0, 2) };
        _lstRoles.Dock = DockStyle.Fill;
        foreach (var r in CreditTaxonomy.All)
            _lstRoles.Items.Add(r.Name, false);
        _lstRoles.SelectedIndexChanged += (_, _) =>
        {
            int i = _lstRoles.SelectedIndex;
            _lblRoleDesc.Text = i >= 0 && i < CreditTaxonomy.All.Length
                ? CreditTaxonomy.All[i].DescriptionVi
                : "";
        };
        _lstRoles.ItemCheck += (_, _) => BeginInvoke(new Action(UpdatePreview));
        rolesHost.Controls.Add(_lstRoles);
        right.Controls.Add(rolesHost, 0, 1);
        _lblRoleDesc.Dock = DockStyle.Fill;
        right.Controls.Add(_lblRoleDesc, 0, 2);

        main.Controls.Add(left, 0, 0);
        main.Controls.Add(right, 1, 0);

        // ----- Hàng nút -----
        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom, Height = 52, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(12)
        };
        var btnCancel = new Button { Text = "Hủy", DialogResult = DialogResult.Cancel, Width = 96, Height = 34 };
        var btnOk = new Button { Text = "Lưu tác giả", DialogResult = DialogResult.OK, Width = 120, Height = 34 };
        btnOk.BackColor = Color.FromArgb(0, 32, 69);
        btnOk.ForeColor = Color.White;
        btnOk.FlatStyle = FlatStyle.Flat;
        btnOk.FlatAppearance.BorderSize = 0;
        buttons.Controls.Add(btnCancel);
        buttons.Controls.Add(btnOk);

        Controls.Add(main);
        Controls.Add(buttons);
        AcceptButton = btnOk;
        CancelButton = btnCancel;
    }

    private static Label MakeLabel(string text) => new()
    {
        Text = text, AutoSize = true, Margin = new Padding(0, 8, 0, 2),
        ForeColor = Color.FromArgb(70, 74, 80), Font = new Font("Segoe UI", 8.5f, FontStyle.Bold)
    };

    private void LoadRow()
    {
        _txtName.Text = _row.FullName;
        _txtId.Text = _row.IdLine ?? "";
        _txtAffiliation.Text = _row.Affiliation;
        _txtStaffCode.Text = _row.StaffCode ?? "";
        _numPercent.Value = (decimal)Math.Clamp(_row.Percent, 0, 100);
        _chkCorresponding.Checked = _row.Corresponding;
        _chkExternal.Checked = _row.IsExternal;

        var normalized = CreditTaxonomy.Normalize(_row.CreditRoles);
        for (int i = 0; i < _lstRoles.Items.Count; i++)
            _lstRoles.SetItemChecked(i, normalized.Contains((string)_lstRoles.Items[i]!));
        UpdatePreview();
    }

    /// <summary>Áp dụng dữ liệu dialog vào model (gọi sau DialogResult.OK).</summary>
    public void ApplyTo(AuthorRowModel target)
    {
        target.FullName = _txtName.Text.Trim();
        target.IdLine = string.IsNullOrWhiteSpace(_txtId.Text) ? null : _txtId.Text.Trim();
        target.Affiliation = _txtAffiliation.Text.Trim();
        target.StaffCode = string.IsNullOrWhiteSpace(_txtStaffCode.Text) ? null : _txtStaffCode.Text.Trim();
        target.Percent = (double)_numPercent.Value;
        target.Corresponding = _chkCorresponding.Checked;
        target.IsExternal = _chkExternal.Checked;
        target.CreditRoles = _lstRoles.CheckedItems.Cast<object>()
            .Select(o => (string)o).ToList();

        // QĐ 412: giờ = % × 2.5; thưởng = % × 400.000đ (tác giả ngoài không tính)
        if (!target.IsExternal)
        {
            target.Hours = Math.Round(target.Percent * 2.5, 1);
            target.Money = target.Percent * 400_000;
        }
        else
        {
            target.Hours = 0;
            target.Money = 0;
        }
    }

    private void UpdatePreview()
    {
        double p = (double)_numPercent.Value;
        _lblPreview.Text = _chkExternal.Checked
            ? $"Tác giả ngoài: {p:0.#}% đóng góp — không quy đổi giờ/thưởng"
            : $"Quy đổi QĐ 412: {p:0.#}% ≈ {p * 2.5:0.#} giờ NCKH ≈ {p * 400_000:N0} đ";
    }
}
