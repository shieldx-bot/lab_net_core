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
