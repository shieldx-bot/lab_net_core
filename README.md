Phát triển ứng dụng desktop tra cứu tài liệu nghiên cứu đánh và giá xếp hạng đóng góp học thuật của Trường Đại học Điện Lực

 
Ngày phát hành: 14/08/2026  
Trạng thái: Phê duyệt  
Người soạn thảo: Nguyễn Văn Anh
Định dạng file: MD
Bộ môn: Lập trình java
Giáo viên bộ môn: 
---

## Mục lục

1. Giới thiệu
2. Mô tả tổng quan
3. Yêu cầu chức năng
4. Yêu cầu phi chức năng
5. Đặc tả thuật toán đánh giá
6. Yêu cầu dữ liệu
7. Yêu cầu giao diện
8. Yêu cầu tích hợp
 9. Yêu cầu bảo mật 
10. Thuật ngữ
11. Tài liệu tham khảo
 

---

## 1. Giới thiệu

### 1.1. Mục đích

Tài liệu này đặc tả đầy đủ các yêu cầu chức năng và phi chức năng cho ứng dụng desktop tra cứu tài liệu nghiên cứu đánh và giá xếp hạng đóng góp học thuật của Trường Đại học Điện Lực. Hệ thống được thiết kế nhằm phục vụ công tác quản lý, lưu trữ, công bố và đánh giá các ấn phẩm khoa học của giảng viên và sinh viên trong môi trường đại học và nơi tra cứu tài liệu nghiên cứu trong nước và ngoài nước.

### 1.2. Phạm vi

Hệ thống bao gồm các phân hệ chính:

- Phân hệ Quản lý Ấn phẩm: Nhập liệu, chỉnh sửa, xóa và tìm kiếm các ấn phẩm khoa học.
- Phân hệ Quản lý Người dùng: Quản lý hồ sơ giảng viên, sinh viên và quản trị viên.
- Phân hệ Đánh giá và Xếp hạng: Tính toán điểm đóng góp nghiên cứu dựa trên thuật toán đa tiêu chí.
- Phân hệ Báo cáo và Thống kê: Tạo báo cáo, biểu đồ và bảng xếp hạng.
- Phân hệ Tích hợp: Kết nối với các cổng giao tiếp trích xuất các nghiên cứu và tài liệu liên quan (ví dụ: google scholar, ieee xplore,...)

### 1.3. Đối tượng người đọc

- Giảng viên giảng dạy môn lập trình JAVA lớp D19CNPM1 - 2026

### 1.4. Thuật ngữ viết tắt

| Từ viết tắt | Diễn giải |
|-------------|-----------|
| SRS | Software Requirements Specification (Đặc tả yêu cầu phần mềm) |
| API | Application Programming Interface (Giao diện lập trình ứng dụng) |
| DOI | Digital Object Identifier (Mã định danh đối tượng số) |
| ISSN | International Standard Serial Number (Mã số xuất bản phẩm quốc tế) |
| IF | Impact Factor (Hệ số ảnh hưởng) |
| CRediT | Contributor Roles Taxonomy (Phân loại vai trò người đóng góp) |
| RBAC | Role-Based Access Control (Kiểm soát truy cập dựa trên vai trò) |
| H-index | Hirsch Index (Chỉ số Hirsch) |
| i10-index | Chỉ số i10 (số bài báo có ≥10 trích dẫn) |

---

## 2. Mô tả tổng quan

### 2.1. Bối cảnh

Trong bối cảnh Việt Nam đẩy mạnh sự hội nhập quốc tế trong lĩnh vực nghiên cứu khoa học công nghệ trong một vài năm gần đây. Các Trường Đại Học phát động nhiều phong trào thi đua nghiên cứu. Nhưng vấn đề tồn là sự tiếp cận của những sinh viên mới bắt đầu tham gia vào nghiên cứu đang gặp khó khăn trong việc tra cứu tài liệu tham khảo, và tìm các giáo viên hướng dẫn phù hợp với bản thân. Dẫn đến tình trạng sinh viên mất hứng thú và không quan tâm đến nghiên cứu khoa học ngày càng tăng.

### 2.2. Mục tiêu hệ thống

