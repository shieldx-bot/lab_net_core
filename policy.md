# Bản yêu cầu chuẩn viết code (Coding Guidelines) cho AI

## Dự án: Ứng dụng desktop tra cứu tài liệu nghiên cứu & đánh giá, xếp hạng đóng góp học thuật – Trường Đại học Điện Lực

*Phiên bản .NET. Dán nguyên văn bản này vào đầu mỗi prompt yêu cầu AI viết/sửa code cho dự án.*

---

## 1. Bối cảnh & nguyên tắc chung

- Nền tảng: **.NET 8** (LTS), ngôn ngữ **C#**.
- Loại ứng dụng: **Desktop**, kiến trúc 3 lớp (Presentation – Business Logic – Data) đúng như SRS mô tả.
- UI Framework: **WPF**, dùng mô hình **MVVM**. Nếu dùng WinForms thì áp nguyên tắc tương tự nhưng vẫn tách rõ Form khỏi lớp xử lý nghiệp vụ.
- Truy xuất dữ liệu: **Entity Framework Core** (Code First), provider PostgreSQL (Npgsql) hoặc SQL Server tuỳ nhóm chọn.
- Dependency Injection: dùng `Microsoft.Extensions.DependencyInjection`, đăng ký Service/Repository tại `App.xaml.cs`.
- Nguyên tắc tối thượng: code phải phản ánh đúng domain nghiệp vụ trong SRS (User, Department, Publication, Authorship, AlgorithmConfig, ScoreResult...), không tự ý đặt tên hay cấu trúc lệch khỏi thuật ngữ đã định nghĩa trong đặc tả.
- Luôn yêu cầu AI nêu rõ **giả định** khi đặc tả chưa đủ chi tiết, thay vì tự suy diễn im lặng.

---

## 2. Tổ chức project & namespace

```
EPU.Research.sln
├── EPU.Research.UI/ # Presentation Layer (WPF)
│ ├── Views/ # XAML (PublicationListView, RankingView...)
│ ├── ViewModels/ # PublicationListViewModel, RankingViewModel...
│ ├── Converters/
│ └── App.xaml.cs # Entry point, cấu hình DI container
├── EPU.Research.Application/ # Business Logic Layer
│ ├── Services/
│ │ ├── UserService.cs, AuthService.cs
│ │ ├── PublicationService.cs
│ │ ├── RankingService.cs, ScoreCalculationService.cs
│ │ ├── ReportService.cs
│ │ └── Integration/ CrossrefClient.cs, OpenAlexClient.cs, SsoClient.cs
│ ├── DTOs/
│ ├── Validators/ # FluentValidation
│ └── Exceptions/
├── EPU.Research.Domain/ # Entity + Enum thuần, không phụ thuộc EF Core
│ ├── Entities/
│ └── Enums/
├── EPU.Research.Infrastructure/ # Data Layer
│ ├── Persistence/ ResearchDbContext.cs, Configurations/
│ └── Repositories/
└── EPU.Research.Tests/ # xUnit
```

**Quy tắc bắt buộc:**

- Code-behind WPF chỉ xử lý sự kiện UI thuần tuý; logic nghiệp vụ nằm trong ViewModel, ViewModel gọi Service — không gọi thẳng Repository/DbContext.
- Entity không được binding thẳng ra UI hay serialize ra report — luôn qua DTO.
- Mỗi namespace tương ứng rõ với một phân hệ trong SRS.
- `Domain` không reference `Infrastructure`/EF Core (giữ entity thuần, dễ test).

---

## 3. Quy tắc đặt tên (chuẩn .NET/C#)

| Đối tượng | Quy tắc | Ví dụ |
| --- | --- | --- |
| Namespace | PascalCase, phân cấp bằng `.` | `EPU.Research.Application.Services` |
| Class/Record/Enum | PascalCase | `PublicationService`, `UserRole` |
| Interface | PascalCase, tiền tố `I` | `IPublicationRepository` |
| Method | PascalCase, bắt đầu bằng động từ | `GetPublicationById` |
| Async method | hậu tố `Async` | `ApprovePublicationAsync` |
| Property public | PascalCase | `FullName`, `CitationCount` |
| Biến local/tham số | camelCase | `publicationId` |
| Field private | camelCase, tiền tố `_` | `_publicationRepository` |
| Hằng số | PascalCase | `MaxLoginAttempts = 5` |
| Enum member | PascalCase | `Pending, Published, Rejected` |
| Boolean | tiền tố Is/Has/Can/Should | `IsCorresponding` |
| Repository | hậu tố `Repository` | `ScoreResultRepository` |
| DTO | hậu tố rõ mục đích | `RankingRowDto` |
| Exception | hậu tố `Exception` | `DuplicatePublicationException` |
| ViewModel | hậu tố `ViewModel` | `RankingViewModel` |

