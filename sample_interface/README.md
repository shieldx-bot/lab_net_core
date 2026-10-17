# HỆ THỐNG GIAO DIỆN MẪU (EPU RESEARCH ACADEMIC PORTAL)

> **Mục đích:** Thư mục này chứa toàn bộ các màn hình mẫu UI/UX (thiết kế theo phong cách Material Design 3 hiện đại của EPU Research) bao gồm mã nguồn HTML/CSS (`code.html`) và ảnh chụp thực tế (`screen.png`).
> **Dành cho AI & Lập trình viên:** Đọc tài liệu này để hiểu nhanh cấu trúc, tra cứu mã màu, và ánh xạ trực tiếp từng màn hình HTML sang XAML (WPF) cùng ViewModel tương ứng.

---

## 1. Cấu trúc thư mục chuẩn

```text
sample_interface/
├── README.md               # [Tài liệu này] Bảng tra cứu 26 màn hình, ánh xạ SRS, hướng dẫn AI
├── DESIGN_SYSTEM.md        # Toàn bộ Design Tokens: Bảng màu Hex, Typography, Shadow, Spacing
└── screens/                # Danh sách 26 màn hình và trạng thái (đã được đánh số & chuẩn hóa)
    ├── screen_01_home_dashboard/                     # Màn hình 1: Trang chủ khám phá NCKH
    ├── screen_02_auth_login_register/                 # Màn hình 2: Đăng nhập / Đăng ký / SSO
    ├── screen_02_auth_locked_state/                  # Màn hình 2: Trạng thái khóa tài khoản sau 5 lần sai
    ├── screen_03_publication_search/                 # Màn hình 3: Tra cứu & lọc ấn phẩm chuyên sâu
    ├── screen_03_publication_search_loading_skeleton/# Màn hình 3: Trạng thái đang tải (Skeleton shimmer)
    ├── screen_03_publication_search_empty_state/     # Màn hình 3: Trạng thái rỗng không có kết quả
    ├── screen_03_citation_popover/                   # Màn hình 3: Popover trích dẫn nhanh APA/IEEE/BibTeX
    ├── screen_04_publication_detail/                 # Màn hình 4: Chi tiết ấn phẩm khoa học
    ├── screen_05_publication_smart_editor/           # Màn hình 5: Form thêm mới & chỉnh sửa ấn phẩm
    ├── screen_06_mcda_ranking_leaderboard/           # Màn hình 6: Bảng xếp hạng thi đua MCDA
    ├── screen_06_mcda_score_breakdown_modal/         # Màn hình 6: Modal giải trình chi tiết điểm cá nhân
    ├── screen_07_researcher_profile/                 # Màn hình 7: Hồ sơ lý lịch khoa học cá nhân
    ├── screen_07_profile_edit_modal/                 # Màn hình 7: Modal sửa lý lịch & chỉ tiêu SV
    ├── screen_08_publication_approval_workflow/      # Màn hình 8: Thẩm định & phê duyệt ấn phẩm 2 cấp
    ├── screen_08_publication_version_diff_viewer/    # Màn hình 8: Trình so sánh phiên bản (Diff Viewer)
    ├── screen_09_reporting_analytics_export/         # Màn hình 9: Báo cáo thống kê & xuất dữ liệu
    ├── screen_10_admin_mcda_algorithm_config/        # Màn hình 10: Cấu hình tham số thuật toán MCDA
    ├── screen_10_admin_mcda_confirm_modal/           # Màn hình 10: Modal xác nhận đổi trọng số MCDA
    ├── screen_11_research_projects_management/       # Màn hình 11: Quản lý đề tài / dự án NCKH
    ├── screen_11_research_project_create_modal/      # Màn hình 11: Modal đăng ký đề tài NCKH mới
    ├── screen_12_patents_tech_transfer/              # Màn hình 12: Quản lý SHTT & chuyển giao công nghệ
    ├── screen_12_patent_create_modal/                # Màn hình 12: Modal khai báo bằng độc quyền sáng chế
    ├── screen_13_advisor_student_matching/           # Màn hình 13: Cổng kết nối GVHD & sinh viên
    ├── screen_13_advisor_request_modal/              # Màn hình 13: Modal đăng ký gửi GVHD
    ├── screen_14_workload_incentive_calculator/      # Màn hình 14: Bảng quy đổi giờ chuẩn & khen thưởng
    └── screen_15_notifications_feedback_center/      # Màn hình 15: Trung tâm thông báo & phản hồi 2 chiều
```

