# Worklog — lab_net_core (EPU.Research.Application)

> Nhật ký làm việc chung của các agent. Mỗi Task ID một mục, append-only.

---
Task ID: BUGFIX-01
Agent: main (Z.ai)
Task: Fix bug sót + liên kết điều hướng giữa toàn bộ các màn hình WinForms

Work Log:
- Clone repo github.com/shieldx-bot/lab_net_core (main @ c332cc3), cài lại .NET 8 SDK (8.0.426) vào /home/z/my-project/dotnet-sdk.
- Build solution Release: 0 Error / 72 Warning (CA1416 platform + xUnit — không chặn).
- Audit kiến trúc điều hướng: HomeForm dùng SideNav (13 mục) + NavView enum (15 view) + SwitchView/INavigatable; xác nhận mapping index SideNav ↔ NavView nhất quán (Dashboard=0 … UserManagement=12, Detail→1, Notifications=-1).
- Phát hiện & fix bug 1 — 7 màn hình không nối StatusHint (thanh trạng thái im lặng): Approval, Reporting, AlgorithmConfig, Projects, Patents, AdvisorMatching, Workload → nối tất cả vào _status.SetHint trong HomeForm.Create*View().
- Phát hiện & fix bug 2 — Màn hình 7 → 4 đứt liên kết: ProfileControl._pubs.DetailRequested chỉ hiện hint, không điều hướng. Thêm event PublicationDetailRequested (EventHandler<string>) vào ProfileControl, wire trong HomeForm → SwitchView(NavView.Detail, id).
- Fix phụ trợ 3 — PublicationDetailControl.OnNavigatedTo: nhận thêm tham số kiểu string (DOI/mã PUB-...); thêm overload DemoPublicationStore.FindRecord(string) khớp DOI chính xác → mã hồ sơ → tiêu đề tương đối.
- Liên kết chéo mới 4 — Màn hình 8 → 4: thêm nút "Mở hồ sơ chi tiết" + event OpenDetailRequested vào PublicationApprovalControl; HomeForm wire → SwitchView(NavView.Detail, code).
- Tích hợp 5 — NotificationsFeedbackControl: thêm event StatusHint + phát hint ở 3 hành động (xem thông báo, đánh dấu tất cả đã đọc, gửi phản hồi); HomeForm wire.
- Xác nhận các liên kết đã có sẵn hoạt động đúng: SideNav 0–12 → đủ 13 view; TopBar search/bell/profile → Search/Notifications/Profile; Dashboard hero → Search, rail xếp hạng → Leaderboard, "Thêm bài báo" → Editor; Search → Detail; Detail → Search (back/Esc) + Editor; Editor → Search (cancel); Ranking → Profile; Profile → Editor; phím tắt Ctrl+F/Ctrl+N/Ctrl+S/Ctrl+Enter/Esc/F1.
- Build lại toàn solution: 0 Error. dotnet test: Passed 147 / Failed 0 / Skipped 5 (integration cần SQL Server).

Stage Summary:
- Files đổi: Forms/HomeForm.cs; Controls/ProfileControl.cs, PublicationApprovalControl.cs, PublicationDetailControl.cs, NotificationsFeedbackControl.cs, DemoPublicationStore.cs.
- Bản đồ điều hướng giờ khép kín: mọi màn hình đều tới được từ SideNav; các luồng nghiệp vụ chéo 3↔4, 4↔5, 4↔7, 6→7, 7→4, 7→5, 8→4 đều thông qua sự kiện đã nối.
- Trạng thái thanh StatusBar đồng bộ trên cả 15 view.
- Commit: fix(ui) tren main.

---
Task ID: FEATURE-FIX-02
Agent: main (Z.ai)
Task: Fix các mục "chưa hoàn thành" theo danh sách người dùng gửi (ảnh: MCDA ranking, Editor DOI/CRediT, screen 04/07/08/09, PDF ký số, Scholar, SSO)

