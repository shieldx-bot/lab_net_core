# TÀI LIỆU THIẾT KẾ KỸ THUẬT — TẦNG TRUY VẤN CSDL (DAL) & BUSINESS LOGIC (BLL)

> **Dự án:** Ứng dụng desktop tra cứu tài liệu nghiên cứu & đánh giá, xếp hạng đóng góp học thuật — Trường Đại học Điện Lực
> **Phạm vi tài liệu:** Kiến trúc, workflow nghiệp vụ, thuật toán MCDA, mapping ISO/IEC 25010, bảo mật, hiệu năng, bộ test case và giả định thiết kế cho 2 tầng **EPU.Research.Infrastructure (DAL — ADO.NET)** và **EPU.Research.Application (BLL)**.
> **Tài liệu gốc:** `README.md` (SRS) + `policy.md` (Coding Guidelines) trong repo này.
> **Công nghệ:** .NET 8 LTS · C# 12 · SQL Server · ADO.NET (Microsoft.Data.SqlClient) · xUnit + Moq.

---

## Mục lục

1. [Tổng quan kiến trúc](#1-tổng-quan-kiến-trúc)
2. [Cấu trúc solution](#2-cấu-trúc-solution)
3. [Ma trận ánh xạ SRS → Code](#3-ma-trận-ánh-xạ-srs--code)
4. [Workflow các chức năng chính](#4-workflow-các-chức-năng-chính)
5. [Thuật toán đánh giá MCDA (Mục 5 SRS)](#5-thuật-toán-đánh-giá-mcda-mục-5-srs)
6. [Tuân thủ ISO/IEC 25010](#6-tuân-thủ-isoiec-25010)
7. [Bảo mật](#7-bảo-mật)
8. [Hiệu năng — ngân sách 50 ms](#8-hiệu-năng--ngân-sách-50-ms)
9. [Bộ test case](#9-bộ-test-case)
10. [Hướng dẫn chạy](#10-hướng-dẫn-chạy)
11. [Giả định thiết kế (Assumptions)](#11-giả-thiết-thiết-kế-assumptions)

---

## 1. Tổng quan kiến trúc

Hệ thống áp dụng đúng **kiến trúc 3 tầng** của SRS Mục 2.4 và policy.md Mục 1. Luồng dữ liệu một chiều:

```
┌─────────────────────────────────────────────────────────────────────┐
│  TẦNG TRÌNH BÀY (Presentation)                                      │
│  EPU.Research.UI (WPF/MVVM — làm sau) | EPU.Research.ConsoleRunner  │
│  • Chỉ gọi Service qua interface — KHÔNG đụng SQL, KHÔNG Entity     │
└───────────────────────────────┬─────────────────────────────────────┘
                                │ DTO (record bất biến)
┌───────────────────────────────▼─────────────────────────────────────┐
│  TẦNG BUSINESS LOGIC (BLL) — EPU.Research.Application               │
│  Services: AuthService · UserService · PublicationService ·          │
│            ScoreCalculationService · RankingService · ReportService  │
│            + AuthorizationService (RBAC) + Integration clients       │
│  Validators (DRY) · Exceptions nghiệp vụ · ScoreCalculator (MCDA)    │
└───────────────────────────────┬─────────────────────────────────────┘
                                │ Repository interface
┌───────────────────────────────▼─────────────────────────────────────┐
│  TẦNG DỮ LIỆU (DAL) — EPU.Research.Infrastructure                   │
│  IDbConnectionFactory (Connection Pooling) · 7 Repository ·           │
│  DatabaseInitializer (DDL idempotent) · EnumMapper · JsonArrayHelper │
│  100% Parameterized Query — chống SQL Injection                      │
└───────────────────────────────┬─────────────────────────────────────┘
                                │ T-SQL qua Microsoft.Data.SqlClient
                        ┌───────▼────────┐
                        │  SQL Server    │
                        │  6 bảng (SRS)  │
                        └────────────────┘
```

**Tầng Domain (EPU.Research.Domain)** nằm ngang, thuần C# không phụ thuộc thư viện ngoài: 6 Entity ánh xạ 1-1 lược đồ Mục 6.1 SRS, 5 Enum, 1 Domain Exception. `Publication` đóng gói **state machine** vòng đời (`Pending → Published | Rejected | Deleted`) — mọi chuyển trạng thái phải qua phương thức nghiệp vụ có guard (policy.md Mục 5).

### Nguyên tắc OOP áp dụng

| Nguyên lý | Thể hiện trong code |
|---|---|
| **Encapsulation** | `Publication.Status` có `private set`; các cột mở rộng của `User` (FailedLoginAttempts, LockedUntil) chỉ đổi qua Repository; Entity không bao giờ lộ `PasswordHash` ra DTO |
| **Abstraction** | Mọi service/repository đều expose qua interface (`IPublicationService`, `IUserRepository`...), BLL chỉ phụ thuộc abstraction |
| **Inheritance** | Cây ngoại lệ `ResearchSystemException → DuplicatePublicationException...` (policy.md Mục 7); `DataAccessException` gốc của DAL |
| **Polymorphism** | DI inject `IPasswordHasher` (BCrypt production / TestPasswordHasher khi test), `TimeProvider` (System / FixedTimeProvider); `ICrossrefClient`/`IOpenAlexClient` dễ thay stub |
| **Dependency Inversion** | Service nhận dependency qua constructor, đăng ký tại `DependencyInjection.cs`; không `new` trực tiếp DAL trong BLL (Câu 37) |

---

## 2. Cấu trúc solution

```
EPU.Research.sln
├── EPU.Research.Domain/            # Entity + Enum thuần (không package ngoài)
│   ├── Entities/                   # User, Department, Publication, Authorship,
│   │                               # AlgorithmConfig, ScoreResult
│   ├── Enums/                      # UserRole, PublicationType, VenueType,
│   │                               # VenueQuartile, PublicationStatus, PublicationSortBy
│   └── Exceptions/                 # InvalidStateTransitionException (bất biến miền)
├── EPU.Research.Infrastructure/    # ===== DAL — ADO.NET =====
│   ├── Persistence/
│   │   ├── DbConnectionFactory.cs        # Pool connection + quy tắc chuỗi kết nối (Câu 20)
│   │   ├── DatabaseInitializer.cs        # DDL 6 bảng + index + seed cấu hình (idempotent)
│   │   ├── EnumMapper.cs                 # Enum ↔ chuỗi CSDL 2 chiều tường minh
│   │   └── JsonArrayHelper.cs            # TEXT[] (SRS) ↔ JSON trên SQL Server
│   ├── Repositories/               # 7 cặp interface + hiện thực:
│   │   #   User · Department · Publication (+Authorship) · Authorship
│   │   #   AlgorithmConfig · ScoreResult · Report (GROUP BY)
│   └── Exceptions/DataAccessException.cs # Đóng gói SqlException lên BLL (Câu 40)
├── EPU.Research.Application/       # ===== BLL =====
│   ├── Services/                   # 7 service nghiệp vụ + ScoreCalculator (MCDA)
│   │   └── CrossrefClient.cs / OpenAlexClient.cs   # Tích hợp Mục 8.1/8.2
│   ├── DTOs/                       # record bất biến: request/response/lọc/phân trang
│   ├── Validators/                 # DOI regex Mục 6.2 · email · mã số · mật khẩu
│   └── Exceptions/                 # Cây ResearchSystemException (policy.md Mục 7)
├── EPU.Research.ConsoleRunner/     # Demo DI end-to-end (thay chỗ tạm cho UI WPF)
├── EPU.Research.Tests/             # xUnit + Moq — 126 test (121 pass, 5 integration skip)
└── docs/TECHNICAL_DESIGN.md        # ← tài liệu bạn đang đọc
```

**Sự kiện build:** 0 error, 0 warning (`dotnet build` với `TreatWarningsAsErrors=false`, `Nullable=enable`, XML doc bật cho cả solution).

---

## 3. Ma trận ánh xạ SRS → Code

### 3.1. Quản lý người dùng

| Mã SRS | Yêu cầu | Nơi cài đặt | Điểm nhấn |
|---|---|---|---|
| FR-USER-01 | Đăng ký tài khoản "Chờ xác nhận" | `UserService.RegisterAsync` | Validate gộp 1 lần; trùng email/mã số → `DuplicateUserException`; `is_active = false` |
| FR-USER-02 | Đăng nhập + phiên 24h + khoá 15 phút/5 lần sai | `AuthService.LoginAsync` | Bộ đếm + `locked_until` lưu **CSDL** (policy.md Mục 9); BCrypt cost 12 |
| FR-USER-03 | Hồ sơ cá nhân; mã số/vai trò bất biến | `UserService.UpdateProfileAsync` | Đổi vai trò chỉ khi Admin (`RoleOverrideByAdmin`) |
| FR-USER-04 | RBAC | `AuthorizationService` | Ma trận quyền kiểm tra **tầng Service**, không chỉ ẩn/hiện UI |

### 3.2. Quản lý ấn phẩm

| Mã SRS | Yêu cầu | Nơi cài đặt | Điểm nhấn |
|---|---|---|---|
| FR-PUB-01 | Thêm mới, trạng thái Pending | `PublicationService.CreateAsync` | Validate Mục 6.2 (DOI regex, năm ≤ hiện tại + 1, tác giả ≥ 1, unique tác giả); trùng DOI → `DuplicatePublicationException`; INSERT ấn phẩm + tác giả **1 giao dịch** (Câu 48) |
| FR-PUB-02 | Phê duyệt/từ chối | `PublicationService.ApproveAsync` | Chỉ Admin/Manager; từ chối bắt buộc lý do; sai trạng thái → `InvalidStateTransitionException` |
| FR-PUB-03 | Chỉnh sửa | `PublicationService.UpdateAsync` | Admin luôn được; người nhập chỉ khi còn Pending; DOI mới không trùng ấn phẩm khác |
| FR-PUB-04 | Xóa mềm | `PublicationService.SoftDeleteAsync` + `Publication.MarkDeleted()` | Không có lệnh DELETE vật lý nào trong toàn hệ thống |
| FR-PUB-05 | Tìm kiếm, lọc, phân trang 20/trang | `PublicationRepository.SearchAsync` | WHERE dựng từ tham số; ORDER BY **whitelist**; `OFFSET...FETCH` (Câu 49); `COUNT(*) OVER()` tiết kiệm 1 round-trip; `STRING_AGG` tên tác giả chống N+1 |
| FR-PUB-06 | Chi tiết ấn phẩm | `PublicationService.GetByIdAsync` | Metadata + tác giả (tên thật, thứ tự, CRediT) + trích dẫn |
| FR-PUB-07 | Nhập từ DOI | `PublicationService.FetchMetadataFromDoiAsync` + `CrossrefClient` | Chặn DOI sai định dạng trước khi gọi HTTP; timeout 5 giây |
| FR-PUB-08 | Tra cứu kho lớn, top 1..10 theo Q1..Q4 | `PublicationService.SearchExternalAsync` | `ORDER BY CASE venue_quartile...` + `citation_count DESC` + `TOP (@take)` |

### 3.3. Đánh giá và xếp hạng

| Mã SRS | Yêu cầu | Nơi cài đặt | Điểm nhấn |
|---|---|---|---|
| FR-RANK-01 | Cấu hình thuật toán (α β γ δ ε) | `ScoreCalculationService.SaveParamsAsync` + `AlgorithmParamsDto` | Validate **tổng trọng số = 1.0 ± 0.0001**; lưu JSON theo phiên bản; chỉ 1 bản ghi active (giao dịch) |
| FR-RANK-02 | Tính điểm toàn hệ thống | `ScoreCalculationService.RecalculateAllScoresAsync` | 3 SELECT (không N+1) → tính in-memory → lưu lô 20 dòng/INSERT trong 1 giao dịch |
| FR-RANK-03 | Bảng xếp hạng + lọc | `RankingService.GetRankingAsync` | CTE `ROW_NUMBER` lấy điểm mới nhất/user; competition ranking đồng điểm; lọc đơn vị/vai trò |
| FR-RANK-04 | Điểm chi tiết cá nhân | `RankingService.GetScoreDetailAsync` | Breakdown từng ấn phẩm (điểm CL/VT/GD riêng); quyền: chính mình hoặc Admin/Manager |

### 3.4. Báo cáo & tích hợp

| Mã SRS | Yêu cầu | Nơi cài đặt | Điểm nhấn |
|---|---|---|---|
| FR-REPORT-01 | Báo cáo tổng quan | `ReportService.GetOverviewAsync` + `ReportRepository` | 4 truy vấn GROUP BY tại CSDL (năm/loại/đơn vị/Top 10) |
| FR-REPORT-02 | Báo cáo cá nhân | `ReportService.GetPersonalReportAsync` | H-index + i10-index tính nội bộ; so sánh trung bình đơn vị |
| FR-REPORT-03 | Xuất CSV/JSON/BibTeX | `ReportService.ExportCsvAsync` ... | CSV escape chuẩn; BibTeX map loại ấn phẩm → `@article/@inproceedings/...` |
| FR-INT-01 | Crossref lấy metadata | `CrossrefClient.FetchByDoiAsync` | 404 → "DOI không hợp lệ"; timeout 5s → "Không thể kết nối đến Crossref" (đúng chữ Mục 8.1) |
| FR-INT-02 | OpenAlex cập nhật trích dẫn | `OpenAlexClient.TryGetCitationCountAsync` + `PublicationService.UpdateCitationsFromOpenAlexAsync` | API lỗi → **giữ dữ liệu cũ + log Warning**, không crash (Mục 8.2); nhịp gọi 100 ms chống chặn IP |

---

## 4. Workflow các chức năng chính

### 4.1. Đăng nhập (FR-USER-02)

```
UI ── LoginAsync(email, password) ──► AuthService
  │
  ├─ B1. Validate đầu vào (email + mật khẩu không rỗng)
  ├─ B2. UserRepository.FindByEmailAsync  ── không thấy ──► InvalidCredentialsException
  │       (thông báo chung chung — chống dò tài khoản)
  ├─ B3. locked_until > hiện tại?  ── có ──► AccountLockedException (kèm giờ mở khoá)
  ├─ B4. is_active = false?        ── có ──► "Tài khoản chưa được kích hoạt" (FR-USER-01)
  ├─ B5. BCrypt.Verify?
  │       ├─ SAI → tăng FailedLoginAttempts; đủ 5 lần → locked_until = now + 15 phút,
  │       │        reset bộ đếm về 0, lưu CSDL → InvalidCredentialsException
  │       └─ ĐÚNG → reset bộ đếm + mở khoá (1 UPDATE duy nhất nếu cần)
  └─ B6. Sinh phiên: SessionToken = Guid, ExpiresAt = now + 24 giờ → LoginResultDto
```

### 4.2. Thêm mới ấn phẩm (FR-PUB-01 + Mục 6.2)

```
UI ── CreateAsync(actorId, PublicationCreateRequest) ──► PublicationService
  │
  ├─ B1. actorId ≠ Guid.Empty (khách không được tạo) → PermissionDeniedException
  ├─ B2. PublicationValidator.Validate:  trường bắt buộc · DOI regex Mục 6.2
  │       · 1900 ≤ năm ≤ hiện tại + 1 · tác giả ≥ 1 · không trùng tác giả · IF ≥ 0
  │       (gộp TẤT CẢ lỗi trong 1 ValidationException — UI hiển thị một lần)
  ├─ B3. DOI đã tồn tại? → DuplicatePublicationException  (Ngoại lệ FR-PUB-01)
  ├─ B4. Đóng gói Entity: Status = Pending, CitationCount = 0
  └─ B5. Repository.AddWithAuthorshipsAsync — MỘT GIAO DỊCH (Câu 48):
          BEGIN TRAN → INSERT publications → INSERT authorship × n → COMMIT
          (lỗi → ROLLBACK toàn bộ — không bao giờ có ấn phẩm thiếu tác giả)
```

### 4.3. Phê duyệt (FR-PUB-02) — state machine

```
UI ── ApproveAsync(actorId, pubId, {accept, reason}) ──► PublicationService
  │
  ├─ B1. Nạp ấn phẩm → PublicationNotFoundException nếu thiếu
  ├─ B2. AuthorizationService.CanApproveAsync (RBAC — Admin | Manager)
  ├─ B3. Từ chối mà thiếu lý do → ValidationException
  └─ B4. Entity chuyển trạng thái (guard trong Domain):
          Pending ──Approve()──► Published        (xóa lý do từ chối)
          Pending ──Reject(reason)──► Rejected    (lưu lý do)
          khác Pending → InvalidStateTransitionException
      → UpdateStatusAsync + log Information
```

### 4.4. Tính điểm toàn hệ thống (FR-RANK-02) — tối ưu hiệu năng

```
Runner/Lịch 00:00 ── RecalculateAllScoresAsync ──► ScoreCalculationService
  │
  ├─ B1. Nạp cấu hình active → parse JSON → ValidateParams (tổng trọng số = 1.0)
  ├─ B2. Nạp ĐÚNG 3 truy vấn: GetAllApprovedAsync · ListAllAsync(authorship) · GetAllAsync(users)
  ├─ B3. Dựng cấu trúc O(1): Dictionary pubs theo id; GroupBy authorship theo user
  ├─ B4. Mỗi user → ScoreCalculator.CalculateForUser (pure in-memory, ~micro-giây)
  └─ B5. SaveBatchAsync: BEGIN TRAN → DELETE theo config_id → INSERT lô 20 dòng
          × 10 tham số (< 2100 tham số của SQL Server) → COMMIT
```

### 4.5. Tìm kiếm phân trang (FR-PUB-05 + Câu 49)

```
UI ── SearchAsync(filter) ──► PublicationService ──► PublicationRepository.SearchAsync
  │
  ├─ Phạm vi trạng thái theo quyền (FR-USER-04): công khai = Published;
  │   Admin/Manager bật "chưa công bố" → + Pending, Rejected
  ├─ WHERE dựng động nhưng 100% qua tham số (@keyword, @year_from...);
  │   ORDER BY chỉ chọn từ whitelist 3 kiểu sắp xếp
  └─ SELECT ..., COUNT(*) OVER() AS total_count,
            (SELECT STRING_AGG(u.full_name, ', ') ...) AS authors_brief
     ORDER BY ... OFFSET @offset ROWS FETCH NEXT @page_size ROWS ONLY;
```

---

## 5. Thuật toán đánh giá MCDA (Mục 5 SRS)

SRS Mục 5 chỉ định *"Nhóm thuật toán chọn là MCDA"* nhưng chưa liệt kê công thức chi tiết. Nhóm hiện thực hóa **MCDA tuyến tính có trọng số (Weighted Sum Model)** với 5 tiêu chí, toàn bộ tham số cấu hình được qua bảng `algorithm_configs` (FR-RANK-01). **Giả định mặc định do nhóm lựa chọn: trọng số đều nhau 0.2.**

### 5.1. Công thức tổng

```
TotalScore = α·Quantity + β·Quality + γ·Citation + δ·Role + ε·Recency

với  α + β + γ + δ + ε = 1.0  (bắt buộc — validate ±0.0001, FR-RANK-01)
mỗi thành phần chuẩn hóa thang 0..100 → TotalScore ∈ [0, 100] khớp DECIMAL(5,2)
```

| Trọng số | Tiêu chí | Công thức mặc định |
|---|---|---|
| **α** = 0.2 | Số lượng | `min(100, 10 × N)` — N = số ấn phẩm đã công bố |
| **β** = 0.2 | Chất lượng | Trung bình hệ số chất lượng: Q1=100, Q2=75, Q3=50, Q4=25, NA=10; thiếu quartile → tra bảng theo loại (journal=10, conference=20, book=60, chapter=40, thesis=50, report=30) |
| **γ** = 0.2 | Trích dẫn | `min(100, 2 × tổng trích dẫn)` |
| **δ** = 0.2 | Vai trò | Trung bình điểm authorship: tác giả thứ 1 = 100, thứ 2 = 70, còn lại = 50; corresponding +10 (trần 100) |
| **ε** = 0.2 | Gần đây | Trung bình `100 × (1 − tuổi/5)`; tuổi ≥ 5 năm → 0 |

### 5.2. Ví dụ kiểm chứng (chính là test case `CalculateForUser_KnownFixture_ProducesExactComponentScores`)

Giảng viên có 2 ấn phẩm: P1 (Q1, 2026, 50 trích dẫn, tác giả thứ 1) và P2 (Q2, 2022, 10 trích dẫn, tác giả thứ 2):

```
Quantity = 10×2          = 20
Quality  = (100+75)/2    = 87.50
Citation = (50+10)×2     = 120 → trần 100
Role     = (100+70)/2    = 85
Recency  = (100+20)/2    = 60          (P2 tuổi 4/5 năm → 100×(1−4/5)=20)
─────────────────────────────────────────────────────
Total    = 0.2×(20+87.5+100+85+60) = 70.50
```

### 5.3. Các chỉ số phụ (FR-REPORT-02 — tính nội bộ)

- **H-index:** sắp giảm dần theo trích dẫn, h lớn nhất thỏa `bài[i] ≥ i+1`. Ví dụ `[10,8,5,4,3] → h=4`.
- **i10-index:** đếm số bài có ≥ 10 trích dẫn.

### 5.4. Định dạng JSON cấu hình (cột `params`)

```json
{
  "weights": { "alpha": 0.2, "beta": 0.2, "gamma": 0.2, "delta": 0.2, "epsilon": 0.2 },
  "qualityMapQuartile": { "Q1": 100, "Q2": 75, "Q3": 50, "Q4": 25, "NA": 10 },
  "qualityMapPubType": { "journal_article": 10, "conference_paper": 20, "book": 60,
                          "book_chapter": 40, "thesis": 50, "technical_report": 30 },
  "quantityScorePerPublication": 10,
  "citationScorePerCitation": 2,
  "roleScoreFirstAuthor": 100, "roleScoreSecondAuthor": 70,
  "roleScoreOtherAuthor": 50, "roleScoreCorrespondingBonus": 10,
  "recencyWindowYears": 5
}
```

### 5.5. Mapping BibTeX (FR-REPORT-03)

| PublicationType | Entry BibTeX |
|---|---|
| JournalArticle | `@article` |
| ConferencePaper | `@inproceedings` |
| Book | `@book` |
| BookChapter | `@incollection` |
| Thesis | `@phdthesis` |
| TechnicalReport | `@techreport` |

---

## 6. Tuân thủ ISO/IEC 25010

Áp dụng 8 đặc tính chất lượng sản phẩm phần mềm của **ISO/IEC 25010:2011**. Bảng dưới ánh xạ từng đặc tính → quyết định thiết kế → bằng chứng kiểm chứng (file/test tương ứng).

### 6.1. Functional Suitability (Tính phù hợp chức năng)

| Yếu tố | Bằng chứng |
|---|---|
| **Functional completeness** — đủ chức năng đặc tả | Mã FR-USER-01..04, FR-PUB-01..08, FR-RANK-01..04, FR-REPORT-01..03, FR-INT-01..02 đều có cài đặt — xem ma trận Mục 3 |
| **Functional correctness** — kết quả đúng | 121 unit test pass, trong đó test "con số chuẩn" của SRS: tổng trọng số = 1.0, regex DOI, khoá 15 phút/5 lần sai, năm ≤ hiện tại + 1 |
| **Functional appropriateness** — đúng mục đích | Mỗi service đúng một phân hệ (Single Responsibility); thuật ngữ khớp 100% SRS (User, Publication, Authorship, ScoreResult...) |

### 6.2. Performance Efficiency (Hiệu năng) — chi tiết tại Mục 8

| Yếu tố | Bằng chứng |
|---|---|
| **Time behavior** | Ngân sách 50 ms/task: test `CalculateForUser_1000Publications_CompletesUnder50ms` đo bằng Stopwatch; phân trang tại CSDL OFFSET/FETCH |
| **Resource utilization** | Connection Pooling (chuỗi kết nối bất biến); reader streaming (`while ReadAsync`); INSERT theo lô 20 dòng giảm round-trip |
| **Capacity** | 1000 user × 1000 ấn phẩm (SRS Mục 4.1: ≤ 30 phút) — thiết kế 3 SELECT + O(n) in-memory dư sức |

### 6.3. Compatibility (Tương thích)

| Yếu tố | Bằng chứng |
|---|---|
| **Co-existence** | Schema namespace `dbo` riêng; tên cột snake_case đúng SRS, không trùng từ khóa hệ thống |
| **Interoperability** | Ngoại lệ + DTO là hợp đồng ổn định giữa các tầng; tích hợp ngoài qua HTTP chuẩn (Crossref/OpenAlex) có DTO riêng |

### 6.4. Usability (Khả năng sử dụng)

| Yếu tố | Bằng chứng |
|---|---|
| **Appropriateness recognizability** | Tên method bắt đầu bằng động từ, XML doc tiếng Việt trích dẫn mã FR-xxx trên **mọi** public member (policy.md Mục 4) |
| **Error protection** | ValidationException gộp mọi lỗi 1 lần trả; thông báo nghiệp vụ thân thiện, không lộ chi tiết kỹ thuật ra UI |
| **Operability** | ConsoleRunner demo full luồng nghiệp vụ; UI chỉ cần gọi service qua interface |

### 6.5. Reliability (Độ tin cậy)

| Yếu tố | Bằng chứng |
|---|---|
| **Maturity/fault tolerance** | Giao dịch ROLLBACK toàn bộ khi lỗi (Câu 48); OpenAlex lỗi không làm vỡ luồng tính điểm (Mục 8.2); JSON hỏng → DataMappingException có ngữ cảnh |
| **Recoverability** | Soft delete (FR-PUB-04) — dữ liệu ấn phẩm khôi phục được; score_results giữ lịch sử theo `calculated_at` (FR-RANK-04) |
| **Testability** | SRS Mục 4.5 yêu cầu coverage ≥ 80%: 126 test / 121 pass — xem Mục 9 |

### 6.6. Security (Bảo mật) — chi tiết tại Mục 7

| Yếu tố | Bằng chứng |
|---|---|
| **Confidentiality** | PasswordHash không bao giờ có trong DTO; connection string qua env var |
| **Integrity** | CHECK constraint CSDL (citation ≥ 0, điểm 0..100, năm 1900..2100); unique DOI/authorship; state machine chống thao tác sai trạng thái |
| **Non-repudiation/accountability** | Log mọi thay đổi dữ liệu kèm UserId + hành động (Mục 4.2 SRS) qua ILogger |
| **Authenticity** | BCrypt cost 12; khoá tài khoản server-side sau 5 lần sai |

### 6.7. Maintainability (Khả năng bảo trì)

| Yếu tố | Bằng chứng |
|---|---|
| **Modularity** | 5 project tách bạch; dependency một chiều: UI → Application → Infrastructure → Domain |
| **Reusability** | Validators dùng chung (DRY); `ScoreCalculator` pure function tái dùng cho batch + chi tiết cá nhân |
| **Analysability** | XML doc + comment workflow B1..B6; log có cấu trúc; 1 file 1 class chính |
| **Modifiability** | Trọng số MCDA, bảng hệ số, cửa sổ gần đây... nằm trong JSON cấu hình — đổi nghiệp vụ không sửa code |
| **Testability** | Toàn bộ service nhận interface qua constructor → Moq được 100% |

### 6.8. Portability (Tính khả chuyển)

| Yếu tố | Bằng chứng |
|---|---|
| **Installability** | `dotnet build` chuẩn; không phụ thuộc đường dẫn tuyệt đối; connection string cấu hình runtime |
| **Adaptability** | Mapping kiểu SRS (UUID/TEXT[]/JSONB) → SQL Server tập trung tại 2 file (EnumMapper, JsonArrayHelper) — chuyển CSDL chỉ sửa tầng Infrastructure |
| **Replaceability** | Repository giao diện chuẩn — có thể thay ADO.NET bằng EF Core/Dapper mà BLL không đổi |

---

## 7. Bảo mật

| Rủi ro | Giải pháp trong code | Địa chỉ |
|---|---|---|
| **SQL Injection** | 100% Parameterized Query; không nối chuỗi input; ORDER BY dùng whitelist enum | `*.Repository.cs`, Câu 45 |
| **Mật khẩu lộ** | BCrypt cost 12 (SRS Mục 9.1); salt tự sinh; hash không bao giờ ra ngoài BLL | `BCryptPasswordHasher` |
| **Brute-force đăng nhập** | 5 lần sai → khoá 15 phút, lưu CSDL (không client-side) | `AuthService`, FR-USER-02 |
| **Truy cập vượt quyền** | RBAC kiểm tra tầng Service (không chỉ UI); khách không có Guid → bị chặn ngay | `AuthorizationService`, FR-USER-04 |
| **Dữ liệu rác** | Validate 2 lớp (BLL + CHECK constraint); DOI regex; năm ≤ hiện tại + 1 | `PublicationValidator`, Mục 6.2 |
| **Secret hardcode** | Connection string qua `EPU_DB_CONNECTION`/appsettings; `.gitignore` chặn file secret | policy.md Mục 9 |
| **Tấn công tích hợp ngoài** | Timeout 5 giây; nhịp gọi 100 ms; lỗi → fallback an toàn | Mục 8.1/8.2 |

## 8. Hiệu năng — ngân sách 50 ms

Yêu cầu của nhóm: **mỗi task logic không vượt quá 50 ms**. Bảng ngân sách theo loại thao tác:

| Thao tác | Ngân sách | Kỹ thuật bảo đảm | Kiểm chứng |
|---|---|---|---|
| Tính MCDA 1 người dùng (≤ 1000 ấn phẩm) | < 50 ms | Pure function, Dictionary O(1), không I/O | `CalculateForUser_1000Publications_CompletesUnder50ms` ✅ (thực tế ~1–3 ms) |
| Validate DOI/email/mã số | < 1 ms | `[GeneratedRegex]` — compile-time regex | Đo trong cùng test hiệu năng |
| Xuất BibTeX 500 ấn phẩm | < 50 ms | StringBuilder, truy vấn gộp | Bộ test xuất dữ liệu |
| Tìm kiếm 1 trang (20 dòng) tại CSDL | ≤ 2 giây (SRS) / mục tiêu < 50 ms I/O | Index `IX_publications_status_year`; OFFSET/FETCH; COUNT(*) OVER(); STRING_AGG chống N+1 | Integration test (cần SQL Server thật) |
| **Ngoại lệ an toàn có chủ đích** | ~250 ms | **BCrypt cost 12** chậm có chủ ý — yêu cầu bảo mật SRS Mục 9.1, không tối ưu xuống | `BCryptPasswordHasher_HashContainsCost12` |

Các quyết định tối ưu chính:

1. **Không N+1:** tính điểm nạp toàn bộ bằng 3 SELECT; tên tác giả ở kết quả tìm kiếm dùng `STRING_AGG` trong cùng truy vấn.
2. **Phân trang tại CSDL** (Câu 49): `OFFSET...FETCH` — chỉ chuyển 20 dòng trên mạng thay vì cả bảng.
3. **INSERT theo lô:** 20 dòng × 10 tham số = 200 tham số < 2100 — giảm ~95% số round-trip khi lưu 1000 kết quả điểm.
4. **COUNT(*) OVER():** tổng số dòng lấy trong cùng 1 lần đọc, tiết kiệm 1 truy vấn đếm riêng.
5. **Index thiết kế theo truy vấn:** `IX_publications_status_year`, `UX_publications_doi` (filtered), `UX_authorship_pub_user`, `IX_score_results_user_config`.

## 9. Bộ test case

**Kết quả chạy:** `Passed! - Failed: 0, Passed: 121, Skipped: 5, Total: 126, Duration: ~2s`
Tên test theo mẫu `MethodName_Condition_ExpectedResult` (policy.md Mục 10). 5 test integration SKIP mặc định — bật bằng SQL Server thật (xem remark trong file test).

### 9.1. Xác thực & người dùng (26 test) — `AuthServiceTests`, `UserServiceTests`

| Test case | Kỳ vọng | Mã SRS |
|---|---|---|
| `Login_ValidCredentials_ReturnsSessionWith24hExpiry` | Phiên đúng 24 giờ | FR-USER-02 |
| `Login_UnknownEmail_ThrowsInvalidCredentials` | Thông báo chung chung | FR-USER-02 |
| `Login_WrongPassword_IncrementsFailedAttempts` | Bộ đếm +1 | FR-USER-02 |
| `Login_FiveFailedAttempts_LocksAccountFor15Minutes` | `locked_until` = now + 15 phút, reset bộ đếm | FR-USER-02 |
| `Login_WhileLocked_ThrowsAccountLockedWithRemainingTime` | Ném kèm giờ mở khoá | FR-USER-02 |
| `Login_LockExpired_AllowsLoginAgain` | Hết hạn khoá → đăng nhập được | FR-USER-02 |
| `Login_SuccessAfterPreviousFailures_ResetsCounter` | Reset bộ đếm về 0 | FR-USER-02 |
| `Login_InactiveAccount_ThrowsWithActivationMessage` | Chặn tài khoản chưa kích hoạt | FR-USER-01 |
| `Register_ValidRequest_CreatesInactiveUserWithHashedPassword` | `is_active=false`, hash đúng | FR-USER-01 |
| `Register_InvalidEmail/WeakPassword/Duplicate*/RoleAdminOrManager/NonexistentDepartment` | ValidationException / DuplicateUserException đúng thông điệp | FR-USER-01 |
| `ActivateUser_*`, `UpdateProfile_*`, `GetProfile_UnknownUser` | RBAC + bất biến mã số/vai trò | FR-USER-03/04 |

### 9.2. RBAC (12 test) — `AuthorizationServiceTests`

Ma trận đầy đủ: CanApprove (Admin✓ Manager✓ Lecturer✗ Student✗), CanManageUsers (chỉ Admin), CanViewAllScores (Admin✓ Manager✓), CanEdit/CanDelete theo (người nhập × trạng thái) — dùng `[Theory]` phủ tổ hợp.

### 9.3. Ấn phẩm (22 test) — `PublicationServiceTests`

| Nhóm | Test case tiêu biểu |
|---|---|
| Tạo (FR-PUB-01) | insert Pending + tác giả đúng; thiếu tiêu đề; DOI sai regex; năm > hiện tại + 1; trùng DOI; không tác giả; trùng tác giả; khách bị chặn |
| Sửa (FR-PUB-03) | người khác bị chặn; DOI mới xung đột ấn phẩm khác |
| Phê duyệt (FR-PUB-02) | Manager duyệt OK; từ chối thiếu lý do bị chặn; từ chối có lý do OK; duyệt khi đã Published → `InvalidStateTransitionException`; sinh viên bị chặn |
| Xóa (FR-PUB-04) | xóa mềm chỉ gọi `UpdateStatusAsync(Deleted)` — không có DELETE vật lý |
| Tìm kiếm (FR-PUB-05) | người thường chỉ thấy Published; Manager thấy thêm Pending/Rejected |
| Tra cứu (FR-PUB-08) | từ khóa rỗng bị chặn |
| Tích hợp (FR-INT-01/02) | DOI sai → chặn trước HTTP; DOI đúng → gọi Crossref; OpenAlex lỗi → giữ 7 trích dẫn cũ không UPDATE; OpenAlex OK → UPDATE 9 |

### 9.4. Thuật toán MCDA (13 test) — `ScoreCalculationServiceTests`

Golden fixture tính tay (Mục 5.2 tài liệu này) khớp từng decimal; trần trích dẫn 100; recency 0 khi ≥ 5 năm; corresponding +10 trần 100; fallback chất lượng theo loại ấn phẩm; **tổng trọng số ≠ 1.0 → AlgorithmConfigurationException**; trọng số âm bị chặn; lưu batch đúng `config_id` + timestamp; **hiệu năng 1000 ấn phẩm < 50 ms**.

### 9.5. Xếp hạng & báo cáo (16 test) — `RankingServiceTests`, `ReportServiceTests`

Sắp giảm dần theo điểm; đồng điểm competition ranking (1,1,3,4); lọc đơn vị/vai trò; Top N; xem điểm người khác bị chặn (FR-RANK-04); tính live khi chưa có kết quả batch; H-index 5 bộ dữ liệu `[Theory]`; i10-index; BibTeX đủ trường chuẩn; CSV escape dấu phẩy/nháy; JSON parse hợp lệ; overview gộp đúng.

### 9.6. Validator & bảo mật (9 test) — `ValidatorsAndSecurityTests`

DOI: 4 mẫu hợp lệ (gồm DOI thật trong SRS Mục 11) + 4 mẫu sai + DOI rỗng (tùy chọn); email/mã số matrix; `MaxAllowedYear = hiện tại + 1`; **BCrypt prefix `$2a$12$`** + verify đúng/sai + salt khác nhau; cây ngoại lệ kế thừa đúng `ResearchSystemException`.

### 9.7. Tích hợp HTTP (6 test) — `IntegrationClientTests`

Crossref 404 → thông báo đúng chữ "DOI không hợp lệ"; lỗi mạng → "Không thể kết nối đến Crossref"; parse thành công (tiêu đề/tạp chí/năm/tác giả); OpenAlex lỗi → null giữ dữ liệu cũ; parse `cited_by_count`; results rỗng → null.

## 10. Hướng dẫn chạy

### 10.1. Yêu cầu

- .NET 8 SDK · SQL Server 2017+ (LocalDB/Express/Full đều chạy được)

### 10.2. Build & test

```bash
dotnet build                                   # 0 error, 0 warning
dotnet test                                    # 121 pass / 5 skip (integration)
dotnet test --filter "FullyQualifiedName~AuthServiceTests"   # chạy 1 nhóm
```

### 10.3. Chạy demo end-to-end

```bash
# Windows (LocalDB — mặc định nếu không đặt biến môi trường):
dotnet run --project EPU.Research.ConsoleRunner

# Chỉ định connection string riêng:
export EPU_DB_CONNECTION="Server=localhost;Database=EPU.Research;User Id=sa;Password=***;TrustServerCertificate=True"
dotnet run --project EPU.Research.ConsoleRunner
```

ConsoleRunner sẽ tự: khởi tạo 6 bảng + seed cấu hình MCDA → đăng ký/kích hoạt 3 tài khoản → đăng nhập → nhập 3 ấn phẩm → phê duyệt 2 / từ chối 1 → tính điểm MCDA → in bảng xếp hạng → báo cáo cá nhân.

### 10.4. Bật integration test

```bash
export EPU_TEST_CONNECTION="Server=(localdb)\MSSQLLocalDB;Database=EPU.Research.Test;Trusted_Connection=True;TrustServerCertificate=True"
# Bỏ thuộc tính Skip trong EPU.Research.Tests/Integration/RepositoryIntegrationTests.cs rồi:
dotnet test --filter "Category=Integration"
```

## 11. Giả định thiết kế (Assumptions)

Theo đúng nguyên tắc policy.md Mục 1 *"nêu rõ giả định khi đặc tả chưa đủ chi tiết"*:

| # | Giả định | Lý do / dẫn chiếu |
|---|---|---|
| A1 | **CSDL = SQL Server** (lựa chọn của nhóm, khác Mục 2.4 SRS ghi MySQL) | Đã chốt với nhóm; policy.md cho phép PostgreSQL/SQL Server. Kiểu SRS (UUID/TEXT[]/JSONB) map: UNIQUEIDENTIFIER / NVARCHAR(MAX) mảng JSON / NVARCHAR(MAX) + CHECK IS JSON |
| **A2** | **DAL = ADO.NET thuần** (không EF Core) | Lựa chọn của nhóm — khớp định hướng bộ 50 câu hỏi ôn tập (Connected/Disconnected, Parameterized Query, Transaction, Paging) |
| A3 | Cột bổ sung ngoài SRS: `users.failed_login_attempts`, `users.locked_until`, `users.activated_at`, `publications.rejection_reason` | policy.md Mục 9 yêu cầu khoá tài khoản lưu CSDL; FR-USER-01 cần trạng thái chờ xác nhận; FR-PUB-02 cần lý do từ chối |
| A4 | Trọng số MCDA mặc định đều 0.2; bảng hệ số chất lượng & cửa sổ 5 năm như Mục 5 | SRS Mục 5 chưa định nghĩa — nhóm cấu hình được qua JSON, không đóng cứng trong code |
| A5 | Trích dẫn tính đủ cho mọi đồng tác giả (không chia sẻ 1/n) | Đơn giản hóa phổ biến; đổi được bằng JSON cấu hình sau này |
| A6 | Trạng thái "Chờ xác nhận" = `is_active = 0`; email xác nhận thuộc phạm vi tích hợp (desktop lab chỉ log Information) | FR-USER-01; gửi email cần SMTP server ngoài phạm vi môn học |
| A7 | Phiên đăng nhập là token GUID 24 giờ giữ trong bộ nhớ client | Desktop đơnUser; nếu cần JWT/refresh token thì mở rộng AuthService không đổi hợp đồng |
| A8 | Đăng ký tự do chỉ cho Lecturer/Student; tài khoản Admin/Manager do Admin tạo/kích hoạt | FR-USER-01 liệt kê đúng 2 vai trò này cho đăng ký |
| A9 | Batch tính điểm nạp toàn bộ ấn phẩm published vào bộ nhớ | Quy mô SRS Mục 4.1 (1000×1000) rất nhỏ; khi vượt quy mô, chuyển sang duyệt theo trang mà không đổi hợp đồng service |
| A10 | Tra cứu FR-PUB-08 dùng SQL `LIKE` + sort theo quartile thay Elasticsearch | SRS Mục 4.2/FR-PUB-05 chỉ Elasticsearch cho 1 triệu bản ghi — ngoài phạm vi lab; cấu trúc repository cho phép cắm sau |
| A11 | Tìm kiếm toàn văn dùng `LIKE '%kw%'` | Đơn giản, đủ quy mô lab; có index hỗ trợ điều kiện status/năm; nâng cấp full-text search không đổi BLL |
| A12 | Thông báo đến người phê duyệt (FR-PUB-01) ghi log Information | Chức năng notification nội bộ cần hub/cơ sở hạ tầng UI — để tầng UI đăng ký sau qua event |