*Trong mỗi thư mục con luôn có:*
* `code.html`: File HTML hoàn chỉnh chứa đầy đủ bố cục, class CSS, thẻ input, bảng biểu, modal.
* `screen.png`: Hình ảnh chụp rendered từ mẫu thiết kế, giúp AI đối chiếu độ chính xác thị giác.

---

## 2. Bảng ánh xạ 26 màn hình sang WPF / MVVM & Backend Services

| Màn hình (Folder) | Tên tiếng Việt & Chức năng | Mã SRS | WPF View & ViewModel đề xuất | BLL Service kết nối |
|---|---|---|---|---|
| `screen_01_home_dashboard` | Trang chủ tổng quan & khám phá công trình NCKH EPU | Mục 7.1 | `HomeDashboardView.xaml`<br>`HomeDashboardViewModel.cs` | `PublicationService`<br>`RankingService` |
| `screen_02_auth_login_register` | Đăng nhập tài khoản, Đăng ký & SSO Trường ĐH Điện Lực | `FR-USER-01`<br>`FR-USER-02` | `LoginRegisterView.xaml`<br>`LoginRegisterViewModel.cs` | `AuthService`<br>`UserService` |
| `screen_02_auth_locked_state` | Cảnh báo tài khoản bị khóa 15 phút do nhập sai mật khẩu 5 lần | `FR-USER-02` | State trong `LoginRegisterView` | `AuthService` |
| `screen_03_publication_search` | Tra cứu, lọc bài báo theo năm, khoa, phân vị Q1-Q4, trích dẫn | `FR-PUB-05`<br>`FR-PUB-08` | `PublicationSearchView.xaml`<br>`PublicationSearchViewModel.cs` | `PublicationService` |
| `screen_03_publication_search_loading_skeleton` | Trạng thái hiển thị Skeleton Loading khi đang truy vấn dữ liệu | Mục 4.1 | VisualState / Shimmer Converter | — |
| `screen_03_publication_search_empty_state` | Trạng thái rỗng khi không tìm thấy công trình nào | Mục 7.1 | DataTemplate rỗng trong Search | — |
| `screen_03_citation_popover` | Hộp thoại trích dẫn nhanh định dạng APA, IEEE, BibTeX, RIS | `FR-PUB-06`<br>`FR-REPORT-03`| `CitationExportDialog.xaml`<br>`CitationExportViewModel.cs` | `ReportService` |
| `screen_04_publication_detail` | Xem toàn bộ chi tiết metadata ấn phẩm, tác giả, chỉ số trích dẫn | `FR-PUB-06` | `PublicationDetailView.xaml`<br>`PublicationDetailViewModel.cs` | `PublicationService` |
| `screen_05_publication_smart_editor` | Form thêm mới / sửa ấn phẩm, tự động kéo metadata từ DOI | `FR-PUB-01`<br>`FR-PUB-03`<br>`FR-PUB-07` | `PublicationEditorView.xaml`<br>`PublicationEditorViewModel.cs` | `PublicationService`<br>`CrossrefClient` |
| `screen_06_mcda_ranking_leaderboard` | Bảng xếp hạng nghiên cứu khoa học theo thuật toán MCDA toàn trường | `FR-RANK-03` | `RankingLeaderboardView.xaml`<br>`RankingLeaderboardViewModel.cs`| `RankingService` |
| `screen_06_mcda_score_breakdown_modal` | Hộp thoại chi tiết điểm 5 thành phần (Số lượng, Chất lượng, Trích dẫn, Vai trò, Gần đây) | `FR-RANK-04` | `ScoreBreakdownDialog.xaml`<br>`ScoreBreakdownViewModel.cs` | `RankingService` |
| `screen_07_researcher_profile` | Trang cá nhân của Giảng viên/Sinh viên, chỉ số H-index, i10-index | `FR-USER-03`<br>`FR-REPORT-02` | `ResearcherProfileView.xaml`<br>`ResearcherProfileViewModel.cs` | `UserService`<br>`ReportService` |
| `screen_07_profile_edit_modal` | Hộp thoại cập nhật hồ sơ, học vị, đơn vị, chỉ tiêu hướng dẫn SV | `FR-USER-03` | `ProfileEditDialog.xaml` | `UserService` |
| `screen_08_publication_approval_workflow` | Màn hình Quản lý khoa học / Admin duyệt bài báo 2 cấp | `FR-PUB-02` | `PublicationApprovalView.xaml`<br>`PublicationApprovalViewModel.cs`| `PublicationService` |
| `screen_08_publication_version_diff_viewer` | Trình so sánh chi tiết giữa bản thảo tác giả gửi và bản chỉnh sửa | `FR-PUB-03` | `VersionDiffViewerDialog.xaml` | `PublicationService` |
| `screen_09_reporting_analytics_export` | Báo cáo thống kê biểu đồ theo Khoa/Năm, xuất file CSV/BibTeX | `FR-REPORT-01`<br>`FR-REPORT-03` | `ReportingCenterView.xaml`<br>`ReportingCenterViewModel.cs` | `ReportService` |
| `screen_10_admin_mcda_algorithm_config` | Màn hình Quản trị cấu hình trọng số thuật toán MCDA (α, β, γ, δ, ε) | `FR-RANK-01` | `AlgorithmConfigView.xaml`<br>`AlgorithmConfigViewModel.cs` | `ScoreCalculationService` |
| `screen_10_admin_mcda_confirm_modal` | Hộp thoại cảnh báo và xác nhận khi thay đổi trọng số thuật toán | `FR-RANK-01` | `ConfirmRecalculateDialog.xaml` | `ScoreCalculationService` |
| `screen_11_research_projects_management` | Quản lý đề tài / dự án NCKH các cấp (Cơ sở, Bộ, Nhà nước) | Tiêu chí mở rộng | `ProjectsManagementView.xaml`<br>`ProjectsManagementViewModel.cs`| Services mở rộng |
| `screen_11_research_project_create_modal` | Form đăng ký đề tài NCKH mới | Tiêu chí mở rộng | `ProjectCreateDialog.xaml` | Services mở rộng |
| `screen_12_patents_tech_transfer` | Quản lý bằng độc quyền sáng chế, giải pháp hữu ích & chuyển giao | Tiêu chí mở rộng | `PatentsManagementView.xaml`<br>`PatentsManagementViewModel.cs` | Services mở rộng |
| `screen_12_patent_create_modal` | Form khai báo văn bằng bảo hộ sở hữu trí tuệ mới | Tiêu chí mở rộng | `PatentCreateDialog.xaml` | Services mở rộng |
| `screen_13_advisor_student_matching` | Cổng tìm kiếm GVHD, ghép nối sinh viên với đề tài nghiên cứu | Mục 2.1 | `AdvisorMatchingView.xaml`<br>`AdvisorMatchingViewModel.cs` | `UserService` |
| `screen_13_advisor_request_modal` | Form sinh viên gửi đơn xin hướng dẫn nghiên cứu khoa học tới GV | Mục 2.1 | `AdvisorRequestDialog.xaml` | `UserService` |
| `screen_14_workload_incentive_calculator` | Công cụ quy đổi giờ chuẩn giảng dạy và mức tiền khen thưởng NCKH | Mục 2.2 | `WorkloadCalculatorView.xaml`<br>`WorkloadCalculatorViewModel.cs`| `RankingService` |
| `screen_15_notifications_feedback_center` | Trung tâm thông báo kết quả duyệt bài, phản hồi lý do từ chối | `FR-PUB-02` | `NotificationsView.xaml`<br>`NotificationsViewModel.cs` | `PublicationService` |