1. Thu thập, lưu trữ và quản lý thông tin ấn phẩm khoa học dựa trên sự quản lý của quản trị viên.
2. Chuẩn hóa quy trình đánh giá đóng góp nghiên cứu theo các tiêu chí định lượng rõ ràng.
3. Minh bạch hóa kết quả xếp hạng, tạo động lực cho hoạt động nghiên cứu.
4. Tích hợp với các cơ sở dữ liệu khoa học quốc tế để tìm kiếm các tài liệu nghiên cứu liên quan.
5. Hỗ trợ ra quyết định cho công tác thi đua, khen thưởng, bổ nhiệm và phân bổ ngân sách nghiên cứu.

### 2.3. Người dùng hệ thống

| Vai trò | Mô tả | Quyền hạn chính |
 
| Quản trị viên hệ thống | Quản lý toàn bộ hệ thống | Cấu hình thuật toán, quản lý người dùng, phê duyệt ấn phẩm |

| Quản lý khoa học | Cán bộ phòng Quản lý Khoa học | Phê duyệt ấn phẩm, xem báo cáo, xuất dữ liệu |

| Giảng viên | Người dùng chính của hệ thống | Nhập ấn phẩm, xem hồ sơ cá nhân, xem bảng xếp hạng |

| Sinh viên | Người dùng tham gia nghiên cứu | Nhập ấn phẩm (có xác nhận của giảng viên hướng dẫn), xem bảng xếp hạng |

| Khách truy cập | Người dùng không đăng nhập | Xem danh sách ấn phẩm công khai, xem bảng xếp hạng tổng hợp, tra cứu và tổng hợp tài liệu |

### 2.4. Kiến trúc tổng quan

Hệ thống được thiết kế theo kiến trúc ba lớp (three-tier architecture):

- Tầng trình bày (Presentation Layer): Giao diện ứng dụng desktop responsive.
- Tầng logic nghiệp vụ (Business Logic Layer): Xử lý nghiệp vụ, thuật toán đánh giá, API services.
- Tầng dữ liệu (Data Layer): Cơ sở dữ liệu quan hệ (PostgreSQL/MySQL).

---

## 3. Yêu cầu chức năng

### 3.1. Phân hệ Quản lý Người dùng

#### FR-USER-01: Đăng ký tài khoản

- Mô tả: Người dùng có thể tạo tài khoản mới trên hệ thống.
- Đầu vào: Họ tên, email, mật khẩu, vai trò (giảng viên/sinh viên), đơn vị công tác, mã số (MSCB/MSSV).
- Xử lý: Hệ thống kiểm tra tính hợp lệ của email, mã số. Gửi email xác nhận kích hoạt tài khoản.
- Đầu ra: Tài khoản được tạo ở trạng thái "Chờ xác nhận".
- Ngoại lệ: Email hoặc mã số đã tồn tại → thông báo lỗi.

#### FR-USER-02: Xác thực và đăng nhập

- Mô tả: Người dùng đăng nhập bằng email và mật khẩu.
- Đầu vào: Thông tin đăng nhập.
- Xử lý: Xác thực thông tin, tạo phiên làm việc (session) với thời hạn 24 giờ.
- Đầu ra: Chuyển hướng đến trang chủ cá nhân.
- Ngoại lệ: Sai thông tin đăng nhập quá 5 lần → khóa tạm thời 15 phút.

#### FR-USER-03: Quản lý hồ sơ cá nhân

- Mô tả: Người dùng có thể xem và chỉnh sửa thông tin hồ sơ.
- Đầu vào: Thông tin cập nhật (địa chỉ email, số điện thoại, lĩnh vực nghiên cứu, học vị, chức danh).
- Xử lý: Cập nhật vào cơ sở dữ liệu, ghi log thay đổi.
- Đầu ra: Xác nhận cập nhật thành công.
- Ràng buộc: Mã số và vai trò không thể thay đổi sau khi đăng ký (chỉ quản trị viên mới có quyền).

#### FR-USER-04: Phân quyền truy cập

- Mô tả: Hệ thống áp dụng mô hình RBAC (Role-Based Access Control).
- Quy tắc:
  - Quản trị viên: Toàn quyền trên hệ thống.
  - Quản lý khoa học: Phê duyệt ấn phẩm, xem báo cáo thống kê.
  - Giảng viên: Quản lý ấn phẩm của mình, xác nhận ấn phẩm của sinh viên.
  - Sinh viên: Quản lý ấn phẩm của mình (cần xác nhận của giảng viên hướng dẫn).
  - Khách: Chỉ đọc dữ liệu công khai.

### 3.2. Phân hệ Quản lý Ấn phẩm

#### FR-PUB-01: Thêm mới ấn phẩm

