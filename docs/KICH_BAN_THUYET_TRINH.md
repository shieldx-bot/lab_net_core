# Kịch bản thuyết trình – EPU Research Hub (~5 phút)

## 1. Mở đầu (30s)
**Nói:** "Sinh viên mới làm nghiên cứu thường khó tìm tài liệu và khó chọn giảng viên hướng dẫn phù hợp. Nhóm em xây dựng **EPU Research Hub**, ứng dụng desktop giúp tra cứu ấn phẩm khoa học và xếp hạng đóng góp học thuật của Trường ĐH Điện Lực."

## 2. Kiến trúc (30s)
**Nói:** "Ứng dụng viết bằng .NET 8 WinForms, chia 4 tầng: Giao diện → Nghiệp vụ → Domain → Hạ tầng (SQL Server, Crossref). Chia tầng giúp dễ bảo trì và dễ kiểm thử."
**Chiếu:** sơ đồ 4 tầng (PROJECT.md).

## 3. Đăng nhập & Trang chủ (45s)
**Thao tác:** Đăng nhập `admin@epu.edu.vn` / `Admin@2024` (chế độ Demo) → Trang chủ.
**Nói:** "Mật khẩu được băm BCrypt, sai 5 lần sẽ bị khóa tạm. Trang chủ cho thấy số liệu tổng quan, ấn phẩm mới và bảng xếp hạng thu nhỏ."

## 4. Tra cứu ấn phẩm (60s)
**Thao tác:** Menu Tra cứu → chọn Q1, năm 2024 → *Áp dụng bộ lọc* → bấm **APA 7th**.
**Nói:** "Lọc theo loại, hạng tạp chí Q1–Q4, năm, khoa. Mỗi kết quả copy được trích dẫn APA, BibTeX, RIS chỉ một cú bấm."

## 5. Xếp hạng đóng góp (60s)
**Thao tác:** Menu Xếp hạng → kéo một thanh trọng số → mở chi tiết điểm.
**Nói:** "Điểm tính theo 5 tiêu chí, trọng số tổng luôn 100%. Kéo thanh trượt là bảng xếp hạng đổi ngay, và mỗi điểm đều xem được cách tính nên minh bạch."

## 6. Nhập ấn phẩm & Kết luận (60s)
**Thao tác:** *Thêm bài báo mới* → dán DOI → *Lấy thông tin* → kiểm tra tác giả → *Gửi duyệt*.
**Nói:** "Chỉ cần nhập DOI, hệ thống tự lấy thông tin từ Crossref; vai trò tác giả theo chuẩn CRediT. Bài gửi lên sẽ chờ quản trị viên duyệt. Hướng phát triển: tích hợp thêm Google Scholar, IEEE Xplore và chuyển sang Java. Em xin cảm ơn!"

---
## Hỏi nhanh – đáp gọn
- **Bảo mật?** BCrypt cho mật khẩu, phân quyền theo vai trò (Admin / Quản lý / Giảng viên / Sinh viên).
- **Vì sao nhiều tiêu chí?** Một chỉ số đơn lẻ (số bài) không phản ánh chất lượng; đa tiêu chí công bằng hơn.
- **Dữ liệu từ đâu?** CSDL nội bộ + Crossref/OpenAlex qua DOI.