---

## 3. Bảng quy chuẩn hệ màu & Theme XAML (Material Design 3)

Để AI viết XAML có giao diện đồng nhất chuẩn EPU, copy bảng Resource Dictionary dưới đây vào `App.xaml`:

```xml
<Application.Resources>
    <!-- Hệ màu EPU Research Academic Portal -->
    <Color x:Key="PrimaryColor">#002045</Color>              <!-- Xanh đậm chủ đạo EPU -->
    <Color x:Key="PrimaryContainerColor">#1A365D</Color>     <!-- Container xanh navy -->
    <Color x:Key="SecondaryColor">#B52426</Color>            <!-- Đỏ điểm nhấn EPU -->
    <Color x:Key="SurfaceColor">#F9F9FF</Color>              <!-- Nền chính -->
    <Color x:Key="SurfaceContainerLowest">#FFFFFF</Color>    <!-- Nền Card / Bảng trắng -->
    <Color x:Key="SurfaceContainerLow">#F0F3FF</Color>       <!-- Nền thẻ phụ / Filter bar -->
    <Color x:Key="SurfaceContainer">#E7EEFF</Color>          <!-- Nền xám xanh nhạt -->
    <Color x:Key="OnSurfaceColor">#111C2C</Color>            <!-- Chữ đậm chính -->
    <Color x:Key="OnSurfaceVariantColor">#43474E</Color>     <!-- Chữ phụ / Subtitle -->
    <Color x:Key="OutlineColor">#74777F</Color>              <!-- Viền xám nhạt -->
    <Color x:Key="OutlineVariantColor">#C4C6CF</Color>       <!-- Viền mỏng phân cách -->
    <Color x:Key="ErrorColor">#BA1A1A</Color>                <!-- Màu đỏ lỗi -->
    <Color x:Key="SuccessColor">#1A73E8</Color>              <!-- Trạng thái Published/Approved -->

    <!-- SolidColorBrushes -->
    <SolidColorBrush x:Key="PrimaryBrush" Color="{StaticResource PrimaryColor}"/>
    <SolidColorBrush x:Key="PrimaryContainerBrush" Color="{StaticResource PrimaryContainerColor}"/>
    <SolidColorBrush x:Key="SecondaryBrush" Color="{StaticResource SecondaryColor}"/>
    <SolidColorBrush x:Key="SurfaceBrush" Color="{StaticResource SurfaceColor}"/>
    <SolidColorBrush x:Key="CardBackgroundBrush" Color="{StaticResource SurfaceContainerLowest}"/>
    <SolidColorBrush x:Key="TextPrimaryBrush" Color="{StaticResource OnSurfaceColor}"/>
    <SolidColorBrush x:Key="TextSecondaryBrush" Color="{StaticResource OnSurfaceVariantColor}"/>
    <SolidColorBrush x:Key="BorderBrush" Color="{StaticResource OutlineVariantColor}"/>
    <SolidColorBrush x:Key="ErrorBrush" Color="{StaticResource ErrorColor}"/>

    <!-- Typography -->
    <FontFamily x:Key="MainFont">Segoe UI, Inter, Arial</FontFamily>
</Application.Resources>
```