- Mô tả: Người dùng nhập thông tin ấn phẩm mới vào hệ thống.
- Đầu vào bắt buộc:
  - Tiêu đề (tiếng Việt và/hoặc tiếng Anh)
  - Loại ấn phẩm (bài báo tạp chí, bài báo hội nghị, sách, chương sách, luận văn, báo cáo kỹ thuật)
  - Danh sách tác giả (thứ tự, vai trò, đơn vị)
  - Năm xuất bản
  - Tên tạp chí/nhà xuất bản/hội nghị
- Đầu vào tùy chọn:
  - Tóm tắt (abstract)
  - Từ khóa
  - DOI, ISSN, ISBN
  - Tập (volume), số (issue), trang
  - URL trực tuyến
  - Lĩnh vực nghiên cứu
- Xử lý:
  1. Lưu ấn phẩm ở trạng thái "Chờ phê duyệt".
  2. Gửi thông báo đến người phê duyệt.
- Đầu ra: Ấn phẩm được lưu với mã định danh duy nhất (publication_id).
- Ngoại lệ: Phát hiện trùng lặp → thông báo và yêu cầu xác nhận.

#### FR-PUB-02: Phê duyệt ấn phẩm

- Mô tả: Quản lý khoa học hoặc quản trị viên xem xét và phê duyệt các ấn phẩm đang chờ.
- Đầu vào: Quyết định phê duyệt (chấp nhận/từ chối) và ghi chú lý do nếu từ chối.
- Xử lý: Cập nhật trạng thái ấn phẩm thành "Đã công bố" hoặc "Bị từ chối".
- Đầu ra: Thông báo gửi đến người nhập ấn phẩm.
- Ràng buộc: Chỉ người có quyền phê duyệt mới thực hiện được chức năng này.

#### FR-PUB-03: Chỉnh sửa ấn phẩm

- Mô tả: Tác giả có thể chỉnh sửa thông tin ấn phẩm của mình.
- Điều kiện: Ấn phẩm chưa được phê duyệt hoặc tác giả là người nhập ấn phẩm.
- Xử lý: Lưu phiên bản mới, ghi log thay đổi.
- Ràng buộc: Sau khi phê duyệt, chỉ quản trị viên mới có quyền chỉnh sửa.

#### FR-PUB-04: Xóa ấn phẩm

- Mô tả: Xóa ấn phẩm khỏi hệ thống.
- Điều kiện: Chỉ tác giả nhập (khi chưa phê duyệt) hoặc quản trị viên.
- Xử lý: Xóa mềm (soft delete) - đánh dấu trạng thái "Đã xóa" thay vì xóa vật lý.
- Đầu ra: Xác nhận xóa thành công.

#### FR-PUB-05: Tìm kiếm và lọc ấn phẩm

- Mô tả: Người dùng có thể tìm kiếm ấn phẩm theo nhiều tiêu chí.
- Tiêu chí tìm kiếm:
  - Từ khóa trong tiêu đề, tóm tắt, tên tác giả
  - Loại ấn phẩm
  - Năm xuất bản (khoảng thời gian)
  - Lĩnh vực nghiên cứu
  - Tên tạp chí/nhà xuất bản
  - Tác giả cụ thể
- Xử lý: Sử dụng Elasticsearch cho tìm kiếm toàn văn, kết hợp lọc theo trường dữ liệu.
- Đầu ra: Danh sách kết quả phân trang (20 kết quả/trang), sắp xếp theo mức độ liên quan hoặc năm xuất bản.
- Hiệu năng: Thời gian phản hồi ≤ 2 giây cho 1 triệu bản ghi.

#### FR-PUB-06: Xem chi tiết ấn phẩm

- Mô tả: Hiển thị đầy đủ thông tin của một ấn phẩm.
- Nội dung hiển thị:
  - Toàn bộ metadata
  - Danh sách tác giả với vai trò và thứ tự
  - Số lần trích dẫn (cập nhật gần nhất)
  - Liên kết DOI, URL nguồn
  - Các ấn phẩm trích dẫn (nếu có)

#### FR-PUB-07: Nhập ấn phẩm tự động từ DOI

- Mô tả: Người dùng nhập DOI, hệ thống tự động lấy metadata từ Crossref.
- Đầu vào: Chuỗi DOI hợp lệ.
- Xử lý: Gọi API Crossref, parse dữ liệu trả về, điền tự động vào form.
- Đầu ra: Form được điền sẵn dữ liệu để người dùng xác nhận và bổ sung.
- Ngoại lệ: DOI không tồn tại → thông báo lỗi.

