using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace QuanLyKhoFPT.Models
{
    // 1. Bảng Người dùng (Đăng nhập, phân quyền & số dư tài khoản)
    public class NguoiDung
    {
        [Key]
        public int MaND { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên đăng nhập")]
        [Display(Name = "Tên đăng nhập")]
        public string TenDangNhap { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập mật khẩu")]
        [Display(Name = "Mật khẩu")]
        public string MatKhau { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập họ tên")]
        [Display(Name = "Họ tên")]
        public string HoTen { get; set; } = string.Empty;

        [Display(Name = "Vai trò")]
        public string VaiTro { get; set; } = "KTV"; // ThuKho | KTV

        [Display(Name = "Đang hoạt động")]
        public bool HoatDong { get; set; } = true;

        [Display(Name = "Số dư tài khoản (VNĐ)")]
        public decimal SoDuTaiKhoan { get; set; } = 0;
    }

    // 2. Bảng Loại thiết bị (Modem, Box, Camera, Vật tư)
    public class LoaiThietBi
    {
        [Key]
        public int MaLoai { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên loại thiết bị")]
        [Display(Name = "Tên loại thiết bị")]
        public string TenLoai { get; set; } = string.Empty;

        [Display(Name = "Mô tả")]
        public string? MoTa { get; set; }
    }

    // 3. Bảng Thiết bị (TB01 - TB09)
    public class ThietBi
    {
        [Key]
        public int MaTB { get; set; }

        [Display(Name = "Mã thiết bị")]
        public string? MaCode { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên thiết bị")]
        [Display(Name = "Tên thiết bị")]
        public string TenTB { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập đơn vị tính")]
        [Display(Name = "Đơn vị tính")]
        public string DonViTinh { get; set; } = "Cái";

        [Range(0, int.MaxValue, ErrorMessage = "Số lượng tồn không được âm")]
        [Display(Name = "Số lượng tồn")]
        public int SoLuongTon { get; set; } = 0;

        [Range(0, double.MaxValue, ErrorMessage = "Đơn giá không được âm")]
        [Display(Name = "Đơn giá hạch toán (VNĐ)")]
        public decimal DonGia { get; set; } = 0;

        [Display(Name = "Vai trò kỹ thuật")]
        public string? VaiTroKyThuat { get; set; }

        [Display(Name = "Giá lẻ / tách riêng")]
        public string? GiaLe { get; set; }

        [Display(Name = "Cách tính tiền thực tế")]
        public string? CachTinhTien { get; set; }

        [Display(Name = "Thông số / Gói áp dụng")]
        public string? MoTa { get; set; }

        [Display(Name = "Loại thiết bị")]
        public int MaLoai { get; set; }

        [ForeignKey("MaLoai")]
        public LoaiThietBi? LoaiThietBi { get; set; }
    }

    // 4. Bảng Phiếu nhập kho (Trừ tiền tài khoản quỹ kho)
    public class PhieuNhap
    {
        [Key]
        public int MaPN { get; set; }

        [Display(Name = "Ngày nhập")]
        public DateTime NgayNhap { get; set; } = DateTime.Now;

        [Display(Name = "Thiết bị")]
        public int MaTB { get; set; }

        [ForeignKey("MaTB")]
        public ThietBi? ThietBi { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Số lượng nhập phải lớn hơn 0")]
        [Display(Name = "Số lượng nhập")]
        public int SoLuong { get; set; }

        [Display(Name = "Đơn giá nhập (VNĐ)")]
        public decimal DonGia { get; set; } = 0;

        [Display(Name = "Tổng tiền (VNĐ)")]
        public decimal TongTien { get; set; } = 0;

        public decimal SoDuTruoc { get; set; } = 0;

        public decimal SoDuSau { get; set; } = 0;

        [Display(Name = "Người thực hiện")]
        public string? NguoiNhap { get; set; }

        public int? MaYC { get; set; }

        [Display(Name = "Ghi chú")]
        public string? GhiChu { get; set; }
    }

    // 5. Bảng Phiếu xuất kho (Cộng tiền vào tài khoản quỹ kho - hỗ trợ Combo)
    public class PhieuXuat
    {
        [Key]
        public int MaPX { get; set; }

        [Display(Name = "Ngày xuất")]
        public DateTime NgayXuat { get; set; } = DateTime.Now;

        [Display(Name = "Thiết bị chính")]
        public int? MaTB { get; set; }

        [ForeignKey("MaTB")]
        public ThietBi? ThietBi { get; set; }

        [Display(Name = "Tổng số lượng xuất")]
        public int SoLuong { get; set; }

        [Display(Name = "Tổng tiền (VNĐ)")]
        public decimal TongTien { get; set; } = 0;

        public decimal SoDuTruoc { get; set; } = 0;

        public decimal SoDuSau { get; set; } = 0;

        [Required(ErrorMessage = "Vui lòng nhập tên kỹ thuật viên nhận")]
        [Display(Name = "Kỹ thuật viên nhận")]
        public string NguoiNhanKTV { get; set; } = string.Empty;

        [Display(Name = "Thủ kho xuất")]
        public string? NguoiXuat { get; set; }

        [Display(Name = "Mã yêu cầu")]
        public int? MaYC { get; set; }

        [Display(Name = "Ghi chú")]
        public string? GhiChu { get; set; }

        public ICollection<PhieuXuatChiTiet> ChiTiets { get; set; } = new List<PhieuXuatChiTiet>();
    }

    // 5b. Chi tiết từng thiết bị trong Phiếu xuất kho
    public class PhieuXuatChiTiet
    {
        [Key]
        public int MaCTPX { get; set; }

        public int MaPX { get; set; }

        [ForeignKey("MaPX")]
        public PhieuXuat? PhieuXuat { get; set; }

        public int MaTB { get; set; }

        [ForeignKey("MaTB")]
        public ThietBi? ThietBi { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Số lượng xuất phải lớn hơn 0")]
        public int SoLuong { get; set; }

        public decimal DonGia { get; set; } = 0;

        public decimal ThanhTien { get; set; } = 0;

        [Display(Name = "Serial / MAC")]
        public string? SerialList { get; set; }
    }

    // 6. Bảng Yêu cầu Nhập / Xuất thiết bị (KTV hoặc Thủ kho gửi)
    public class YeuCauXuat
    {
        [Key]
        public int MaYC { get; set; }

        [Display(Name = "Loại yêu cầu")]
        public string LoaiYeuCau { get; set; } = "Xuat"; // Xuat | Nhap

        [Display(Name = "Ngày yêu cầu")]
        public DateTime NgayYeuCau { get; set; } = DateTime.Now;

        [Display(Name = "Thiết bị chính")]
        public int? MaTB { get; set; }

        [ForeignKey("MaTB")]
        public ThietBi? ThietBi { get; set; }

        [Display(Name = "Tổng số lượng")]
        public int SoLuong { get; set; } = 1;

        [Required(ErrorMessage = "Vui lòng nhập tên người yêu cầu")]
        [Display(Name = "Người yêu cầu (KTV / Thủ kho)")]
        public string TenKTV { get; set; } = string.Empty;

        public string? TaiKhoanKTV { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập thông tin khách hàng / đơn hàng")]
        [Display(Name = "Khách hàng / Hợp đồng / Nguồn nhập")]
        public string KhachHangHopDong { get; set; } = string.Empty;

        [Display(Name = "Ghi chú")]
        public string? LyDoGhiChu { get; set; }

        [Display(Name = "Trạng thái")]
        public string TrangThai { get; set; } = "ChoDuyet"; // ChoDuyet | DaXuat | TuChoi

        public DateTime? NgayXuLy { get; set; }

        public string? NguoiXuLy { get; set; }

        public string? LyDoTuChoi { get; set; }

        public int? MaPX { get; set; }

        public int? MaPN { get; set; }

        public ICollection<YeuCauXuatChiTiet> ChiTiets { get; set; } = new List<YeuCauXuatChiTiet>();
    }

    // 6b. Chi tiết từng thiết bị trong Yêu cầu
    public class YeuCauXuatChiTiet
    {
        [Key]
        public int MaCTYC { get; set; }

        public int MaYC { get; set; }

        [ForeignKey("MaYC")]
        public YeuCauXuat? YeuCauXuat { get; set; }

        public int MaTB { get; set; }

        [ForeignKey("MaTB")]
        public ThietBi? ThietBi { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Số lượng yêu cầu phải lớn hơn 0")]
        public int SoLuong { get; set; } = 1;
    }

    // 7. Bảng Khách hàng lắp đặt (Phân công cho KTV)
    public class KhachHang
    {
        [Key]
        public int MaKH { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập mã hợp đồng")]
        [Display(Name = "Mã hợp đồng")]
        public string MaHopDong { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập họ tên khách hàng")]
        [Display(Name = "Tên khách hàng")]
        public string HoTen { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập số điện thoại")]
        [Display(Name = "Số điện thoại")]
        public string SoDienThoai { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập địa chỉ lắp đặt")]
        [Display(Name = "Địa chỉ lắp đặt")]
        public string DiaChi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập gói cước triển khai")]
        [Display(Name = "Gói cước / Dịch vụ")]
        public string GoiCuoc { get; set; } = string.Empty;

        [Display(Name = "KTV phụ trách")]
        public string? TaiKhoanKTVPhuTrach { get; set; }

        [Display(Name = "Thiết bị gợi ý")]
        public int? MaTBGoiY { get; set; }

        [ForeignKey("MaTBGoiY")]
        public ThietBi? ThietBiGoiY { get; set; }
    }

    // 8. Bảng Thông báo biến động tài khoản & nhắc xuất Excel cho Thủ kho
    public class ThongBaoKho
    {
        [Key]
        public int MaTBao { get; set; }

        public DateTime NgayTao { get; set; } = DateTime.Now;

        public string LoaiGiaoDich { get; set; } = "XuatKho"; // NhapKho | XuatKho

        public int MaPhieu { get; set; }

        public string TieuDe { get; set; } = string.Empty;

        public string NoiDung { get; set; } = string.Empty;

        public decimal SoTienBienDong { get; set; } = 0; // NhapKho: âm (-), XuatKho: dương (+)

        public decimal SoDuSau { get; set; } = 0;

        public bool DaXuatExcel { get; set; } = false;
    }
}
