using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using QuanLyKhoFPT.Data;
using QuanLyKhoFPT.Helpers;
using QuanLyKhoFPT.Models;

// Cho phép Npgsql lưu DateTime.Now (Local) tương thích với PostgreSQL
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

// Lắng nghe đúng PORT do Render cấp khi chạy trên cloud
var renderPort = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(renderPort))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{renderPort}");
}

builder.Services.AddControllersWithViews();

// 1. Tự động chọn PostgreSQL (khi có DATABASE_URL / DefaultConnection trên Render) hoặc SQLite (khi chạy local)
var pgConn = ConnectionStringHelper.ResolvePostgresConnectionString(builder.Configuration);
var sqlitePath = Environment.GetEnvironmentVariable("SQLITE_PATH") ?? "khofpt.db";
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (!string.IsNullOrEmpty(pgConn))
        options.UseNpgsql(pgConn);
    else
        options.UseSqlite($"Data Source={sqlitePath}");
});

// 2. Đăng ký Session để lưu trạng thái đăng nhập
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(8);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// 3. Tự động tạo Database và dữ liệu mẫu khi chạy ứng dụng
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    SchemaUpgradeHelper.EnsureSchemaAndDefaults(db, !string.IsNullOrEmpty(pgConn));

    if (!db.NguoiDungs.Any())
    {
        var admin = new NguoiDung
        {
            TenDangNhap = "admin",
            HoTen = "Thủ kho FPT",
            VaiTro = "ThuKho",
            HoatDong = true,
            SoDuTaiKhoan = 100_000_000m
        };
        admin.MatKhau = PasswordHelper.Hash(admin, "123456");

        var ktv1 = new NguoiDung
        {
            TenDangNhap = "ktv1",
            HoTen = "Nguyễn Văn Minh (KTV)",
            VaiTro = "KTV",
            HoatDong = true
        };
        ktv1.MatKhau = PasswordHelper.Hash(ktv1, "123456");

        var ktv2 = new NguoiDung
        {
            TenDangNhap = "ktv2",
            HoTen = "Trần Hoàng Nam (KTV)",
            VaiTro = "KTV",
            HoatDong = true
        };
        ktv2.MatKhau = PasswordHelper.Hash(ktv2, "123456");

        db.NguoiDungs.AddRange(admin, ktv1, ktv2);

        var loaiWifi6 = new LoaiThietBi
        {
            TenLoai = "Modem Wi-Fi 6",
            MoTa = "Modem Wi-Fi 6 băng tần kép trang bị mặc định ở các gói gia đình phổ biến (Giga, Sky, F-Game, Meta)"
        };
        var loaiMesh = new LoaiThietBi
        {
            TenLoai = "Access Point / Wi-Fi 6 Mesh",
            MoTa = "Mở rộng vùng phủ cho phòng kín, tầng lầu (gói hậu tố F1, F2)"
        };
        var loaiWifi7 = new LoaiThietBi
        {
            TenLoai = "Modem & Mesh Wi-Fi 7 (SpeedX)",
            MoTa = "Thiết bị Wi-Fi 7 dành cho các gói băng thông cao (SpeedX, SpeedX2, SpeedX10)"
        };
        var loaiPlayBox = new LoaiThietBi
        {
            TenLoai = "Đầu thu truyền hình FPT Play",
            MoTa = "Chuyển TV thường thành TV chạy FPT Play trong các gói Combo có Box"
        };
        var loaiCamera = new LoaiThietBi
        {
            TenLoai = "Camera AI FPT",
            MoTa = "Camera giám sát trong nhà / ngoài trời (500.000đ/máy + gói Cloud hàng tháng)"
        };
        db.LoaiThietBis.AddRange(loaiWifi6, loaiMesh, loaiWifi7, loaiPlayBox, loaiCamera);
        db.SaveChanges();

        var tb01 = new ThietBi
        {
            MaCode = "TB01",
            TenTB = "Modem Wi-Fi 6 băng tần kép",
            DonViTinh = "Cái",
            SoLuongTon = 50,
            DonGia = 550000m,
            MaLoai = loaiWifi6.MaLoai,
            VaiTroKyThuat = "Nhận tín hiệu quang và phát Wi-Fi trung tâm",
            GiaLe = "Không bán lẻ phổ thông",
            CachTinhTien = "Gồm trong gói từ 195.000đ/tháng",
            MoTa = "Gói nền gia đình (Giga, Sky, F-Game, Meta) — Phí hòa mạng tham khảo 299.000đ"
        };
        var tb02 = new ThietBi
        {
            MaCode = "TB02",
            TenTB = "Access Point / Wi-Fi 6 Mesh",
            DonViTinh = "Cái",
            SoLuongTon = 35,
            DonGia = 450000m,
            MaLoai = loaiMesh.MaLoai,
            VaiTroKyThuat = "Mở rộng vùng phủ cho phòng kín, tầng lầu",
            GiaLe = "Không cố định một giá lẻ",
            CachTinhTien = "Cộng vào gói F1/F2, khoảng 215.000đ – 230.000đ/tháng",
            MoTa = "Đi kèm gói mở rộng F1/F2 (hòa mạng tham khảo 399.000đ)"
        };
        var tb03 = new ThietBi
        {
            MaCode = "TB03",
            TenTB = "Internet Hub BE6500C",
            DonViTinh = "Cái",
            SoLuongTon = 15,
            DonGia = 1800000m,
            MaLoai = loaiWifi7.MaLoai,
            VaiTroKyThuat = "Modem quang Wi-Fi 7 cho tuyến băng thông cao",
            GiaLe = "Không bán lẻ",
            CachTinhTien = "Nằm trong nhóm SpeedX, từ 999.000đ/tháng",
            MoTa = "Modem Wi-Fi 7 nhóm gói SpeedX — Phí hòa mạng báo theo khảo sát tuyến"
        };
        var tb04 = new ThietBi
        {
            MaCode = "TB04",
            TenTB = "Mesh BE6500C",
            DonViTinh = "Cái",
            SoLuongTon = 20,
            DonGia = 1500000m,
            MaLoai = loaiWifi7.MaLoai,
            VaiTroKyThuat = "Node phụ Wi-Fi 7 ghép cùng TB03",
            GiaLe = "Không bán lẻ",
            CachTinhTien = "Đi theo cấu hình gói SpeedX2",
            MoTa = "Node phụ Wi-Fi 7 ghép cùng Internet Hub BE6500C (TB03)"
        };
        var tb05 = new ThietBi
        {
            MaCode = "TB05",
            TenTB = "Internet Hub BE12000Z",
            DonViTinh = "Cái",
            SoLuongTon = 10,
            DonGia = 2800000m,
            MaLoai = loaiWifi7.MaLoai,
            VaiTroKyThuat = "Modem quang Wi-Fi 7 tải cao, 3 băng tần",
            GiaLe = "Không bán lẻ",
            CachTinhTien = "Nằm trong nhóm SpeedX10, tới 1.690.000đ/tháng",
            MoTa = "Modem Wi-Fi 7 3 băng tần nhóm SpeedX10 (hòa mạng báo theo khảo sát tuyến)"
        };
        var tb06 = new ThietBi
        {
            MaCode = "TB06",
            TenTB = "Mesh BE15000Z",
            DonViTinh = "Cái",
            SoLuongTon = 8,
            DonGia = 2500000m,
            MaLoai = loaiWifi7.MaLoai,
            VaiTroKyThuat = "Node phụ Wi-Fi 7 mở rộng cho TB05",
            GiaLe = "Không bán lẻ",
            CachTinhTien = "Đi kèm gói cao cấp, không cấp lẻ",
            MoTa = "Node phụ Wi-Fi 7 mở rộng cho Internet Hub BE12000Z (TB05)"
        };
        var tb07 = new ThietBi
        {
            MaCode = "TB07",
            TenTB = "FPT Play Box T650",
            DonViTinh = "Bộ",
            SoLuongTon = 30,
            DonGia = 690000m,
            MaLoai = loaiPlayBox.MaLoai,
            VaiTroKyThuat = "Chuyển TV thường thành TV chạy FPT Play",
            GiaLe = "Phụ thuộc chương trình bán/thuê",
            CachTinhTien = "Gộp trong Combo có Box, từ 220.000đ – 239.000đ/tháng",
            MoTa = "Dùng cho TV đời cũ trong Combo (hòa mạng tham khảo 399.000đ; bỏ qua nếu Smart TV chạy ổn)"
        };
        var tb08 = new ThietBi
        {
            MaCode = "TB08",
            TenTB = "FPT Camera Play 4",
            DonViTinh = "Cái",
            SoLuongTon = 25,
            DonGia = 500000m,
            MaLoai = loaiCamera.MaLoai,
            VaiTroKyThuat = "Giám sát trong nhà, xoay linh hoạt",
            GiaLe = "500.000đ/máy",
            CachTinhTien = "Tiền máy + gói Cloud hàng tháng",
            MoTa = "Camera AI trong nhà xoay 355° (500.000đ/máy + gói Cloud hàng tháng)"
        };
        var tb09 = new ThietBi
        {
            MaCode = "TB09",
            TenTB = "FPT Camera IQ 4S",
            DonViTinh = "Cái",
            SoLuongTon = 22,
            DonGia = 500000m,
            MaLoai = loaiCamera.MaLoai,
            VaiTroKyThuat = "Giám sát ngoài trời, đèn rọi và còi hú",
            GiaLe = "500.000đ/máy",
            CachTinhTien = "Tiền máy + gói Cloud hàng tháng",
            MoTa = "Camera AI ngoài trời, đèn rọi, còi hú, tầm nhìn 30 m (500.000đ/máy + Cloud)"
        };
        db.ThietBis.AddRange(tb01, tb02, tb03, tb04, tb05, tb06, tb07, tb08, tb09);
        db.SaveChanges();

        // Dữ liệu mẫu lịch sử nhập/xuất (rải đều 5 ngày để biểu đồ Dashboard trực quan)
        db.PhieuNhaps.AddRange(
            new PhieuNhap { MaTB = tb01.MaTB, SoLuong = 55, DonGia = tb01.DonGia, TongTien = 55 * tb01.DonGia, NguoiNhap = "Thủ kho FPT", NgayNhap = DateTime.Now.AddDays(-4), GhiChu = "Nhập lô đầu kỳ TB01 - Modem Wi-Fi 6" },
            new PhieuNhap { MaTB = tb02.MaTB, SoLuong = 35, DonGia = tb02.DonGia, TongTien = 35 * tb02.DonGia, NguoiNhap = "Thủ kho FPT", NgayNhap = DateTime.Now.AddDays(-3), GhiChu = "Nhập lô TB02 - Wi-Fi 6 Mesh (F1/F2)" },
            new PhieuNhap { MaTB = tb03.MaTB, SoLuong = 15, DonGia = tb03.DonGia, TongTien = 15 * tb03.DonGia, NguoiNhap = "Thủ kho FPT", NgayNhap = DateTime.Now.AddDays(-2), GhiChu = "Nhập thiết bị Wi-Fi 7 SpeedX (TB03)" },
            new PhieuNhap { MaTB = tb07.MaTB, SoLuong = 35, DonGia = tb07.DonGia, TongTien = 35 * tb07.DonGia, NguoiNhap = "Thủ kho FPT", NgayNhap = DateTime.Now.AddDays(-2), GhiChu = "Nhập đầu thu TB07 - FPT Play Box T650" },
            new PhieuNhap { MaTB = tb08.MaTB, SoLuong = 25, DonGia = tb08.DonGia, TongTien = 25 * tb08.DonGia, NguoiNhap = "Thủ kho FPT", NgayNhap = DateTime.Now.AddDays(-1), GhiChu = "Nhập TB08 - FPT Camera Play 4 trong nhà" },
            new PhieuNhap { MaTB = tb09.MaTB, SoLuong = 22, DonGia = tb09.DonGia, TongTien = 22 * tb09.DonGia, NguoiNhap = "Thủ kho FPT", NgayNhap = DateTime.Now.AddHours(-12), GhiChu = "Nhập TB09 - FPT Camera IQ 4S ngoài trời" }
        );

        var px1 = new PhieuXuat
        {
            MaTB = tb01.MaTB,
            SoLuong = 5,
            TongTien = 5 * tb01.DonGia,
            SoDuTruoc = 97_250_000m,
            SoDuSau = 100_000_000m,
            NguoiNhanKTV = "Nguyễn Văn Minh (KTV)",
            NguoiXuat = "Thủ kho FPT",
            NgayXuat = DateTime.Now.AddDays(-2),
            GhiChu = "Triển khai gói Giga/Sky (TB01)",
            ChiTiets = new List<PhieuXuatChiTiet>
            {
                new PhieuXuatChiTiet { MaTB = tb01.MaTB, SoLuong = 5, DonGia = tb01.DonGia, ThanhTien = 5 * tb01.DonGia, SerialList = "FPT-WF6-00101 .. 00105" }
            }
        };
        var px2 = new PhieuXuat
        {
            MaTB = tb07.MaTB,
            SoLuong = 5,
            TongTien = (3 * tb07.DonGia) + (2 * tb01.DonGia),
            SoDuTruoc = 96_830_000m,
            SoDuSau = 100_000_000m,
            NguoiNhanKTV = "Trần Hoàng Nam (KTV)",
            NguoiXuat = "Thủ kho FPT",
            NgayXuat = DateTime.Now.AddHours(-4),
            GhiChu = "Combo Giga F1 / Sky F1 (TB01 + TB07)",
            ChiTiets = new List<PhieuXuatChiTiet>
            {
                new PhieuXuatChiTiet { MaTB = tb07.MaTB, SoLuong = 3, DonGia = tb07.DonGia, ThanhTien = 3 * tb07.DonGia, SerialList = "T650-88201 .. 88203" },
                new PhieuXuatChiTiet { MaTB = tb01.MaTB, SoLuong = 2, DonGia = tb01.DonGia, ThanhTien = 2 * tb01.DonGia, SerialList = "FPT-WF6-00106 .. 00107" }
            }
        };
        db.PhieuXuats.AddRange(px1, px2);
        db.SaveChanges();

        // Yêu cầu xuất mẫu từ kỹ thuật viên (1 đơn lẻ + 1 Combo nhiều thiết bị)
        db.YeuCauXuats.AddRange(
            new YeuCauXuat
            {
                MaTB = tb01.MaTB,
                SoLuong = 1,
                TenKTV = "Nguyễn Văn Minh (KTV)",
                TaiKhoanKTV = "ktv1",
                KhachHangHopDong = "HĐ HN-2026-0901 - Nguyễn Anh Tuấn - 0912 345 678 (Phòng trọ 1 tầng, Tuy Hòa)",
                LyDoGhiChu = "Gói Giga / Sky (TB01) - Cước từ 195.000đ/tháng, hòa mạng 299.000đ",
                TrangThai = "ChoDuyet",
                NgayYeuCau = DateTime.Now.AddMinutes(-15),
                ChiTiets = new List<YeuCauXuatChiTiet>
                {
                    new YeuCauXuatChiTiet { MaTB = tb01.MaTB, SoLuong = 1 }
                }
            },
            new YeuCauXuat
            {
                MaTB = tb01.MaTB,
                SoLuong = 3,
                TenKTV = "Trần Hoàng Nam (KTV)",
                TaiKhoanKTV = "ktv2",
                KhachHangHopDong = "HĐ HN-2026-0905 - Trần Lan Phương - 0936 556 677 (Cửa hàng nhỏ, Tuy Hòa)",
                LyDoGhiChu = "Combo Giga + 2×TB08 Camera Play 4 (195.000đ/tháng + Cloud; cam 500.000đ/máy)",
                TrangThai = "ChoDuyet",
                NgayYeuCau = DateTime.Now.AddMinutes(-5),
                ChiTiets = new List<YeuCauXuatChiTiet>
                {
                    new YeuCauXuatChiTiet { MaTB = tb01.MaTB, SoLuong = 1 },
                    new YeuCauXuatChiTiet { MaTB = tb08.MaTB, SoLuong = 2 }
                }
            }
        );

        // 6 khách hàng mẫu tương ứng 6 kịch bản mặt bằng & Combo gợi ý cho 2 KTV
        db.KhachHangs.AddRange(
            new KhachHang
            {
                MaHopDong = "HĐ HN-2026-0901",
                HoTen = "Nguyễn Anh Tuấn",
                SoDienThoai = "0912 345 678",
                DiaChi = "Phòng trọ / Nhà 1 tầng ít vách - Phường 5, Tuy Hòa",
                GoiCuoc = "Giga hoặc Sky (TB01) | Từ 195.000đ/tháng | Hòa mạng 299.000đ",
                TaiKhoanKTVPhuTrach = "ktv1",
                MaTBGoiY = tb01.MaTB
            },
            new KhachHang
            {
                MaHopDong = "HĐ HN-2026-0902",
                HoTen = "Lê Thị Thu Hà",
                SoDienThoai = "0983 456 789",
                DiaChi = "Nhà 2 tầng, nhiều phòng ngủ - Phường 7, Tuy Hòa",
                GoiCuoc = "Giga F1 (TB01 + TB02) | 215.000đ – 220.000đ/tháng | Hòa mạng 399.000đ",
                TaiKhoanKTVPhuTrach = "ktv1",
                MaTBGoiY = tb02.MaTB
            },
            new KhachHang
            {
                MaHopDong = "HĐ HN-2026-0903",
                HoTen = "Trần Văn Bảo",
                SoDienThoai = "0904 112 233",
                DiaChi = "Nhà có TV đời cũ 2–3 tầng - Hùng Vương, Tuy Hòa",
                GoiCuoc = "Combo Giga F1 / Sky F1 (TB01 + TB02 + TB07) | 220.000đ – 239.000đ/tháng | Hòa mạng 399.000đ",
                TaiKhoanKTVPhuTrach = "ktv1",
                MaTBGoiY = tb07.MaTB
            },
            new KhachHang
            {
                MaHopDong = "HĐ HN-2026-0904",
                HoTen = "Studio Ánh Dương",
                SoDienThoai = "0977 223 344",
                DiaChi = "Văn phòng nhỏ, studio tải nặng - Trần Hưng Đạo, Tuy Hòa",
                GoiCuoc = "Nhóm SpeedX (TB03 + TB04) | 999.000đ – 1.690.000đ/tháng | Hòa mạng theo khảo sát",
                TaiKhoanKTVPhuTrach = "ktv2",
                MaTBGoiY = tb03.MaTB
            },
            new KhachHang
            {
                MaHopDong = "HĐ HN-2026-0905",
                HoTen = "Trần Lan Phương",
                SoDienThoai = "0936 556 677",
                DiaChi = "Cửa hàng nhỏ cần mạng + góc nhìn trong nhà - Lê Lợi, Tuy Hòa",
                GoiCuoc = "Giga + TB08 Camera Play 4 | Từ 195.000đ + Cloud | Hòa mạng 299.000đ + 500.000đ/cam",
                TaiKhoanKTVPhuTrach = "ktv2",
                MaTBGoiY = tb08.MaTB
            },
            new KhachHang
            {
                MaHopDong = "HĐ HN-2026-0906",
                HoTen = "Hoàng Văn Hùng",
                SoDienThoai = "0945 889 900",
                DiaChi = "Nhà rộng / Cửa hàng cần giám sát ngoài trời - Nguyễn Huệ, Tuy Hòa",
                GoiCuoc = "Giga + TB09 Camera IQ 4S | Từ 195.000đ + Cloud | Hòa mạng 299.000đ + 500.000đ/cam",
                TaiKhoanKTVPhuTrach = "ktv2",
                MaTBGoiY = tb09.MaTB
            }
        );
        db.SaveChanges();
    }
}

app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();
app.UseRouting();
app.UseSession(); // Bật Session
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new
{
    status = "OK",
    database = !string.IsNullOrEmpty(pgConn) ? "PostgreSQL" : "SQLite"
}));

app.MapControllerRoute(
    name: "root",
    pattern: "",
    defaults: new { controller = "Account", action = "Login" });

app.MapControllerRoute(
    name: "default",
    pattern: "{controller}/{action=Index}/{id?}");

app.Run();