#### FR-PUB-08: Tra cứu ấn phẩm từ cơ sở dữ liệu lưu trữ lớn
-Mô tả: Tra cứu các tài liệu nghiên cứu trong nước và ngoài nước từ các tạp chí. 
-Đầu vào: chuỗi văn bản hợp lệ
-Đầu ra: kết quả trả về (1 đến 10) nghiên cứu phù hợp nhất xếp hạng theo (Q1, Q2, Q3,..)

### 3.3. Phân hệ Đánh giá và Xếp hạng

#### FR-RANK-01: Cấu hình thuật toán đánh giá

- Mô tả: Quản trị viên có thể điều chỉnh các tham số của thuật toán.
- Tham số cấu hình:
  - Trọng số các tiêu chí (α, β, γ, δ, ε)
  - Hệ số vai trò tác giả
  - Bảng hệ số chất lượng theo loại ấn phẩm và xếp hạng tạp chí
  - Cửa sổ thời gian cho tính gần đây
- Điều kiện: Tổng trọng số phải bằng 1.0.
- Xử lý: Lưu cấu hình theo phiên bản, ghi log thay đổi.

#### FR-RANK-02: Tính toán điểm đóng góp

- Mô tả: Hệ thống tính toán điểm đóng góp nghiên cứu cho từng cá nhân theo công thức đặc tả tại Mục 5.
- Kích hoạt:
  - Tự động: Chạy định kỳ hàng ngày  (00:00).
  - Thủ công: Quản trị viên kích hoạt tính toán lại.
- Đầu vào: Toàn bộ ấn phẩm đã phê duyệt và dữ liệu trích dẫn cập nhật.
- Đầu ra: Bảng điểm số lưu vào cơ sở dữ liệu, kèm timestamp.

#### FR-RANK-03: Hiển thị bảng xếp hạng

- Mô tả: Công khai bảng xếp hạng đóng góp nghiên cứu.
- Phân loại:
  - Bảng xếp hạng tổng hợp
  - Bảng xếp hạng theo đơn vị/khoa
  - Bảng xếp hạng theo lĩnh vực
  - Bảng xếp hạng riêng cho giảng viên và sinh viên
- Nội dung mỗi dòng: Thứ hạng, tên, đơn vị, tổng điểm, điểm thành phần (số lượng, chất lượng, trích dẫn, vai trò, gần đây).
- Tùy chọn: Lọc theo năm học, giai đoạn đánh giá.

#### FR-RANK-04: Xem điểm chi tiết cá nhân

- Mô tả: Người dùng xem chi tiết cách tính điểm của mình.
- Nội dung hiển thị:
  - Tổng điểm và các điểm thành phần
  - Danh sách ấn phẩm đóng góp
  - Điểm đóng góp trong từng ấn phẩm
  - Biểu đồ xu hướng điểm theo thời gian
- Quyền: Cá nhân xem của mình; quản lý khoa học và quản trị viên xem tất cả.

### 3.4. Phân hệ Báo cáo và Thống kê

#### FR-REPORT-01: Báo cáo tổng quan

- Mô tả: Tạo báo cáo thống kê tổng quan về hoạt động nghiên cứu.
- Nội dung:
  - Tổng số ấn phẩm theo năm, loại, đơn vị
  - Phân bố ấn phẩm theo lĩnh vực
  - Top 10 cá nhân có điểm cao nhất
  - Xu hướng công bố theo quý/năm
- Định dạng: HTML hiển thị trực tuyến, xuất PDF/Excel.

#### FR-REPORT-02: Báo cáo cá nhân

- Mô tả: Tạo báo cáo chi tiết cho một cá nhân.
- Nội dung:
  - Danh sách ấn phẩm
  - Chỉ số H-index, i10-index (tính toán nội bộ)
  - Điểm tổng và thành phần
  - So sánh với trung bình đơn vị
- Định dạng: Xuất PDF có chữ ký số của hệ thống.

#### FR-REPORT-03: Xuất dữ liệu

- Mô tả: Cho phép xuất dữ liệu thô để phân tích ngoài hệ thống.
- Định dạng: CSV, JSON, BibTeX.
- Phạm vi: Tùy chọn (tất cả, theo đơn vị, theo lĩnh vực, theo cá nhân).

### 3.5. Phân hệ Tích hợp

#### FR-INT-01: Tích hợp Crossref (tùy chọn)

