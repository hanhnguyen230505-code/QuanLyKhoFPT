# Hướng dẫn Triển khai, Sử dụng & Vận hành Hệ thống Quản lý Kho FPT Telecom

## 1. Tài khoản mặc định & phân quyền
Hệ thống chia 2 vai trò rõ ràng (mật khẩu đã được mã hóa `PasswordHasher`):

| Vai trò | Tên đăng nhập | Mật khẩu | Quyền hạn chính |
| :--- | :--- | :--- | :--- |
| **Thủ kho** | `admin` | `123456` | Toàn quyền: Tổng quan biểu đồ, Nhập/Xuất kho, Duyệt & In phiếu, Quản lý thiết bị (`TB01–TB09`), Khách hàng, Tài khoản KTV |
| **Kỹ thuật viên 1** | `ktv1` (`Nguyễn Văn Minh`) | `123456` | Tra cứu tồn kho, Xem bảng giá & Combo, Quản lý/Thêm khách hàng, Gửi yêu cầu xuất đơn lẻ hoặc Combo |
| **Kỹ thuật viên 2** | `ktv2` (`Trần Hoàng Nam`) | `123456` | Giống `ktv1`, mặc định lọc riêng danh sách khách hàng phân công cho `ktv2` |

> **Khuyến nghị bảo mật:** Sau khi đưa lên mạng, đăng nhập `admin` $\to$ bấm vào tên góc phải $\to$ **Đổi mật khẩu** ngay.

---

## 2. Chạy ở máy cá nhân (Local – SQLite)
- Chạy nhanh bằng shortcut **Quan Ly Kho FPT** trên Desktop hoặc file `ChayKhoFPT.bat` tại `d:\QuanLyKhoFPT`.
- Truy cập: `http://localhost:5162`
- Khi chạy ở máy cá nhân (không có biến môi trường `DATABASE_URL`), hệ thống **tự động dùng SQLite** và lưu toàn bộ dữ liệu vào file `d:\QuanLyKhoFPT\khofpt.db`.
- Tắt server: nhấn `Ctrl + C` hoặc đóng cửa sổ console.

---

## 3. Triển khai lên Render (Cloud – PostgreSQL không mất dữ liệu)