Work Log:
- Audit đối chiếu danh sách ảnh với code hiện tại:
  • MCDA Ranking (Màn hình 6): podium Top 3 + 5 slider α/β/γ/δ/ε + bảng chi tiết + ScoreBreakdownDialog — ĐÃ HOÀN THÀNH từ trước (RankingControl + RankingLeaderboardBlocks + ScoreBreakdownModal).
  • Screen 04/07/08/09: đều đã có control hoàn chỉnh — không phải placeholder.
- Fix A — Form 14 vai trò CRediT chuẩn: thêm Services/CreditTaxonomy.cs (14 vai trò NISO + mô tả VI + Normalize legacy) và Controls/AuthorEditDialog.cs (dialog chỉnh sửa tác giả: định danh, %, 14 vai trò checklist, quy đổi giờ/thưởng QĐ 412); nối RowEdit của CreditTableBlock → dialog thực sự thay vì chỉ hint.
- Fix B — DOI trích nạp thật: Services/CrossrefClient.cs gọi api.crossref.org (timeout 6s, User-Agent chuẩn), offline → fallback Local Cache (khớp DOI demo store + bộ sinh tất định); EditorDraftBuilder.FromDoiMetadata nạp metadata + chia tác giả 100% + chuẩn hóa CRediT; PublicationEditorControl.FetchDoiAsync thay mock cứng.
- Fix C — Bộ xuất PDF thuần .NET: Services/EpuPdfExporter.cs (A4 nhiều trang, nhúng TTF hệ thống Identity-H + CIDFontType2 + ToUnicode CMap — tiếng Việt đầy đủ, khối ký số SHA-256). Nối 4 điểm xuất: Màn hình 4 (Xuất tóm tắt PDF + Tải toàn văn), Màn hình 3 (PDF hàng loạt), Màn hình 6 (Phiếu điểm PDF & Ký số).
- Fix D — Google Scholar/Crossref/IEEE mở trình duyệt thật (Process.Start UseShellExecute) tại Màn hình 4.
- Fix E — Xuất Excel: Màn hình 3 lưu CSV UTF-8 BOM (mở Excel trực tiếp, ≤500 dòng, ưu tiên BLL, fallback demo).
- Fix F — SSO: luồng mô phỏng EPU-SSO cho phép cấu hình qua env EPU_SSO_EMAIL/EPU_SSO_PASSWORD (chú thích lộ trình OAuth2/OIDC khi có IdP thật).
- Liên kết chéo mới: Editor "Xem trước hồ sơ" → Màn hình 4 (PreviewRequested + CurrentDoiOrTitle).
- Kiểm chứng: console harness trên Linux — PDF hợp lệ (header %PDF-1.7, xref đúng, 2 CIDFontType2 + FontFile2 + ToUnicode); pypdf extract text đúng dấu tiếng Việt, DOI, mã hồ sơ, khối SHA-256. Fix 2 bug trong exporter: thiếu %PDF header; ASCII encoding làm hỏng byte comment.
- Thêm EPU.Research.UI.WinForms.Tests/ServiceLayerTests.cs: 6 test (PDF cấu trúc/phân trang, CRediT 14 vai trò + normalize, DOI local resolve ổn định) — chạy trên Windows CI.
- Build solution Release: 0 Error. dotnet test BLL: 147/147 pass.

Stage Summary:
- Files mới: Services/CreditTaxonomy.cs, Services/CrossrefClient.cs, Services/EpuPdfExporter.cs, Controls/AuthorEditDialog.cs, Tests/ServiceLayerTests.cs.
- Files sửa: PublicationEditorControl, PublicationDetailControl, PublicationSearchControl, RankingControl, HomeForm, PublicationEditorData (FromDoiMetadata), LoginForm (SSO env).
- Không còn mục nào "placeholder đang phát triển" trong phạm vi danh sách ảnh; riêng Fullscreen bản thảo + Dataset download vẫn là hint (không nằm trong yêu cầu fix).