- Mục đích: Lấy metadata ấn phẩm từ DOI.
- API: `https://api.crossref.org/works/{doi}`
- Dữ liệu nhận: Tiêu đề, tác giả, tạp chí, năm, tập, số, trang, DOI.

#### FR-INT-02: Tích hợp OpenAlex (tùy chọn)

- Mục đích: Cập nhật số trích dẫn tự động.
- API: `https://api.openalex.org/works?filter=doi:{doi}`
- Tần suất: Hàng tuần.
- Dữ liệu cập nhật: Số lần trích dẫn, nguồn trích dẫn.

#### FR-INT-03: Tích hợp Google Scholar (tùy chọn)

- Mục đích: Bổ sung dữ liệu trích dẫn và H-index.
- Hạn chế: Không có API chính thức, sử dụng giải pháp scraping tuân thủ điều khoản.

#### FR-INT-04: Tích hợp SSO trường (tùy chọn)

- Mục đích: Đăng nhập một lần (Single Sign-On) bằng tài khoản trường.
- Giao thức: OAuth 2.0 hoặc SAML 2.0.
- Dữ liệu đồng bộ: Thông tin cơ bản, đơn vị, vai trò.

---


### 4.1. Hiệu năng

| Yêu cầu | Chỉ tiêu |
|---------|----------|
| Thời gian tải trang | ≤ 3 giây trong điều kiện mạng ổn định |
| Thời gian tìm kiếm | ≤ 2 giây cho 100 bản ghi |
| Thời gian tính toán xếp hạng | ≤ 30 phút cho 1000 người dùng, 1000 ấn phẩm |
| Khả năng đồng thời | Hỗ trợ ≥ 50 người dùng đồng thời |

### 4.2. Bảo mật

- Xác thực: Mật khẩu được băm bằng bcrypt với salt.
- Ủy quyền: kiểm tra quyền trên từng API endpoint.
- Mã hóa: HTTPS (TLS 1.3) cho toàn bộ giao tiếp.
- Chống tấn công: CSRF protection, XSS prevention (input sanitization), SQL injection prevention (parameterized queries), rate limiting (100 requests/phút/người dùng).
- Logging: Ghi log truy cập và thay đổi dữ liệu, thời gian lưu trữ ≥ 1 năm.
- Tuân thủ: GDPR (với người dùng EU), Luật An ninh mạng Việt Nam.

### 4.3. Khả năng sử dụng

- Responsive trên các kích thước màn hình.

### 4.5. Độ tin cậy

- Kiểm thử: Unit test coverage ≥ 80%, integration test cho API.


## 5. Đặc tả thuật toán đánh giá

Nhóm thuật toán chọn là MCDA quyết định dựa trên nhiều tiêu chí .

---

## 6. Yêu cầu dữ liệu

### 6.1. Lược đồ cơ sở dữ liệu

#### Bảng: users

| Trường | Kiểu dữ liệu | Ràng buộc | Mô tả |
|--------|-------------|-----------|-------|
| user_id | UUID | PK | Định danh người dùng |
| full_name | VARCHAR(255) | NOT NULL | Họ tên đầy đủ |
| email | VARCHAR(255) | UNIQUE, NOT NULL | Email đăng nhập |
| password_hash | VARCHAR(255) | NOT NULL | Mật khẩu đã băm |
| role | ENUM('admin','manager','lecturer','student') | NOT NULL | Vai trò |
| department_id | UUID | FK → departments | Đơn vị công tác |
| employee_id | VARCHAR(20) | UNIQUE | Mã số CB/SV |
| academic_title | VARCHAR(100) | NULL | Học vị, chức danh |
| research_fields | TEXT[] | NULL | Danh sách lĩnh vực |
| orcid_id | VARCHAR(20) | NULL | ORCID iD |
| created_at | TIMESTAMP | DEFAULT NOW() | Thời điểm tạo |
| updated_at | TIMESTAMP | DEFAULT NOW() | Thời điểm cập nhật |
| is_active | BOOLEAN | DEFAULT TRUE | Trạng thái hoạt động |

#### Bảng: departments

| Trường | Kiểu dữ liệu | Ràng buộc | Mô tả |
|--------|-------------|-----------|-------|
| department_id | UUID | PK | Định danh đơn vị |
| department_name | VARCHAR(255) | NOT NULL | Tên đơn vị |
| parent_id | UUID | NULL | Đơn vị cha (nếu có) |
| level | INT | NOT NULL | Cấp (0: trường, 1: khoa, 2: bộ môn) |