### Bước 1: Tạo Database PostgreSQL miễn phí (khuyên dùng Neon.tech hoặc Supabase)
> Vì ổ đĩa của gói Render Free là tạm thời (reset khi restart/sleep), nên gắn PostgreSQL bên ngoài để **không bao giờ mất dữ liệu**.
1. Tạo 1 project miễn phí tại [neon.tech](https://neon.tech) (hoặc [supabase.com](https://supabase.com) / Render Postgres).
2. Copy chuỗi kết nối PostgreSQL (`Connection string` dạng `postgresql://user:pass@host/db?sslmode=require`).

### Bước 2: Đẩy source code lên GitHub
Tại thư mục `d:\QuanLyKhoFPT`:
```bash
git init
git add .
git commit -m "Quan Ly Kho FPT Telecom - Ready for Render"
git branch -M main
git remote add origin https://github.com/<tai-khoan-cua-ban>/QuanLyKhoFPT.git
git push -u origin main
```
*(File `.gitignore` đã tự loại bỏ `bin/`, `obj/`, `khofpt.db*`)*

### Bước 3: Deploy lên Render
1. Đăng nhập [render.com](https://render.com) $\to$ **New +** $\to$ **Web Service**.
2. Kết nối repository GitHub `QuanLyKhoFPT`.
3. Chọn **Language: Docker** (Render sẽ tự đọc `Dockerfile` và `render.yaml`).
4. Chọn **Instance Type: Free**.
5. Ở mục **Environment Variables**, thêm biến:
   - `Key`: `DATABASE_URL`
   - `Value`: *(dán chuỗi PostgreSQL đã copy ở Bước 1)*
6. Ở **Health Check Path** (nếu chưa tự điền từ `render.yaml`): nhập `/health`.
7. Bấm **Create Web Service** và chờ ~3–5 phút build Docker lần đầu.
8. Khi xong, truy cập link `https://<ten-app>.onrender.com` — hệ thống tự tạo đủ 9 bảng trên PostgreSQL và nạp dữ liệu mẫu `TB01–TB09`.

> **Kiểm tra nhanh trạng thái DB:** Truy cập `https://<ten-app>.onrender.com/health` sẽ trả về `{"status":"OK","database":"PostgreSQL"}`.

---

## 4. Quy trình vận hành thực tế hàng ngày

### A. Kỹ thuật viên (`ktv1`, `ktv2`)
1. **Xem khách hàng được phân công:** Vào menu **Khách hàng** $\to$ xem mã hợp đồng, SĐT, địa chỉ, gói cước (hoặc bấm **+ Thêm khách hàng** nếu phát sinh ca lắp mới).
2. **Tư vấn & chọn Combo đúng mặt bằng:** Vào **Bảng giá & Combo** để tra cứu bảng `TB01–TB09`, 4 lưu ý chi phí và công cụ tính thử tiền ngày đầu (299k/399k hòa mạng + đóng trước + 500k/camera) vs tiền hàng tháng.
3. **Gửi yêu cầu xuất thiết bị:**
   - Bấm **Yêu cầu xuất** ngay trên dòng khách hàng (hoặc **Chọn Combo** từ trang Bảng giá, hoặc vào **Yêu cầu xuất $\to$ + Gửi yêu cầu xuất mới**).
   - Chọn khách hàng gợi ý hoặc bật **Tự nhập khách hàng mới & lưu vào danh sách** (mã hợp đồng tiếp theo tự gợi ý tăng dần, ví dụ `0907`, `0908`...).
   - Dùng nút **+ Thêm thiết bị (Combo)** hoặc 8 nút **Combo gợi ý nhanh** (VD: `Sky F2: TB01 + 2×TB02`, `Combo TV cũ: TB01 + TB02 + TB07`) $\to$ bấm **Gửi yêu cầu tới Thủ kho**.

### B. Thủ kho (`admin`)
1. **Theo dõi Tổng quan mỗi sáng:** Kiểm tra trang **Tổng quan** (`Dashboard`) xem biến động Nhập/Xuất 7 ngày, biểu đồ tỷ trọng theo loại và danh sách **Thiết bị tồn kho thấp ($\le 10$ / $\le 15$)** để chủ động nhập hàng.
2. **Nhận thông báo & Duyệt xuất cho KTV:**
   - Khi KTV gửi yêu cầu, **chuông thông báo** ở thanh trên cùng tự động nhảy số đỏ (cập nhật mỗi 10 giây).
   - Vào **Yêu cầu xuất** $\to$ kiểm tra đủ tồn kho $\to$ bấm **Duyệt & Xuất** (hoặc **Từ chối** kèm lý do).
   - Hệ thống tự trừ tồn kho toàn bộ các dòng thiết bị trong Combo và mở ngay trang **In phiếu xuất kho chi tiết**.
3. **In phiếu & Bàn giao:** Bấm **In phiếu ngay** (`Ctrl + P`) để in bản A4 có logo FPT Telecom, đầy đủ `TB01–TB09`, Serial/MAC (nếu xuất trực tiếp) và 3 khung chữ ký (**Người lập phiếu**, **Thủ kho xuất hàng**, **Kỹ thuật viên nhận**).
4. **Xuất kho trực tiếp / Nhập kho:** Dùng menu **Nhập kho** khi nhận hàng từ tổng kho vùng; dùng **Xuất kho** khi xuất trực tiếp tại quầy (hỗ trợ Combo nhiều dòng và nhập `Serial / MAC` từng thiết bị).
5. **Đối soát cuối ngày / cuối tháng:** Vào **Lịch sử**, lọc theo `Từ ngày` – `Đến ngày` $\to$ bấm **Xuất Excel (CSV)** để lưu báo cáo và đối chiếu kiểm kê kệ kho.
6. **Quản lý nhân sự:** Vào **Tài khoản** để tạo tài khoản cho KTV mới, đặt lại mật khẩu khi quên, hoặc **Khóa** tài khoản khi KTV nghỉ việc (giữ nguyên toàn bộ lịch sử giao dịch cũ).