---

## 4. Hướng dẫn AI cách chuyển đổi HTML/CSS sang XAML (WPF)

Khi đọc file `code.html` trong mỗi thư mục:
1. **Layout:**
   * Thẻ `display: flex; flex-direction: row` $\rightarrow$ `<StackPanel Orientation="Horizontal">` hoặc `<Grid>` với nhiều Columns.
   * Thẻ `display: flex; flex-direction: column` $\rightarrow$ `<StackPanel Orientation="Vertical">`.
   * Thẻ `display: grid` $\rightarrow$ `<Grid>` với `<Grid.RowDefinitions>` và `<Grid.ColumnDefinitions>`.
2. **Thành phần & Style:**
   * Thẻ `card`, `div` có viền bo góc $\rightarrow$ `<Border CornerRadius="8" Background="{StaticResource CardBackgroundBrush}" BorderBrush="{StaticResource BorderBrush}" BorderThickness="1">`.
   * Thẻ `<button class="btn-primary">` $\rightarrow$ `<Button Style="{StaticResource PrimaryButtonStyle}">` với `Background="#002045"` và `Foreground="White"`.
   * Thẻ `<input type="text">` $\rightarrow$ `<TextBox>` hoặc `<PasswordBox>` cho mật khẩu.
   * Danh sách bảng dữ liệu (`<table>`) $\rightarrow$ `<DataGrid>` hoặc `<ListView>` có `DataTemplate`.
   * Huy hiệu phân loại (`badge` Q1, Q2, Published...) $\rightarrow$ `<Border CornerRadius="12" Padding="8,4">` kèm `<TextBlock>`.
3. **Data Binding & MVVM:**
   * Mọi ô dữ liệu phải bind 2 chiều `{Binding PropertyName, Mode=TwoWay}`.
   * Nút bấm bind qua Command `{Binding ActionCommand}`.
   * Tránh hoàn toàn code-behind xử lý logic nghiệp vụ, chỉ gọi ViewModel.

---

## 5. Mẫu câu lệnh (Prompt Template) để người dùng yêu cầu AI code theo mẫu

> **Mẫu lệnh gợi ý:**
> *"Đọc file `sample_interface/screens/screen_02_auth_login_register/code.html` và ảnh `screen.png`. Dựa trên bảng màu trong `sample_interface/DESIGN_SYSTEM.md` và các quy tắc trong `rule.md`:
> 1. Viết file XAML `LoginRegisterView.xaml` (WPF) tái hiện chính xác bố cục, màu sắc và các input form như mẫu.
> 2. Viết file `LoginRegisterViewModel.cs` kết nối với `IAuthService` đã có sẵn trong `EPU.Research.Application`."*