Toàn bộ tên biến/hàm/class viết bằng tiếng Anh không dấu, kể cả khi dữ liệu nghiệp vụ là tiếng Việt. Comment/XML doc có thể viết tiếng Việt.

Ánh xạ theo lược đồ CSDL: `user_id`→`UserId`, `venue_quartile`→`VenueQuartile`, `citation_count`→`CitationCount`. Dùng `IEntityTypeConfiguration<T>` khai báo rõ `.ToTable("publications")`, `.HasColumnName("venue_quartile")` để tránh AI đoán sai mapping.

---

## 4. Comment & XML Documentation

Mọi class/method public thuộc Services, Repositories, ViewModels phải có `///` doc comment, trích dẫn mã FR-xxx liên quan:

```csharp
/// <summary>
/// Thêm mới ấn phẩm khoa học (FR-PUB-01). Lưu ở trạng thái Pending
/// và gửi thông báo đến người có quyền phê duyệt.
/// </summary>
/// <exception cref="DuplicatePublicationException">Trùng DOI/tiêu đề.</exception>
public async Task<Publication> CreatePublicationAsync(PublicationCreateRequest request, Guid createdBy)
{
 ...
}
```

Comment `//` chỉ giải thích lý do nghiệp vụ. Khi hiện thực một công thức/ràng buộc cụ thể trong SRS, trích dẫn mục tương ứng:

```csharp
// Ràng buộc định dạng DOI theo Mục 6.2 SRS
private static readonly Regex DoiPattern =
 new(@"^10\.\d{4,9}/[-._;()/:A-Z0-9]+$", RegexOptions.Compiled);
```

Không để code chết bị comment lại; TODO phải có ngữ cảnh rõ ràng. Mỗi trọng số thuật toán MCDA (α,β,γ,δ,ε — Mục 5 SRS) phải có comment nêu rõ đại diện tiêu chí nào, tổng phải bằng 1.0.

---

## 5. Cấu trúc & trình bày logic

- Single Responsibility: mỗi class/service chỉ phục vụ một phân hệ.
- Early return, giảm lồng if quá 2-3 cấp.
- DRY: logic validate dùng chung (DOI, email, mã số CB/SV) đặt trong `Validators/` (FluentValidation).
- State machine tường minh cho các trạng thái enum (`Publication.Status`...), không set trực tiếp mà không qua kiểm tra hợp lệ chuyển trạng thái.
- Async/await nhất quán toàn bộ chuỗi I/O; tuyệt đối không dùng `.Result`/`.Wait()` (dễ deadlock trong WPF do SynchronizationContext).

```csharp
public async Task ApprovePublicationAsync(Guid pubId, Guid approverId, bool accept, string? reason)
{
 var publication = await _publicationRepository.FindByIdAsync(pubId)
 ?? throw new PublicationNotFoundException(pubId);

 if (!await _authorizationService.CanApproveAsync(approverId))
 throw new UnauthorizedApprovalException(approverId); // FR-PUB-02

 if (publication.Status != PublicationStatus.Pending)
 throw new InvalidStateTransitionException(publication.Status);

 publication.Status = accept ? PublicationStatus.Published : PublicationStatus.Rejected;
 publication.RejectionReason = accept ? null : reason;
 await _publicationRepository.SaveAsync(publication);
 await _notificationService.NotifyApprovalResultAsync(publication);
}
```

---

## 6. Entity / DTO — ánh xạ đúng lược đồ CSDL (Mục 6 SRS)

- Entity (`Domain/Entities`) ánh xạ 1-1 với bảng CSDL: `User`, `Department`, `Publication`, `Authorship`, `AlgorithmConfig`, `ScoreResult`. Dùng `Guid` cho khoá chính (trừ `AlgorithmConfig.ConfigId` là `int` IDENTITY).
- Ràng buộc toàn vẹn (Mục 6.2) enforce ở cả Service lẫn CSDL: unique `(PubId, UserId)` trong `authorship`, `PublicationYear <= Năm hiện tại + 1`, `CitationCount >= 0`.
- DTO tách theo hướng dữ liệu: `PublicationCreateRequest`, `PublicationDetailResponse`, `RankingRowDto` — không trả thẳng Entity ra ViewModel/UI.

