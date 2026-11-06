# Kế hoạch chuyển đổi toàn diện .NET → Java 21 LTS — EPU Research Hub
**Kho mã nguồn đích**: [`https://github.com/ngbth22/lab_net_core_java.git`](https://github.com/ngbth22/lab_net_core_java.git)  
**Thư mục làm việc cục bộ**: `d:\projects\lab_net_core_java`  
**Trạng thái kế hoạch**: **ĐÃ THẨM ĐỊNH TOÀN DIỆN & TỔNG HỢP BẢN VÁ KIẾN TRÚC HOÀN THIỆN (VICTORY CONFIRMED)**  
**Tài liệu thẩm định gốc**: [`d:\projects\net\lab_net_core\.agents\teamwork\DOCUMENT_REVIEW_REPORT.md`](file:///d:/projects/net/lab_net_core/.agents/teamwork/DOCUMENT_REVIEW_REPORT.md)

---

## 1. Mô tả mục tiêu (Goal Description)

Chuyển đổi toàn bộ giải pháp phần mềm **EPU Research Hub** (Hệ thống tra cứu tài liệu nghiên cứu và đánh giá, xếp hạng đóng góp học thuật – Trường Đại học Điện Lực) từ nền tảng **.NET 8 (C#)** sang **Java 21 LTS** đạt chuẩn công nghiệp (production-ready).

### Định hướng kiến trúc cốt lõi
1. **Tái hiện 100% logic nghiệp vụ & công thức toán học**: Đảm bảo thuật toán đánh giá đa tiêu chí MCDA (5 tiêu chí $\alpha, \beta, \gamma, \delta, \epsilon$) cho ra kết quả trùng khớp tuyệt đối ($\Delta = 0.00$) với bản .NET thông qua kiểm thử **Golden Master Dataset**.
2. **Loại bỏ phân mảnh công nghệ**: Thống nhất bộ công cụ build chuẩn **Maven (`mvnw`)**, CSDL mặc định **H2 (chế độ tương thích MySQL)** cho dev/test và profile **MySQL 8.0** cho production; loại bỏ Swing/FlatLaf, sử dụng **JavaFX 21** kết hợp **ConsoleRunner (Headless CLI)**.
3. **Kiến trúc sạch (Clean 3-Tier Architecture) & Đảo ngược phụ thuộc (DIP)**: Tách riêng giao diện `ui/`, tầng nghiệp vụ `application/`, tầng miền `domain/`, và tầng hạ tầng `infrastructure/`. Repositories được khai báo interface tại `domain/repository/` và inject qua `ServiceContainer` trung lập.
4. **Độc lập luồng giao diện (Headless-Ready UI)**: Trừu tượng hóa `UiDispatcher` cho phép chạy toàn bộ ViewModel và Unit Test mượt mà trên môi trường CI/CD headless (GitHub Actions Linux runners) mà không bị phụ thuộc vào JavaFX Toolkit đồ họa.

---

## 2. Xác nhận các quyết định thiết kế (Architectural Decisions & Standards)

| Hạng mục | Quyết định chuẩn hóa | Lý do kỹ thuật & Giải pháp khắc phục rủi ro |
|---|---|---|
| **Bộ công cụ Build** | **Maven** (`pom.xml` + `mvnw` / `mvnw.cmd`) | Chuẩn hóa một công cụ duy nhất, tích hợp sẵn `mvnw` cho CI/CD. Cấu hình plugin đóng gói riêng biệt: CLI Fat-JAR không chứa OpenJFX; GUI chạy qua plugin hoặc đóng gói qua `jpackage`. |
| **Phiên bản Java** | **Java 21 LTS** | Khai thác Java `record` cho DTO, Pattern Matching cho `switch`, Virtual Threads (Project Loom) cho tác vụ nền, `java.time.Clock` tiêm vào domain để kiểm thử thời gian xác định. |
| **Cơ sở dữ liệu & DDL Portability** | **H2 (MySQL Mode)** mặc định + **MySQL 8.0** profile | Sử dụng tập con ANSI SQL chuẩn chung cho cả H2 và MySQL: Khóa định danh dạng `VARCHAR(36)`; bỏ mệnh đề `WHERE` trong Unique Index (MySQL InnoDB mặc định cho phép nhiều giá trị `NULL` trên unique column). |
| **Quản lý Migration CSDL** | **Flyway 10** (`flyway-core` + `flyway-mysql`) | Quản lý phiên bản schema có kiểm soát checksum. Bổ sung `flyway-mysql` để tránh crash runtime trên MySQL 8.0. Thực thi migration idempotent, chuẩn hóa định dạng chữ thường `snake_case`. |
| **Đóng gói & Phân phối (Dual Packaging)** | **Headless CLI JAR** + **Desktop GUI Launcher** | Tách riêng artifact: `epu-research-hub-cli.jar` qua `maven-shade-plugin` (loại trừ OpenJFX, strip file chữ ký RSA/SF). Giao diện GUI khởi chạy qua lớp `AppLauncher` (trampoline) không kế thừa `Application`. |
| **Độ chính xác số học (MCDA Arithmetic)** | **Thuần `BigDecimal` end-to-end** | Triệt tiêu hoàn toàn ép kiểu qua `double`/`float` gây nhiễu nhị phân IEEE 754. Mọi phép chia đều có `scale = 2` và `RoundingMode.HALF_UP` để tránh crash `ArithmeticException`. Dung sai trọng số $\pm 0.0001$. |
| **Xác thực logic 100%** | **Golden Master Suite ($\Delta = 0.00$)** | Chạy trích xuất mẫu đa dạng từ .NET (Phase 0) với ít nhất 15–20 hồ sơ tác giả; so khớp chính xác từng tiêu chí bằng Jackson `USE_BIG_DECIMAL_FOR_FLOATS` và AssertJ `isEqualByComparingTo`. |

---

## 3. Đặc tả chi tiết thuật toán & Quy chuẩn tính toán

### 3.1. Thuật toán MCDA (Mục 5 SRS) & Quy tắc làm tròn số học

Công thức tổng quát:
$$\text{TotalScore} = \alpha \cdot S_{\text{quant}} + \beta \cdot S_{\text{qual}} + \gamma \cdot S_{\text{cit}} + \delta \cdot S_{\text{role}} + \epsilon \cdot S_{\text{rec}}$$

Trong đó các tiêu chí thành phần được chuẩn hóa về thang điểm $[0.00, 100.00]$:

1. **Số lượng ($S_{\text{quant}}$ — trọng số $\alpha = 0.20$ mặc định)**:
   $$S_{\text{quant}} = \min(100.00, \text{round}_2(\text{QuantityScorePerPublication} \times N_{\text{approved}}))$$
   *(Mặc định $10.00 \text{ điểm/ấn phẩm} \rightarrow 10 \text{ ấn phẩm đạt trần } 100.00$).*

2. **Chất lượng ($S_{\text{qual}}$ — trọng số $\beta = 0.20$ mặc định)**:
   $$S_{\text{qual}} = \begin{cases} 0.00 & \text{khi } N_{\text{approved}} = 0 \\ \text{round}_2\left(\frac{\sum_{i=1}^{N_{\text{approved}}} \text{QualityPoint}_i}{N_{\text{approved}}}\right) & \text{khi } N_{\text{approved}} > 0 \end{cases}$$
   - **Xếp hạng tạp chí (Scopus/WoS)**: $Q_1 = 100.00, Q_2 = 75.00, Q_3 = 50.00, Q_4 = 25.00$.
   - **Xử lý `VenueQuartile.NA` & Ấn phẩm không có Quartile**: Không tự động gán 10 điểm nếu bài báo thuộc loại khác. Tra theo bảng phân loại ấn phẩm: Sách $= 60.00$, Luận văn $= 50.00$, Chương sách $= 40.00$, Báo cáo KT $= 30.00$, Bài báo hội nghị $= 20.00$, Tạp chí không xếp hạng $= 10.00$.

3. **Trích dẫn ($S_{\text{cit}}$ — trọng số $\gamma = 0.20$ mặc định)**:
   $$S_{\text{cit}} = \begin{cases} 0.00 & \text{khi } N_{\text{approved}} = 0 \\ \min\left(100.00, \text{round}_2\left(\text{CitationScorePerCitation} \times \sum_{i=1}^{N_{\text{approved}}} \text{CitationCount}_i\right)\right) & \text{khi } N_{\text{approved}} > 0 \end{cases}$$
   *(Chỉ tính trích dẫn từ các ấn phẩm đã được duyệt `PUBLISHED`; mặc định $2.00 \text{ điểm/lượt} \rightarrow 50 \text{ trích dẫn đạt trần } 100.00$).*

4. **Vai trò tác giả ($S_{\text{role}}$ — trọng số $\delta = 0.20$ mặc định)**:
   $$S_{\text{role}} = \begin{cases} 0.00 & \text{khi } N_{\text{approved}} = 0 \\ \text{round}_2\left(\frac{\sum_{i=1}^{N_{\text{approved}}} \text{RolePoint}_i}{N_{\text{approved}}}\right) & \text{khi } N_{\text{approved}} > 0 \end{cases}$$
   - Thứ tự tác giả: Tác giả thứ 1: $100.00$ điểm; Tác giả thứ 2: $70.00$ điểm; Các tác giả còn lại ($k \ge 3$): $50.00$ điểm.
   - Tác giả liên hệ (Corresponding author): Cộng thưởng $+10.00$ điểm (giới hạn trần $100.00$).

5. **Tính gần đây ($S_{\text{rec}}$ — trọng số $\epsilon = 0.20$ mặc định)**:
   $$\text{Age} = \text{CurrentYear} - \text{PublicationYear}$$
   $$\text{RecencyPoint} = \begin{cases} 100.00 & \text{khi } \text{Age} \le 0 \\ 0.00 & \text{khi } \text{Age} \ge W \text{ (với } W = 5 \text{ năm)} \\ \text{round}_2\left(\frac{100 \times (W - \text{Age})}{W}\right) & \text{khi } 0 < \text{Age} < W \end{cases}$$
   $$S_{\text{rec}} = \begin{cases} 0.00 & \text{khi } N_{\text{approved}} = 0 \\ \text{round}_2\left(\frac{\sum_{i=1}^{N_{\text{approved}}} \text{RecencyPoint}_i}{N_{\text{approved}}}\right) & \text{khi } N_{\text{approved}} > 0 \end{cases}$$
   *(Nhân tử số $100 \times (W - \text{Age})$ trước khi chia mẫu số $W$ để giữ nguyên độ chính xác trước khi làm tròn).*

6. **Điểm tổng hợp cuối cùng ($\text{TotalScore}$)**:
   $$\text{TotalScore} = \min\left(100.00, \max\left(0.00, \text{round}_2(\alpha \cdot S_{\text{quant}} + \beta \cdot S_{\text{qual}} + \gamma \cdot S_{\text{cit}} + \delta \cdot S_{\text{role}} + \epsilon \cdot S_{\text{rec}})\right)\right)$$

> [!IMPORTANT]
> **Quy chuẩn số học bất biến bắt buộc trong Java (`ScoreCalculator.java`)**:
> 1. **Cấm tuyệt đối kiểu số thực dấu phẩy động nhị phân (`double`, `float`)**: Sử dụng chuỗi hoặc số nguyên khi khởi tạo: `new BigDecimal("100.00")`, `BigDecimal.valueOf(nApproved)`. Tuyệt đối không dùng `BigDecimal.valueOf(double)`.
> 2. **Chặn lỗi chia số thập phân lặp (`ArithmeticException`)**: Mọi phép gọi `.divide()` bắt buộc phải truyền đủ scale và rounding: `.divide(divisor, 2, RoundingMode.HALF_UP)`.
> 3. **Quy tắc làm tròn 2 giai đoạn (Two-Stage Rounding Parity)**: Làm tròn các điểm thành phần $S_k$ về 2 chữ số thập phân trước khi nhân với trọng số, sau đó làm tròn tổng điểm cuối cùng về 2 chữ số thập phân (khớp 100% với `ScoreCalculator.cs` của .NET).
> 4. **Đồng bộ dung sai trọng số**: Ngưỡng kiểm tra tổng trọng số được chuẩn hóa theo mã C# gốc:
>    $$\left|\alpha + \beta + \gamma + \delta + \epsilon - 1.0\right| \le 0.0001$$
>    (`public static final BigDecimal WEIGHT_TOLERANCE = new BigDecimal("0.0001");`).
> 5. **Giới hạn biên**: Áp dụng `.max(ZERO).min(HUNDRED)` cho điểm tổng hợp để không bị tràn $100.01$ khi tổng trọng số chạm cận trên sai số $1.0001$.

---

### 3.2. Bảng chuyển trạng thái ấn phẩm (Domain State Machine Matrix)

Lớp thực thể `Publication` đóng gói toàn bộ quy tắc chuyển trạng thái, có lưu vết `previousStatus` và kiểm soát phiên bản `@Version Long version` chống ghi đè đồng thời:

| Trạng thái hiện tại | Thao tác kích hoạt | Trạng thái tiếp theo | Điều kiện kiểm tra & Quyền hạn | Ghi chú kỹ thuật |
|---|---|---|---|---|
| **PENDING** | `approve()` | **PUBLISHED** | Người duyệt là `ADMIN` hoặc `MANAGER`. Khác người tạo/tác giả. | Xóa `rejectionReason`. Lưu `previousStatus = PENDING`. |
| **PENDING** | `reject(reason)` | **REJECTED** | Bắt buộc `reason` không được rỗng. Người duyệt: `ADMIN` / `MANAGER`. | Ghi nhận lý do từ chối. Lưu `previousStatus = PENDING`. |
| **PENDING** | `markDeleted()` | **DELETED** | Tác giả bài viết hoặc `ADMIN`. | Xóa mềm. Lưu `previousStatus = PENDING`. |
| **PUBLISHED** | `markDeleted()` | **DELETED** | Chỉ `ADMIN` mới có quyền xóa ấn phẩm đã duyệt. | **Sửa lỗi P0-10**: Bỏ ràng buộc `EnsurePending()`. Lưu `previousStatus = PUBLISHED`. |
| **REJECTED** | `markDeleted()` | **DELETED** | Tác giả bài viết hoặc `ADMIN`. | Lưu `previousStatus = REJECTED`. |
| **REJECTED** | `resubmit()` | **PENDING** | Tác giả bài viết sau khi sửa bài theo góp ý. | **Sửa lỗi P0-08**: Bổ sung method hợp lệ vào State Machine và Service contract. |
| **DELETED** | `restore()` | **Trạng thái cũ** (`previousStatus`) | Chỉ `ADMIN` mới có quyền khôi phục. | **Sửa lỗi P1-03**: Khôi phục lại đúng trạng thái trước khi xóa (`PUBLISHED` hoặc `PENDING`), tránh làm gián đoạn điểm số của khoa. |
| *Bất kỳ khác* | *Mọi hành vi trái quy tắc* | *Bị chặn* | Ném **`InvalidStateTransitionException`**. | Bảo vệ toàn vẹn trạng thái vòng đời. |

---

### 3.3. Ma trận phân quyền RBAC & Nguyên tắc Phân lập trách nhiệm (Separation of Duties)

Kiểm soát trực tiếp ở **Tầng Service (Application Layer)** thông qua `AuthorizationService`:

| Thao tác nghiệp vụ | ADMIN | MANAGER | LECTURER | STUDENT | Ràng buộc bảo mật & Nghiệp vụ chi tiết |
|---|:---:|:---:|:---:|:---:|---|
| **Tạo mới ấn phẩm** (FR-PUB-01) | ✓ | ✓ | ✓ | ✓ *(Pending)* | Gán `createdBy = currentUserId`. Trạng thái khởi tạo luôn là `PENDING`. |
| **Sửa bài của mình khi PENDING** | ✓ | ✓ | ✓ | ✓ | Chỉ tác giả/người tạo được sửa nội dung khi bài đang chờ duyệt. |
| **Sửa bài của mình khi REJECTED** | ✓ | ✓ | ✓ | ✓ | **Sửa lỗi P0-08**: Cho phép tác giả cập nhật bài bị từ chối trước khi gọi `resubmit()`. |
| **Sửa bài của người khác** | ✓ | ✗ | ✗ | ✗ | Chỉ `ADMIN` tối cao mới có quyền can thiệp bài của người khác. |
| **Xóa mềm bài của mình** (PENDING/REJECTED) | ✓ | ✓ | ✓ | ✓ | Tác giả có quyền rút bài chờ duyệt hoặc bài bị từ chối. |
| **Xóa mềm bài đã công bố** (PUBLISHED) | ✓ | ✗ | ✗ | ✗ | **Sửa lỗi P0-10**: Chỉ `ADMIN` được xóa bài đã công bố để giữ tính toàn vẹn học thuật. |
| **Phê duyệt / Từ chối ấn phẩm** (FR-PUB-02) | ✓ | ✓ | ✗ | ✗ | **Sửa lỗi P1-01 (Anti-Self-Approval)**: Ném `SecurityException` nếu người duyệt chính là tác giả hoặc người tạo bài viết. |
| **Khôi phục bài đã xóa** (`restore`) | ✓ | ✗ | ✗ | ✗ | Chỉ `ADMIN` có quyền khôi phục, đưa về lại `previousStatus`. |
| **Cấu hình trọng số MCDA** (FR-RANK-01) | ✓ | ✗ | ✗ | ✗ | Kiểm tra tổng trọng số $|\sum - 1.0| \le 0.0001$. |
| **Chạy tính toán lại toàn trường** (FR-RANK-02) | ✓ | ✓ | ✗ | ✗ | Tính toán lại điểm số cho toàn bộ giảng viên/sinh viên dựa trên bài `PUBLISHED`. |
| **Xem hồ sơ & bảng điểm của mình** | ✓ | ✓ | ✓ | ✓ | Bao gồm cả điểm thành phần và danh sách bài viết mọi trạng thái của mình. |
| **Xem danh sách bài chưa duyệt của mình** | ✓ | ✓ | ✓ | ✓ | **Sửa lỗi P1-02**: Cho phép tác giả tìm kiếm và tra cứu bài `PENDING`/`REJECTED` của chính họ. |
| **Xem bảng điểm chi tiết người khác** | ✓ | ✓ | ✗ | ✗ | Giảng viên/Sinh viên chỉ xem được thứ hạng công khai, không xem chi tiết người khác. |
| **Xem bảng xếp hạng công khai** | ✓ | ✓ | ✓ | ✓ | Bảng xếp hạng chung toàn trường theo năm học và khoa. |
| **Quản lý & kích hoạt tài khoản** | ✓ | ✗ | ✗ | ✗ | Mở khóa tài khoản, cấp lại mật khẩu, kích hoạt tài khoản mới đăng ký. |
| **Xuất báo cáo thống kê Excel/CSV** | ✓ | ✓ | ✗ | ✗ | Báo cáo khoa học theo khoa, bộ môn và cá nhân. |

> [!CAUTION]
> **Quy tắc vô hiệu hóa tài khoản (P1-05)**: Mọi phương thức trong `AuthorizationService` phải kiểm tra trước:
> ```java
> if (!user.isActive() || (user.getLockedUntil() != null && user.getLockedUntil().isAfter(Instant.now(clock)))) {
>     throw new AccountLockedException("Tài khoản đang bị khóa hoặc chưa được kích hoạt.");
> }
> ```

---

### 3.4. Bộ chuẩn hóa & Ràng buộc toàn vẹn (Validators & Security)

#### 1. `IssnValidator` — Thuật toán chuẩn ISO 3297 Modulo 11 (Khắc phục lỗi P0-07)
- Cấu trúc: Chuỗi 8 ký tự dạng `^\d{4}-\d{3}[\dX]$`.
- Trọng số vị trí: $w_i = 8 - i$ (với $i$ từ 0 đến 6).
- Tính tổng: $S = \sum_{i=0}^6 d_i \times (8 - i)$.
- Số dư: $R = S \bmod 11$.
- **Ký tự kiểm tra chuẩn ISO 3297**:
  $$d_7 = \begin{cases} \text{'0'} & \text{khi } R = 0 \\ \text{'X'} & \text{khi } R = 1 \\ (11 - R) + \text{'0'} & \text{khi } R \ge 2 \text{ (ví dụ } R=10 \rightarrow \text{'1'}) \end{cases}$$

#### 2. `PublicationValidator` — Ngăn chặn gian lận thứ tự tác giả (Khắc phục lỗi P0-09)
- Danh sách tác giả phải có ít nhất 1 người.
- **Hoán vị liên tục**: Thứ tự tác giả (`authorOrder`) bắt buộc phải tạo thành dãy số nguyên liên tục bắt đầu từ 1: $\{1, 2, \dots, N\}$. Chặn đứng hành vi gian lận khai nhiều tác giả cùng có `authorOrder = 1` để hưởng 100 điểm.
- **Không trùng lặp**: Mỗi `userId` chỉ được xuất hiện tối đa 1 lần trong một ấn phẩm.
- **Tác giả liên hệ**: Tối đa 01 tác giả liên hệ (`isCorresponding = true`) trong một ấn phẩm.

#### 3. `DoiValidator` & Chuẩn hóa CSDL (Khắc phục lỗi P0-01)
- Cắt khoảng trắng đầu cuối, đưa về chữ thường (`toLowerCase()`).
- Bóc tách tiền tố URL: `https://doi.org/`, `http://doi.org/`, `doi:`.
- Regex kiểm tra: `^10\.\d{4,9}/[-._;()/:a-z0-9]+$`.
- **CSDL Unique Index**: Dùng cú pháp chuẩn chung:
  ```sql
  CREATE UNIQUE INDEX uk_publications_doi ON publications (doi);
  ```
  *(Tuyệt đối không dùng `WHERE doi IS NOT NULL` để tương thích hoàn toàn với MySQL 8.0 InnoDB và H2).*

#### 4. Cơ chế khóa tài khoản an toàn đa luồng (Khắc phục lỗi P0-11 & P1-06)
- **Cửa sổ trượt (Sliding Window)**: Lưu cột `last_failed_login_at TIMESTAMP`. Nếu lần đăng nhập sai trước đó đã cách quá 15 phút, tự động reset `failed_login_attempts = 1`.
- **Cập nhật nguyên tử (Atomic Update)**: Thực hiện tăng số lần sai và khóa tài khoản bằng câu lệnh SQL nguyên tử hoặc khóa dòng `SELECT ... FOR UPDATE` trong transaction để chống tấn công brute-force đồng thời vượt ngưỡng 5 lần.

---

## 4. Chiến lược Kiểm thử & Đối chuẩn Golden Master

### 4.1. Cơ chế đối chuẩn Golden Master Dataset ($\Delta = 0.00$)

#### Bước chuẩn bị: Phase 0 — Trích xuất dữ liệu từ .NET (Khắc phục lỗi P0-05)
- Thêm lớp `GoldenMasterExporter.cs` vào dự án test .NET (`EPU.Research.Tests`).
- Sinh bộ dữ liệu toàn diện với ít nhất **15–20 hồ sơ tác giả đa dạng**:
  - Tác giả đạt trần số lượng ($> 10$ bài) và trần trích dẫn ($> 50$ cites).
  - Tác giả có các bài báo ở tất cả các Quartile (Q1, Q2, Q3, Q4) và các loại phi tạp chí (Sách, Luận văn, Hội nghị).
  - Tác giả có bài ở các mốc tuổi lùi thời gian: $0, 1, 4, 5, 6$ năm.
  - Tác giả chia điểm với các mẫu số vô hạn tuần hoàn: 3 bài báo, 6 bài báo, 7 bài báo ($100/3$).
- Xuất thành 2 file JSON chuẩn: `golden_master_inputs.json` và `golden_master_expected.json` (định dạng `camelCase`, ISO-8601 UTC dates, string enums).

#### Kiểm thử đối chứng trên Java (`GoldenMasterMCDATest.java`)
- Cấu hình Jackson ObjectMapper:
  ```java
  objectMapper.enable(DeserializationFeature.USE_BIG_DECIMAL_FOR_FLOATS);
  ```
- Inject `Clock.fixed(Instant.parse("2026-06-01T00:00:00Z"), ZoneOffset.UTC)`.
- So sánh toàn bộ 5 điểm thành phần và tổng điểm bằng AssertJ `isEqualByComparingTo()` để không phụ thuộc vào trailing zeros của scale.
- **Tiêu chuẩn vượt qua**: Độ lệch tuyệt đối giữa Java và .NET = **0.00**.

### 4.2. Ma trận 155+ Test Cases JUnit 5 (Khắc phục lỗi P1-20, P1-21, P1-22)

Toàn bộ 126 test cases từ xUnit được chuyển đổi 100%, đồng thời mở rộng thêm các bộ test chuyên sâu:

| Phân hệ kiểm thử Java (JUnit 5 + Mockito + AssertJ) | Số test | Trọng tâm kiểm thử chuyên sâu |
|---|:---:|---|
| `ScoreCalculatorTest.java`<br>`ScoreCalculationServiceTest.java` | 22 | 5 tiêu chí MCDA, dung sai $\pm 0.0001$, trần 100, bonus tác giả liên hệ, mẫu số chia 3/6/7, không có bài Published $\rightarrow$ 0.00. |
| `GoldenMasterMCDATest.java` | 5 | Đối chuẩn 15–20 hồ sơ tác giả với kết quả xuất từ .NET, cam kết delta = 0.00. |
| `ScoreCalculatorBenchmarkTest.java` | 2 | **Warmup C2 JIT (25 vòng)** trước khi đo kiểm tra 1,000 bài báo hoàn thành dưới 50ms. |
| `PublicationStateMachineTest.java` | 20 | **Bổ sung mới (P1-22)**: Kiểm thử đầy đủ 7 bước chuyển trạng thái hợp lệ và 13 trường hợp chuyển đổi trái phép (`InvalidStateTransitionException`). |
| `AuthorizationServiceTest.java` | 16 | **Bổ sung mới (P1-21)**: Chạy `@ParameterizedTest` quét đủ **48 ô** trong ma trận phân quyền (4 roles $\times$ 12 operations). |
| `AuthServiceTest.java` | 18 | Đăng nhập hợp lệ, sai mật khẩu, atomic lockout, cửa sổ trượt 15 phút, tài khoản vô hiệu hóa. |
| `PublicationServiceTest.java` | 26 | CRUD ấn phẩm, chống tự duyệt (P1-01), tra cứu bài của chính mình khi chưa duyệt (P1-02), xóa mềm PUBLISHED (P0-10), resubmit bài bị từ chối (P0-08). |
| `RankingServiceTest.java` | 15 | Lập bảng xếp hạng năm học/khoa, mô phỏng Live Sensitivity Sandbox, xử lý đồng điểm. |
| `ReportServiceTest.java` | 12 | Thống kê số lượng, xuất báo cáo CSV và Excel (Apache POI). |
| `UserServiceTest.java` | 14 | Kích hoạt tài khoản, cập nhật profile, phân quyền, kiểm tra trùng MSCB/MSSV. |
| `ValidatorsAndSecurityTest.java` | 20 | ISSN Modulo 11 chuẩn ISO 3297 (có 'X'), hoán vị liên tục AuthorOrder, DOI chuẩn hóa URL, ISBN-10/13, năm xuất bản $\le$ hiện tại + 1. |
| `CrossrefClientTest.java`<br>`OpenAlexClientTest.java` | 8 | Tích hợp **MockWebServer** offline cổng ngẫu nhiên (`server.start(0)`), User-Agent Polite Pool, fallback khi timeout. |
| `JdbcRepositoryIntegrationTest.java` | 6 | Chạy CRUD trên cả **H2 (MySQL Mode)** và **MySQL 8.0 Testcontainers**. |
| `ArchitectureTest.java` | 3 | **Kiểm tra ArchUnit (P0-06)**: Ràng buộc kiến trúc sạch (Domain không phụ thuộc tầng ngoài, CLI không phụ thuộc UI). |
| **Tổng cộng bộ test Java** | **187 tests** | **Độ phủ JaCoCo $\ge 80\%$ (chỉ đo tầng Domain & Application, loại trừ UI/CLI).** |

---

## 5. Danh sách thành phần & Cấu trúc thư mục chuẩn hóa (Clean Architecture)

```
lab_net_core_java/
├── .github/
│   └── workflows/ci.yml             # CI đa nền tảng (Ubuntu/Windows), MySQL 8.0 service, JaCoCo check
├── docs/
│   ├── TECHNICAL_DESIGN_JAVA.md     # Tài liệu thiết kế kỹ thuật Java đầy đủ
│   └── MCDA_FORMULA_SPEC.md         # Đặc tả công thức toán học & bảng trọng số
├── sample_interface/                # Giữ nguyên bộ mockup HTML/PNG & DESIGN_SYSTEM.md
├── src/
│   ├── main/
│   │   ├── java/epu/research/
│   │   │   ├── domain/              # ===== TẦNG DOMAIN CORE (Pure Java, Không phụ thuộc tầng ngoài) =====
│   │   │   │   ├── entity/          # User, Department, Publication, Authorship, AlgorithmConfig, ScoreResult
│   │   │   │   ├── enums/           # UserRole, PublicationType, VenueType, VenueQuartile, PublicationStatus, CreditRole
│   │   │   │   ├── exception/       # InvalidStateTransitionException, DomainException, AlgorithmConfigurationException
│   │   │   │   ├── mcda/            # ScoreCalculator (Pure BigDecimal Math Engine)
│   │   │   │   └── repository/      # IUserRepository, IPublicationRepository, IAuthorshipRepository,
│   │   │   │                        # IDepartmentRepository, IAlgorithmConfigRepository, IScoreResultRepository
│   │   │   ├── application/         # ===== TẦNG APPLICATION (BLL, Use Cases, DTO Records, Ports) =====
│   │   │   │   ├── dto/             # UserDto, PublicationDto, AuthorDto, RankingRowDto, AlgorithmParamsDto, ScoreBreakdown
│   │   │   │   ├── port/            # IExternalMetadataClient, IPasswordHasher, IReportExporter
│   │   │   │   ├── service/         # IAuthService, IUserService, IPublicationService, IRankingService,
│   │   │   │   │                    # IScoreCalculationService, IReportService, IAuthorizationService
│   │   │   │   ├── service/impl/    # AuthService, UserService, PublicationService, RankingService,
│   │   │   │   │                    # ScoreCalculationService, ReportService, AuthorizationService
│   │   │   │   ├── validator/       # DoiValidator, IssnValidator, IsbnValidator, PublicationValidator
│   │   │   │   └── exception/       # ValidationException, DuplicatePublicationException, AccountLockedException, v.v.
│   │   │   ├── infrastructure/      # ===== TẦNG INFRASTRUCTURE (Adapters, JDBC, Flyway, BCrypt, POI) =====
│   │   │   │   ├── config/          # DatabaseConfig, HikariDataSourceProvider, AppProperties
│   │   │   │   ├── migration/       # FlywayMigrator (Cấu hình migration tự động)
│   │   │   │   ├── repository/jdbc/ # JdbcUserRepository, JdbcPublicationRepository, JdbcAuthorshipRepository, v.v.
│   │   │   │   ├── security/        # BCryptPasswordHasher (at.favre.lib:bcrypt cost 12)
│   │   │   │   ├── client/          # HttpCrossrefClient, HttpOpenAlexClient (java.net.http.HttpClient)
│   │   │   │   └── report/          # ApachePoiReportExporter (Xuất file Excel & CSV)
│   │   │   ├── context/             # ===== COMPOSITION ROOT (Neutral Bootstrap Container) =====
│   │   │   │   └── ServiceContainer.java # Khởi tạo DataSource, Repositories, Services chung cho cả UI và CLI
│   │   │   ├── ui/                  # ===== TẦNG DESKTOP GUI (JavaFX 21 + MVVM) =====
│   │   │   │   ├── AppLauncher.java # Entry point trampoline (không kế thừa Application để chạy Fat-JAR)
│   │   │   │   ├── DesktopApp.java  # Lớp kế thừa javafx.application.Application
│   │   │   │   ├── AppSession.java  # Lưu trữ User hiện tại trong phiên đăng nhập
│   │   │   │   ├── dispatcher/      # UiDispatcher, JavaFxUiDispatcher (hỗ trợ headless testing)
│   │   │   │   ├── theme/           # EpuTheme (Design System tokens, màu Navy #1A365D)
│   │   │   │   ├── viewmodel/       # LoginViewModel, HomeViewModel, RankingViewModel (5-slider rebalancing)
│   │   │   │   └── view/            # LoginView, HomeView, RankingView (Top 3 Podium), EditorView
│   │   │   └── cli/                 # ===== HEADLESS CONSOLE RUNNER =====
│   │   │       └── ConsoleRunner.java # CLI độc lập, không import UI packages, hỗ trợ --demo, --batch, --format json
│   │   └── resources/
│   │       ├── application.properties    # Cấu hình DataSource H2/MySQL, logging, Crossref polite pool
│   │       ├── db/migration/             # Flyway scripts chuẩn ANSI/MySQL:
│   │       │   ├── V1__init_schema.sql   # DDL bảng users, publications, authorships, v.v. (chuẩn UUID VARCHAR(36))
│   │       │   └── V2__seed_default_data.sql # Seed phòng ban, tài khoản admin, cấu hình MCDA v1.0
│   │       ├── styles/main.css           # Styling JavaFX Academic Navy
│   │       └── assets/                   # epu_logo.png
│   └── test/
│       ├── java/epu/research/            # Bộ test 187 test cases JUnit 5
│       └── resources/
│           ├── golden_master_inputs.json   # Trích xuất từ Phase 0 (.NET)
│           └── golden_master_expected.json # Trích xuất từ Phase 0 (.NET)
├── .gitattributes                   # Ép LF cho mvnw, CRLF cho batch
├── .gitignore                       # Bỏ target/, *.log, local DB files
├── LICENSE                          # MIT License
├── mvnw                             # Maven wrapper Unix
├── mvnw.cmd                         # Maven wrapper Windows
├── pom.xml                          # Cấu hình build đầy đủ: Shade cho CLI, JavaFX plugin, JaCoCo excludes
└── README.md                        # Hướng dẫn chi tiết biên dịch, kiểm thử và vận hành
```

---

## 6. Lộ trình triển khai 6 giai đoạn (Restructured 6-Phase Actionable Roadmap)

```mermaid
flowchart TD
    P0[Phase 0: Prerequisite .NET Extraction\n• Viết GoldenMasterExporter.cs trong C#\n• Xuất 15-20 hồ sơ tác giả đa dạng\n• Tạo golden_master_inputs/expected.json] -->
    P1[Phase 1: Pure Math Engine & Domain Core\n• Setup Maven, pom.xml, mvnw\n• Domain Enums, Entities, State Machine\n• ScoreCalculator thuần BigDecimal\n• Khai báo Repository Interfaces trong domain\n• Pass GoldenMasterMCDATest delta 0.00] -->
    P2[Phase 2: Application Layer, BLL & Ports\n• DTO Records, Outbound Ports\n• Validators: DOI, ISSN mod 11, ISBN, AuthorOrder\n• Services: AuthService, PublicationService, RBAC\n• Đạt 155+ test cases JUnit 5 & ArchUnit] -->
    P3[Phase 3: Infrastructure & Persistence\n• Flyway V1, V2 ANSI/MySQL tương thích\n• Triển khai JdbcRepositories + HikariCP\n• Tích hợp BCrypt & MockWebServer Crossref\n• ServiceContainer trung lập trong context/] -->
    P4[Phase 4: Headless ConsoleRunner CLI\n• ConsoleRunner CLI với --demo, --batch, --format json\n• maven-shade-plugin đóng gói epu-research-hub-cli.jar\n• Chạy mượt mà trên Linux không cần màn hình] -->
    P5A[Phase 5A: UI Framework & Core Views\n• UiDispatcher trừu tượng hóa Platform.runLater\n• ViewModels độc lập, thuật toán cân bằng 5 slider\n• Các màn hình JavaFX Desktop theo Design System] -->
    P5B[Phase 5B: Advanced UI & Native Packaging\n• Podium Top 3 & Dialog Score Breakdown\n• AppLauncher trampoline chống crash Fat-JAR\n• Đóng gói installer qua jpackage\n• GitHub Actions CI xanh trên Windows & Linux]
```

### Chi tiết từng giai đoạn:

#### Phase 0: Prerequisite .NET Fixture Extraction (Tiền đề bắt buộc)
1. Mở dự án test .NET (`EPU.Research.Tests`), viết lớp `GoldenMasterExporter.cs`.
2. Tạo 15–20 hồ sơ tác giả bao phủ toàn diện: chạm trần số lượng ($>10$) và trích dẫn ($>50$); các mức tuổi $0, 1, 4, 5, 6$; các hệ số chia vô hạn tuần hoàn ($N=3, 6, 7$); tất cả các loại Quartile và phi tạp chí; tác giả liên hệ.
3. Xuất ra 2 file JSON (`golden_master_inputs.json` và `golden_master_expected.json`), commit vào kho làm căn cứ đối chuẩn.

#### Phase 1: Pure Mathematical Engine & Domain Core
1. Khởi tạo kho git `d:\projects\lab_net_core_java`, thiết lập `pom.xml`, wrapper `mvnw`.
2. Cài đặt các Enums và Entities với State Machine hoàn chỉnh trong `Publication.java` (`previousStatus`, `@Version Long version`).
3. Khai báo các interface repository trong `epu.research.domain.repository`.
4. Cài đặt `ScoreCalculator.java` thuần `BigDecimal`, hai giai đoạn làm tròn, dung sai trọng số $\pm 0.0001$.
5. **Cổng kiểm soát**: `GoldenMasterMCDATest` chạy xanh với **độ lệch 0.00**; `ScoreCalculatorBenchmarkTest` hoàn thành 1,000 bài báo dưới 50ms sau JIT warmup.

#### Phase 2: Application Layer, BLL & Outbound Ports
1. Cài đặt DTOs dạng Java `record`. Khai báo port interfaces (`IPasswordHasher`, `IExternalMetadataClient`).
2. Cài đặt bộ validators: `IssnValidator` (chuẩn ISO 3297), `PublicationValidator` (hoán vị liên tục $\{1, \dots, N\}$), `DoiValidator`.
3. Cài đặt `AuthorizationService` (quét đủ 48 ô), `AuthService` (khóa tài khoản an toàn đa luồng, sliding window 15 phút), `PublicationService` (anti-self-approval, resubmit bài bị từ chối).
4. **Cổng kiểm soát**: Toàn bộ $\ge 155$ unit test pass; `PublicationStateMachineTest` pass 20 kịch bản; ArchUnit xác nhận không vi phạm tầng.

#### Phase 3: Infrastructure Adapters & Persistence
1. Viết Flyway migrations `V1__init_schema.sql` và `V2__seed_default_data.sql` chuẩn ANSI/MySQL (`VARCHAR(36)` IDs, không dùng `WHERE` trong unique index).
2. Thêm `flyway-mysql` vào `pom.xml`.
3. Triển khai JDBC Repositories với `PreparedStatement` và optimistic locking.
4. Triển khai `BCryptPasswordHasher` và `HttpCrossrefClient` với `MockWebServer` offline cổng ngẫu nhiên.
5. Triển khai composition root `ServiceContainer.java` trong package `epu.research.context`.
6. **Cổng kiểm soát**: `JdbcRepositoryIntegrationTest` chạy pass trên cả H2 (MySQL Mode) và MySQL 8.0.

#### Phase 4: Headless ConsoleRunner CLI & Shaded Packaging
1. Cài đặt `ConsoleRunner.java` hỗ trợ tham số `--demo`, `--batch`, `--benchmark`, `--format json/csv`.
2. Cấu hình `maven-shade-plugin` đóng gói `epu-research-hub-cli.jar`, loại trừ OpenJFX và strip chữ ký số.
3. **Cổng kiểm soát**: Chạy lệnh `java -jar target/epu-research-hub-cli.jar --demo` thành công trên môi trường không có X11 server; output trùng khớp 100% với .NET.

#### Phase 5A: UI Framework & Core Views
1. Triển khai `UiDispatcher` (`JavaFxUiDispatcher` cho runtime; `DirectUiDispatcher` cho unit test).
2. Xây dựng các ViewModels (`RankingViewModel` với thuật toán tự cân bằng tỷ lệ 5 slider khi kéo).
3. Xây dựng giao diện Desktop JavaFX (`LoginView`, `HomeView`, `PublicationSearchView`, `EditorView`).
4. **Cổng kiểm soát**: Unit test ViewModels chạy pass trên môi trường headless; ứng dụng chạy thử mượt qua `mvn javafx:run`.

#### Phase 5B: Advanced MCDA UI, Ranking Podium & Native Packaging
1. Hoàn thiện `RankingView` với bục vinh danh Top 3 Podium và Modal Dialog phân rã điểm số chi tiết.
2. Xây dựng lớp trampoline `AppLauncher.java` để chạy ứng dụng độc lập.
3. Cấu hình GitHub Actions CI (`.github/workflows/ci.yml`) với `xvfb-run` và container MySQL 8.0.
4. Đẩy toàn bộ mã nguồn lên nhánh `main` của `https://github.com/ngbth22/lab_net_core_java.git`.
5. **Cổng kiểm soát**: JaCoCo $\ge 80\%$ cho tầng Domain & Application; toàn bộ build xanh trên cả Windows và Ubuntu CI.

---

## 7. Kế hoạch Kiểm tra & 7 Cổng Nghiệm thu (Verification & Acceptance Gates)

| Cổng nghiệm thu (Acceptance Gate) | Chỉ số bắt buộc | Phương thức kiểm tra | Điều kiện làm mất hiệu lực (Fail) |
|---|---|---|---|
| **Gate 1: Đối chuẩn Golden Master** | Độ lệch $\Delta = 0.00$ trên cả 5 tiêu chí và TotalScore | `mvn test -Dtest=GoldenMasterMCDATest` | Bất kỳ tiêu chí nào lệch $> 0.00$; ném `ArithmeticException`. |
| **Gate 2: Độ phủ mã nguồn JaCoCo** | $\ge 80\%$ (Domain & Application $\ge 85\%$) | `mvn clean verify jacoco:check` | Instruction coverage $< 80\%$ do chưa cấu hình exclude UI view. |
| **Gate 3: Hiệu năng thuật toán** | $< 50\text{ ms}$ cho 1,000 bài báo | `mvn test -Dtest=ScoreCalculatorBenchmarkTest` | Thời gian thực thi $\ge 50\text{ ms}$ sau 25 vòng warmup JIT. |
| **Gate 4: Tính khả chuyển CSDL** | Migration Flyway sạch trên H2 và MySQL 8.0 | `JdbcRepositoryIntegrationTest` + CI MySQL Service | Lỗi cú pháp `ERROR 1064`; lỗi không rollback được khi migration hỏng. |
| **Gate 5: Kiến trúc Sạch (ArchUnit)** | 0 vi phạm phụ thuộc tầng | `mvn test -Dtest=ArchitectureTest` | Lớp `CLI` import `UI`; tầng `Domain` phụ thuộc tầng ngoài. |
| **Gate 6: Headless CLI Artifact** | Runnable standalone JAR chạy không cần màn hình | `java -jar target/epu-research-hub-cli.jar --demo` | `NoClassDefFoundError`, `Toolkit not initialized`. |
| **Gate 7: Tính toàn vẹn Nghiệp vụ & Bảo mật** | 100% pass trên 48 ô RBAC và 20 bước chuyển trạng thái | `AuthorizationServiceTest`<br>`PublicationStateMachineTest` | Lỗi tự duyệt bài; bế tắc không sửa được bài rejected; gian lận thứ tự tác giả. |

---
*Kế hoạch đã được hoàn thiện, tích hợp đầy đủ 35 bản vá lỗi cấp P0 và P1 từ báo cáo thẩm định độc lập.*