#### Bảng: publications

| Trường | Kiểu dữ liệu | Ràng buộc | Mô tả |
|--------|-------------|-----------|-------|
| pub_id | UUID | PK | Định danh ấn phẩm |
| title | TEXT | NOT NULL | Tiêu đề |
| title_en | TEXT | NULL | Tiêu đề tiếng Anh |
| abstract | TEXT | NULL | Tóm tắt |
| keywords | TEXT[] | NULL | Từ khóa |
| pub_type | ENUM(...) | NOT NULL | Loại ấn phẩm |
| venue_name | VARCHAR(500) | NOT NULL | Tên tạp chí/NXB/Hội nghị |
| venue_type | ENUM('journal','conference','book','other') | NOT NULL | Loại nơi xuất bản |
| venue_quartile | ENUM('Q1','Q2','Q3','Q4','NA') | NULL | Xếp hạng |
| impact_factor | DECIMAL(6,3) | NULL | Hệ số ảnh hưởng |
| publication_year | INT | NOT NULL | Năm xuất bản |
| volume | VARCHAR(50) | NULL | Tập |
| issue | VARCHAR(50) | NULL | Số |
| pages | VARCHAR(50) | NULL | Trang |
| doi | VARCHAR(255) | UNIQUE, NULL | DOI |
| issn | VARCHAR(20) | NULL | ISSN |
| isbn | VARCHAR(20) | NULL | ISBN |
| url | TEXT | NULL | URL trực tuyến |
| citation_count | INT | DEFAULT 0 | Số trích dẫn |
| citation_updated_at | TIMESTAMP | NULL | Thời điểm cập nhật trích dẫn |
| status | ENUM('pending','published','rejected','deleted') | DEFAULT 'pending' | Trạng thái |
| created_by | UUID | FK → users | Người tạo |
| created_at | TIMESTAMP | DEFAULT NOW() | Thời điểm tạo |
| updated_at | TIMESTAMP | DEFAULT NOW() | Thời điểm cập nhật |

#### Bảng: authorship

| Trường | Kiểu dữ liệu | Ràng buộc | Mô tả |
|--------|-------------|-----------|-------|
| authorship_id | UUID | PK | Định danh bản ghi |
| pub_id | UUID | FK → publications | Ấn phẩm |
| user_id | UUID | FK → users | Tác giả |
| author_order | INT | NOT NULL | Thứ tự tác giả |
| is_corresponding | BOOLEAN | DEFAULT FALSE | Tác giả liên hệ |
| credit_roles | TEXT[] | NULL | Vai trò theo CRediT |

#### Bảng: algorithm_configs

| Trường | Kiểu dữ liệu | Ràng buộc | Mô tả |
|--------|-------------|-----------|-------|
| config_id | INT | PK, AUTO_INCREMENT | Định danh cấu hình |
| version | VARCHAR(20) | NOT NULL | Phiên bản |
| params | JSONB | NOT NULL | Các tham số |
| is_active | BOOLEAN | DEFAULT FALSE | Đang áp dụng |
| created_at | TIMESTAMP | DEFAULT NOW() | Thời điểm tạo |

#### Bảng: score_results

| Trường | Kiểu dữ liệu | Ràng buộc | Mô tả |
|--------|-------------|-----------|-------|
| result_id | UUID | PK | Định danh kết quả |
| user_id | UUID | FK → users | Người dùng |
| config_id | INT | FK → algorithm_configs | Cấu hình thuật toán |
| total_score | DECIMAL(5,2) | NOT NULL | Tổng điểm |
| score_quantity | DECIMAL(5,2) | NOT NULL | Điểm số lượng |
| score_quality | DECIMAL(5,2) | NOT NULL | Điểm chất lượng |
| score_citation | DECIMAL(5,2) | NOT NULL | Điểm trích dẫn |
| score_role | DECIMAL(5,2) | NOT NULL | Điểm vai trò |
| score_recency | DECIMAL(5,2) | NOT NULL | Điểm gần đây |
| calculated_at | TIMESTAMP | NOT NULL | Thời điểm tính |


### 6.2. Yêu cầu toàn vẹn dữ liệu

- Không thể có hai bản ghi authorship trùng lặp (pub_id, user_id).
- Tổng số tác giả của một ấn phẩm phải ≥ 1.
- Năm xuất bản không được vượt quá năm hiện tại + 1.
- DOI phải tuân thủ định dạng chuẩn (regex: `^10\.\d{4,9}/[-._;()/:A-Z0-9]+$`).
- citation_count không được âm.