---

## 7. Xử lý ngoại lệ

```csharp
public abstract class ResearchSystemException : Exception
{
 protected ResearchSystemException(string message) : base(message) { }
}

public class DuplicatePublicationException : ResearchSystemException
{
 public DuplicatePublicationException(string doi)
 : base($"Ấn phẩm trùng lặp với DOI: {doi}") { }
}
```

Không `catch (Exception) { }` rỗng. Xử lý đúng con số/điều kiện đặc tả (khoá 15 phút sau 5 lần sai — FR-USER-02; timeout 5 giây — Mục 8.1). Tích hợp ngoài (Crossref, OpenAlex, Google Scholar) dùng try-catch + fallback đúng Mục 8.2: API không phản hồi → giữ dữ liệu cũ, log warning, không crash luồng tính điểm.

---

## 8. Logging

Dùng Serilog hoặc `Microsoft.Extensions.Logging`, không dùng `Console.WriteLine`. Mức log: Information (sự kiện nghiệp vụ), Warning (tích hợp lỗi nhưng hệ thống chạy tiếp), Error, Debug. Theo Mục 4.2 SRS: ghi log truy cập/thay đổi dữ liệu, lưu ≥ 1 năm, kèm `UserId`, `Timestamp`, `Action`, `TargetId`.

---

## 9. Bảo mật (Mục 4.2 & 9 SRS)

- Mật khẩu băm bằng **BCrypt.Net-Next**, cost factor = 12.
- Không hard-code connection string/secret — dùng `appsettings.json` + `IConfiguration`, `dotnet user-secrets` khi phát triển.
- EF Core parameterized query mặc định an toàn SQL Injection — không build raw SQL bằng nối chuỗi.
- RBAC (FR-USER-04) kiểm tra ở tầng Service, không chỉ ẩn/hiện control UI.
- Khoá tài khoản 15 phút sau 5 lần sai (FR-USER-02) lưu đếm + timestamp ở CSDL, không chỉ client.

---

## 10. Kiểm thử (coverage ≥ 80% — Mục 4.5 SRS)

xUnit + Moq. Ưu tiên test các con số cụ thể trong SRS: tổng trọng số MCDA = 1.0, regex DOI, khoá tài khoản 5 lần/15 phút, `PublicationYear <= hiện tại + 1`. Đặt tên test theo mẫu `MethodName_Condition_ExpectedResult`:

```csharp
[Fact]
public void Login_FiveFailedAttempts_LocksAccountFor15Minutes() { ... }
```

---

## 11. Format & style

Thụt lề 4 spaces, `.editorconfig` theo Microsoft C# Coding Conventions. Luôn dùng `{}` cho mọi block. `using`: `System.*` → thư viện ngoài → `EPU.Research.*`. Một file/một class chính. `record` cho DTO bất biến, `class` cho entity có hành vi. Bật `<Nullable>enable</Nullable>`.

---

## 12. Checklist trước khi AI trả code

1. ☐ Tên khớp thuật ngữ & mã FR-xxx trong SRS?
2. ☐ Namespace đúng tầng (UI/Application/Domain/Infrastructure)?
3. ☐ Có XML doc comment, trích dẫn mã yêu cầu?
4. ☐ Validate đủ ràng buộc Mục 6.2 (DOI, năm xuất bản, citation\_count)?
5. ☐ Giữ đúng các con số nghiệp vụ cụ thể, không tự đổi?
6. ☐ RBAC kiểm tra ở Service?
7. ☐ Async/await nhất quán, không `.Result`/`.Wait()`?
8. ☐ Không còn `Console.WriteLine`, catch rỗng, code chết bị comment?
9. ☐ Có gợi ý unit test cho logic quan trọng?

---

## 13. Cách dùng

Dán nguyên văn tài liệu vào đầu prompt, ví dụ:

> "Dựa trên quy tắc trên và FR-RANK-02, viết class `ScoreCalculationService` bằng C# .NET 8, WPF/MVVM cho UI, EF Core cho Data, kèm XML doc comment và gợi ý unit test xUnit."

Nên yêu cầu AI chỉ code 1 phân hệ/1 class mỗi lần để kiểm soát chất lượng tốt hơn.