### 6.3. Lưu trữ và lưu giữ dữ liệu

- Dữ liệu ấn phẩm được lưu trữ vô thời hạn (trừ khi bị xóa mềm).
- Dữ liệu điểm số được lưu trữ tối thiểu 5 năm.
- Log hệ thống được lưu trữ tối thiểu 1 năm.

---

## 7. Yêu cầu giao diện

### 7.1. Giao diện người dùng (UI)

#### Trang chủ
- Thanh điều hướng: Trang chủ, Tìm kiếm, Bảng xếp hạng, Đăng nhập/Đăng ký, Hồ sơ cá nhân (nếu đã đăng nhập).
- Khu vực tìm kiếm nhanh.
- Thống kê nổi bật: Tổng số ấn phẩm, tổng số tác giả, ấn phẩm mới nhất.
- Danh sách ấn phẩm mới công bố (10 mục gần nhất).

#### Trang tìm kiếm
- Form tìm kiếm nâng cao với các bộ lọc.
- Kết quả hiển thị dạng danh sách với phân trang.
- Mỗi kết quả hiển thị: Tiêu đề, tác giả, tạp chí, năm, loại, số trích dẫn.
- Nút "Xem chi tiết" và "Xuất trích dẫn" (BibTeX/APA).

#### Trang chi tiết ấn phẩm
- Tiêu đề, tóm tắt, thông tin đầy đủ.
- Danh sách tác giả với liên kết đến hồ sơ cá nhân.
- Thống kê trích dẫn (biểu đồ theo năm).
- Danh sách trích dẫn (nếu có dữ liệu nội bộ).

#### Trang hồ sơ cá nhân
- Thông tin cơ bản, lĩnh vực nghiên cứu.
- Danh sách ấn phẩm (phân trang).
- Biểu đồ điểm đóng góp theo thời gian.
- Điểm tổng và điểm thành phần (chỉ hiển thị cho chính người dùng hoặc người có quyền).

#### Trang bảng xếp hạng
- Bộ lọc: Năm học, đơn vị, vai trò, lĩnh vực.
- Bảng xếp hạng: Hạng, tên, đơn vị, điểm tổng, các điểm thành phần.
- Biểu đồ top 10 (bar chart).

#### Trang quản trị
- Dashboard: Thống kê tổng quan, biểu đồ hoạt động.
- Quản lý người dùng: Danh sách, tìm kiếm, khóa/mở khóa tài khoản.
- Phê duyệt ấn phẩm: Danh sách chờ phê duyệt, xem chi tiết, phê duyệt/từ chối.
- Cấu hình thuật toán: Form điều chỉnh trọng số và tham số.
- Nhật ký hệ thống: Xem log hoạt động.

### 7.2. Giao diện API (API Interface) - (Tùy chọn xem xét lại phạm vi môn học): 

Hệ thống cung cấp RESTful API cho các ứng dụng bên thứ ba - hoặc các logic tĩnh trực tiếp tại client:

#### API công khai (không cần xác thực)

| Endpoint | Phương thức | Mô tả |
|----------|-------------|-------|
| `/api/v1/publications` | GET | Danh sách ấn phẩm (phân trang, lọc) |
| `/api/v1/publications/{id}` | GET | Chi tiết ấn phẩm |
| `/api/v1/rankings` | GET | Bảng xếp hạng |
| `/api/v1/users/{id}/profile` | GET | Hồ sơ công khai |

#### API xác thực (cần token)

| Endpoint | Phương thức | Mô tả |
|----------|-------------|-------|
| `/api/v1/my/publications` | POST | Thêm ấn phẩm |
| `/api/v1/my/publications/{id}` | PUT | Cập nhật ấn phẩm |
| `/api/v1/my/publications/{id}` | DELETE | Xóa ấn phẩm |
| `/api/v1/my/score` | GET | Xem điểm cá nhân |

#### API quản trị (cần quyền)

| Endpoint | Phương thức | Mô tả |
|----------|-------------|-------|
| `/api/v1/admin/publications/pending` | GET | Danh sách chờ phê duyệt |
| `/api/v1/admin/publications/{id}/approve` | POST | Phê duyệt |
| `/api/v1/admin/config` | GET/PUT | Xem/Cập nhật cấu hình thuật toán |
| `/api/v1/admin/calculate` | POST | Kích hoạt tính toán lại |


Định dạng dữ liệu: JSON (UTF-8).  
Xác thực API: Bearer token (JWT), thời hạn 24 giờ.  
Giới hạn tốc độ: 100 requests/phút/người dùng cho API xác thực; 60 requests/phút/IP cho API công khai.

---

## 8. Yêu cầu tích hợp (Tùy chọn dựa trên phạm vi môn học) 

### 8.1. Tích hợp Crossref

- Mục đích: Lấy metadata từ DOI khi nhập ấn phẩm.
- Endpoint: `https://api.crossref.org/works/{doi}`
- Phương thức: GET
- Đầu vào: DOI hợp lệ.
- Đầu ra: JSON chứa tiêu đề, tác giả, tạp chí, năm, tập, số, trang, DOI.
- Xử lý lỗi: DOI không tồn tại (404) → thông báo "DOI không hợp lệ"; API timeout (5 giây) → thông báo "Không thể kết nối đến Crossref".

### 8.2. Tích hợp OpenAlex

- Mục đích: Cập nhật số trích dẫn và dữ liệu CNCI.
- Endpoint: `https://api.openalex.org/works?filter=doi:{doi}`
- Phương thức: GET
- Tần suất: Hàng tuần (batch job chạy vào Chủ nhật 01:00).
- Dữ liệu lưu: citation_count, citation_updated_at, CNCI (nếu bật chuẩn hóa).
- Xử lý lỗi: API không phản hồi → giữ nguyên dữ liệu cũ, ghi log warning.

### 8.3. Tích hợp Google Scholar 

- Phương thức: Scraping HTML profile (cần tuân thủ điều khoản sử dụng).
- Tần suất: Hàng tháng.
- Dữ liệu thu thập: Số trích dẫn từng bài, H-index, i10-index.
- Rủi ro: Google Scholar có thể chặn IP nếu phát hiện scraping → cần cơ chế rate limiting (≤ 1 request/5 giây).

### 8.4. Tích hợp SSO trường

- Giao thức: OAuth 2.0 Authorization Code Flow.
- Các bước:
  1. Chuyển hướng người dùng đến trang đăng nhập trường.
  2. Người dùng xác thực với tài khoản trường.
  3. Trường chuyển hướng về hệ thống kèm authorization code.
  4. Hệ thống trao đổi code lấy access token.
  5. Hệ thống gọi API trường lấy thông tin người dùng.
- Dữ liệu đồng bộ: Họ tên, email, mã số, đơn vị, vai trò.

---

## 9. Yêu cầu bảo mật  (Tùy chọn dựa trên phạm vi môn học) 

### 9.1. Xác thực và quản lý phiên

- Mật khẩu được băm bằng bcrypt (cost factor = 12).
- JWT với thời hạn 24 giờ, refresh token thời hạn 7 ngày.
- Phiên làm việc bị hủy khi người dùng đổi mật khẩu hoặc bị khóa tài khoản.

---

 

## 10. Thuật ngữ

| Thuật ngữ | Định nghĩa |
|-----------|------------|
| Ấn phẩm khoa học | Sản phẩm nghiên cứu được công bố (bài báo, sách, báo cáo, luận văn...) |
| Tác giả liên hệ | Tác giả chịu trách nhiệm trao đổi với tạp chí và cộng đồng |
| Q1, Q2, Q3, Q4 | Phân vị xếp hạng tạp chí theo Scimago/Web of Science |
| Trích dẫn | Sự tham chiếu đến một ấn phẩm từ ấn phẩm khác |
| Tự trích dẫn | Trích dẫn từ chính tác giả của ấn phẩm bị trích dẫn |
| H-index | Chỉ số h: tác giả có h bài báo, mỗi bài được trích dẫn ≥ h lần |
| CNCI | Category Normalized Citation Impact - chỉ số trích dẫn chuẩn hóa theo lĩnh vực |
| DOI | Mã định danh số cho đối tượng (tài liệu) trên mạng |
| CRediT | Contributor Roles Taxonomy - phân loại 14 vai trò đóng góp |

---

## 11. Tài liệu tham khảo

[1] - https://doi.org/10.1073/pnas.0507655102
[2] - https://doi.org/10.1038/520429a
[3] - https://doi.org/10.1016/j.joi.2016.02.007
[4] - https://doi.org/10.1371/journal.pone.0004021
[5] - https://arxiv.org/abs/2205.01833

---

