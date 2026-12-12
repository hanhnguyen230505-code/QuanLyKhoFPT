using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QuanLyKhoFPT.Data;
using QuanLyKhoFPT.Helpers;
using QuanLyKhoFPT.Models;

namespace QuanLyKhoFPT.Controllers
{
    public class YeuCauXuatController : Controller
    {
        private readonly AppDbContext _db;

        public YeuCauXuatController(AppDbContext db) => _db = db;

        private bool IsLoggedIn() => HttpContext.Session.GetString("User") != null;
        private bool IsThuKho() => HttpContext.Session.GetString("Role") == "ThuKho";
        private string CurrentUser() => HttpContext.Session.GetString("User") ?? string.Empty;
        private string CurrentUsername() => HttpContext.Session.GetString("Username") ?? string.Empty;

        public IActionResult Index(string? trangThai)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var baseQuery = _db.YeuCauXuats
                .Include(y => y.ThietBi)
                .Include(y => y.ChiTiets)
                .ThenInclude(c => c.ThietBi)
                .AsQueryable();

            if (!IsThuKho())
            {
                var user = CurrentUser();
                var username = CurrentUsername();
                baseQuery = baseQuery.Where(y => y.TaiKhoanKTV == username || y.TenKTV == user);
            }

            var allItems = baseQuery
                .OrderBy(y => y.TrangThai == "ChoDuyet" ? 0 : (y.TrangThai == "DaXuat" ? 1 : 2))
                .ThenByDescending(y => y.NgayYeuCau)
                .ToList();

            ViewBag.ChoDuyetCount = allItems.Count(y => y.TrangThai == "ChoDuyet");
            ViewBag.DaXuatCount = allItems.Count(y => y.TrangThai == "DaXuat");
            ViewBag.TuChoiCount = allItems.Count(y => y.TrangThai == "TuChoi");
            ViewBag.TongCount = allItems.Count;

            var filter = string.IsNullOrEmpty(trangThai) ? "all" : trangThai;
            ViewBag.TrangThai = filter;
            ViewBag.NextMaHopDong = OrderCodeHelper.GetNextOrderCode(_db);
            ViewBag.LastApprovedCode = OrderCodeHelper.GetLastApprovedOrderCode(_db);

            var filtered = filter == "all"
                ? allItems
                : allItems.Where(y => y.TrangThai == filter).ToList();

            return View(filtered);
        }

        public IActionResult Create(int? maTB, int? maKH, string? combo = null, string? loaiYeuCau = null)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var username = CurrentUsername();
            var thietBis = _db.ThietBis.OrderBy(t => t.MaCode ?? "").ThenBy(t => t.MaTB).ToList();
            var khachHangs = _db.KhachHangs
                .OrderByDescending(k => k.TaiKhoanKTVPhuTrach == username)
                .ThenBy(k => k.MaKH)
                .ToList();

            var selectedKh = maKH.HasValue ? khachHangs.FirstOrDefault(k => k.MaKH == maKH.Value) : null;
            var initialMaTB = maTB ?? selectedKh?.MaTBGoiY;

            ViewBag.MaTB = new SelectList(thietBis, "MaTB", "TenTB", initialMaTB);
            ViewBag.ThietBis = thietBis;
            ViewBag.KhachHangs = khachHangs;
            ViewBag.MaKHSelected = maKH;
            ViewBag.ComboSelected = combo;
            ViewBag.KtvNames = _db.NguoiDungs
                .Where(u => u.VaiTro == "KTV")
                .ToDictionary(u => u.TenDangNhap, u => u.HoTen);
            ViewBag.NextMaHopDong = OrderCodeHelper.GetNextOrderCode(_db);
            ViewBag.LastApprovedCode = OrderCodeHelper.GetLastApprovedOrderCode(_db);

            return View(new YeuCauXuat
            {
                LoaiYeuCau = loaiYeuCau == "Nhap" ? "Nhap" : "Xuat",
                MaTB = initialMaTB,
                SoLuong = 1,
                TenKTV = CurrentUser(),
                KhachHangHopDong = selectedKh != null
                    ? $"{selectedKh.MaHopDong} - {selectedKh.HoTen} - {selectedKh.SoDienThoai} ({selectedKh.DiaChi})"
                    : string.Empty,
                LyDoGhiChu = selectedKh != null
                    ? $"Triển khai gói {selectedKh.GoiCuoc}"
                    : null
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(
            YeuCauXuat yc,
            int[]? maTBs = null,
            int[]? soLuongs = null,
            bool luuKhachHangMoi = false,
            string? maHopDongMoi = null,
            string? hoTenMoi = null,
            string? sdtMoi = null,
            string? diaChiMoi = null,
            string? goiCuocMoi = null)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            yc.LoaiYeuCau = yc.LoaiYeuCau == "Nhap" ? "Nhap" : "Xuat";

            // Gom danh sách thiết bị từ dòng Combo (hoặc fallback từ MaTB/SoLuong đơn)
            var mergedItems = new Dictionary<int, int>();
            if (maTBs != null && soLuongs != null && maTBs.Length > 0)
            {
                for (int i = 0; i < maTBs.Length; i++)
                {
                    var id = maTBs[i];
                    var qty = i < soLuongs.Length ? soLuongs[i] : 0;
                    if (id > 0 && qty > 0)
                    {
                        mergedItems[id] = mergedItems.GetValueOrDefault(id) + qty;
                    }
                }
            }
            else if (yc.MaTB.HasValue && yc.MaTB.Value > 0 && yc.SoLuong > 0)
            {
                mergedItems[yc.MaTB.Value] = yc.SoLuong;
            }

            if (mergedItems.Count == 0)
            {
                ModelState.AddModelError("", "Vui lòng chọn ít nhất 1 thiết bị với số lượng lớn hơn 0.");
            }
            else
            {
                foreach (var kv in mergedItems)
                {
                    if (_db.ThietBis.Find(kv.Key) == null)
                    {
                        ModelState.AddModelError("", $"Thiết bị mã #{kv.Key} không tồn tại.");
                        break;
                    }
                }
            }

            if (yc.LoaiYeuCau == "Xuat" && luuKhachHangMoi)
            {
                if (string.IsNullOrWhiteSpace(hoTenMoi) || string.IsNullOrWhiteSpace(sdtMoi) || string.IsNullOrWhiteSpace(diaChiMoi))
                {
                    ModelState.AddModelError("", "Khi thêm khách hàng mới, vui lòng nhập đầy đủ Tên khách hàng, Số điện thoại và Địa chỉ lắp đặt.");
                }
                else
                {
                    var hd = string.IsNullOrWhiteSpace(maHopDongMoi) ? $"HĐ-{DateTime.Now:yyyyMMddHHmm}" : maHopDongMoi.Trim();
                    var goi = string.IsNullOrWhiteSpace(goiCuocMoi) ? "Lắp đặt mới" : goiCuocMoi.Trim();
                    yc.KhachHangHopDong = $"{hd} - {hoTenMoi.Trim()} - {sdtMoi.Trim()} ({diaChiMoi.Trim()})";
                    ModelState.Remove(nameof(yc.KhachHangHopDong));
                    if (string.IsNullOrWhiteSpace(yc.LyDoGhiChu))
                    {
                        yc.LyDoGhiChu = $"Triển khai gói {goi}";
                    }
                }
            }

            if (ModelState.IsValid && mergedItems.Count > 0)
            {
                var firstItem = mergedItems.First();

                if (yc.LoaiYeuCau == "Xuat" && luuKhachHangMoi && !string.IsNullOrWhiteSpace(hoTenMoi))
                {
                    var hd = string.IsNullOrWhiteSpace(maHopDongMoi) ? $"HĐ-{DateTime.Now:yyyyMMddHHmm}" : maHopDongMoi.Trim();
                    var goi = string.IsNullOrWhiteSpace(goiCuocMoi) ? "Lắp đặt mới" : goiCuocMoi.Trim();
                    _db.KhachHangs.Add(new KhachHang
                    {
                        MaHopDong = hd,
                        HoTen = hoTenMoi.Trim(),
                        SoDienThoai = sdtMoi!.Trim(),
                        DiaChi = diaChiMoi!.Trim(),
                        GoiCuoc = goi,
                        TaiKhoanKTVPhuTrach = CurrentUsername(),
                        MaTBGoiY = firstItem.Key
                    });
                }

                yc.MaTB = firstItem.Key;
                yc.SoLuong = mergedItems.Values.Sum();
                yc.NgayYeuCau = DateTime.Now;
                yc.TrangThai = "ChoDuyet";
                yc.TaiKhoanKTV = CurrentUsername();
                yc.ChiTiets = mergedItems.Select(kv => new YeuCauXuatChiTiet
                {
                    MaTB = kv.Key,
                    SoLuong = kv.Value
                }).ToList();

                _db.YeuCauXuats.Add(yc);
                _db.SaveChanges();

                var loaiText = yc.LoaiYeuCau == "Nhap" ? "nhập kho" : "xuất kho";
                TempData["Success"] = $"Đã gửi yêu cầu {loaiText} {yc.ChiTiets.Count} dòng thiết bị (tổng {yc.SoLuong}) tới Thủ kho!";
                return RedirectToAction("Index");
            }

            var username = CurrentUsername();
            var thietBis = _db.ThietBis.OrderBy(t => t.MaCode ?? "").ThenBy(t => t.TenTB).ToList();
            ViewBag.MaTB = new SelectList(thietBis, "MaTB", "TenTB", yc.MaTB);
            ViewBag.ThietBis = thietBis;
            ViewBag.KhachHangs = _db.KhachHangs
                .OrderByDescending(k => k.TaiKhoanKTVPhuTrach == username)
                .ThenBy(k => k.MaKH)
                .ToList();
            ViewBag.KtvNames = _db.NguoiDungs
                .Where(u => u.VaiTro == "KTV")
                .ToDictionary(u => u.TenDangNhap, u => u.HoTen);
            ViewBag.NextMaHopDong = OrderCodeHelper.GetNextOrderCode(_db);
            ViewBag.LastApprovedCode = OrderCodeHelper.GetLastApprovedOrderCode(_db);
            return View(yc);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult DuyetVaXuat(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho())
            {
                TempData["Error"] = "Chỉ Thủ kho mới có quyền duyệt yêu cầu nhập / xuất thiết bị!";
                return RedirectToAction("Index");
            }

            var yc = _db.YeuCauXuats
                .Include(y => y.ChiTiets)
                .ThenInclude(c => c.ThietBi)
                .Include(y => y.ThietBi)
                .FirstOrDefault(y => y.MaYC == id);

            if (yc == null)
            {
                TempData["Error"] = "Không tìm thấy yêu cầu!";
                return RedirectToAction("Index");
            }

            if (yc.TrangThai != "ChoDuyet")
            {
                TempData["Error"] = $"Yêu cầu #YC{yc.MaYC} đã được xử lý trước đó.";
                return RedirectToAction("Index");
            }

            var lines = yc.ChiTiets.Any()
                ? yc.ChiTiets.Select(c => (c.MaTB, c.SoLuong)).ToList()
                : (yc.MaTB.HasValue ? new List<(int MaTB, int SoLuong)> { (yc.MaTB.Value, yc.SoLuong) } : new());

            if (lines.Count == 0)
            {
                TempData["Error"] = "Yêu cầu không có thiết bị hợp lệ!";
                return RedirectToAction("Index");
            }

            var loadedDevices = new Dictionary<int, ThietBi>();
            foreach (var line in lines)
            {
                var tb = _db.ThietBis.Find(line.MaTB);
                if (tb == null)
                {
                    TempData["Error"] = $"Thiết bị #{line.MaTB} không còn tồn tại trong kho!";
                    return RedirectToAction("Index");
                }
                if (yc.LoaiYeuCau != "Nhap" && tb.SoLuongTon < line.SoLuong)
                {
                    TempData["Error"] = $"Không đủ tồn kho \"{tb.TenTB}\" (cần {line.SoLuong}, tồn hiện tại {tb.SoLuongTon}).";
                    return RedirectToAction("Index");
                }
                loadedDevices[line.MaTB] = tb;
            }

            // Nhánh 1: Duyệt yêu cầu NHẬP KHO -> Cộng tồn kho, trừ tiền tài khoản Thủ kho, thông báo xuất Excel & In hóa đơn nhập
            if (yc.LoaiYeuCau == "Nhap")
            {
                PhieuNhap? firstPn = null;
                decimal tongChi = 0;

                foreach (var line in lines)
                {
                    var tb = loadedDevices[line.MaTB];
                    tb.SoLuongTon += line.SoLuong;
                    var thanhTien = line.SoLuong * tb.DonGia;
                    tongChi += thanhTien;

                    var pn = new PhieuNhap
                    {
                        MaTB = line.MaTB,
                        SoLuong = line.SoLuong,
                        DonGia = tb.DonGia,
                        TongTien = thanhTien,
                        NgayNhap = DateTime.Now,
                        NguoiNhap = $"{CurrentUser()} (Duyệt YC #{yc.MaYC} - {yc.TenKTV})",
                        MaYC = yc.MaYC,
                        GhiChu = string.IsNullOrWhiteSpace(yc.LyDoGhiChu)
                            ? $"Nhập theo #YC{yc.MaYC} - {yc.KhachHangHopDong}"
                            : $"{yc.KhachHangHopDong} | {yc.LyDoGhiChu}"
                    };
                    _db.PhieuNhaps.Add(pn);
                    _db.SaveChanges();

                    var (soDuTruoc, soDuSau) = TaiKhoanKhoHelper.GhiNhanBienDong(
                        _db,
                        "NhapKho",
                        pn.MaPN,
                        -thanhTien,
                        $"Duyệt nhập #YC{yc.MaYC}: +{line.SoLuong} {tb.TenTB} | Trừ {-thanhTien:N0}đ từ tài khoản | Cần xuất Excel & in hóa đơn");
                    pn.SoDuTruoc = soDuTruoc;
                    pn.SoDuSau = soDuSau;

                    firstPn ??= pn;
                }

                yc.TrangThai = "DaXuat";
                yc.NgayXuLy = DateTime.Now;
                yc.NguoiXuLy = CurrentUser();
                yc.MaPN = firstPn?.MaPN;
                _db.SaveChanges();

                TempData["Success"] = $"Đã duyệt yêu cầu nhập #YC{yc.MaYC} (-{tongChi:N0}đ vào tài khoản). Vui lòng in hóa đơn bên dưới!";
                return RedirectToAction("InPhieuNhap", "ThietBi", new { id = firstPn!.MaPN });
            }

            // Nhánh 2: Duyệt yêu cầu XUẤT KHO -> Trừ tồn kho, cộng tiền vào tài khoản Thủ kho, thông báo xuất Excel & In hóa đơn xuất
            var chiTiets = new List<PhieuXuatChiTiet>();
            foreach (var line in lines)
            {
                var tb = loadedDevices[line.MaTB];
                tb.SoLuongTon -= line.SoLuong;
                chiTiets.Add(new PhieuXuatChiTiet
                {
                    MaTB = line.MaTB,
                    SoLuong = line.SoLuong,
                    DonGia = tb.DonGia,
                    ThanhTien = line.SoLuong * tb.DonGia
                });
            }

            var tongTienXuat = chiTiets.Sum(c => c.ThanhTien);
            var ghiChuPhieu = string.IsNullOrWhiteSpace(yc.LyDoGhiChu)
                ? $"Xuất theo #YC{yc.MaYC} - {yc.KhachHangHopDong}"
                : $"{yc.KhachHangHopDong} | {yc.LyDoGhiChu}";

            var px = new PhieuXuat
            {
                MaTB = lines.First().MaTB,
                SoLuong = lines.Sum(l => l.SoLuong),
                TongTien = tongTienXuat,
                NguoiNhanKTV = yc.TenKTV,
                NguoiXuat = CurrentUser(),
                MaYC = yc.MaYC,
                NgayXuat = DateTime.Now,
                GhiChu = ghiChuPhieu,
                ChiTiets = chiTiets
            };

            _db.PhieuXuats.Add(px);
            _db.SaveChanges();

            var (duTruoc, duSau) = TaiKhoanKhoHelper.GhiNhanBienDong(
                _db,
                "XuatKho",
                px.MaPX,
                +tongTienXuat,
                $"Duyệt xuất #YC{yc.MaYC} cho {yc.TenKTV} | Cộng +{tongTienXuat:N0}đ vào tài khoản | Cần xuất Excel & in hóa đơn");
            px.SoDuTruoc = duTruoc;
            px.SoDuSau = duSau;

            yc.TrangThai = "DaXuat";
            yc.NgayXuLy = DateTime.Now;
            yc.NguoiXuLy = CurrentUser();
            yc.MaPX = px.MaPX;
            _db.SaveChanges();

            TempData["Success"] = $"Đã duyệt #YC{yc.MaYC} và xuất {px.ChiTiets.Count} dòng thiết bị (+{tongTienXuat:N0}đ vào tài khoản). Vui lòng in hóa đơn bên dưới!";
            return RedirectToAction("InPhieuXuat", "ThietBi", new { id = px.MaPX });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult TuChoi(int id, string? lyDoTuChoi)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho())
            {
                TempData["Error"] = "Chỉ Thủ kho mới có quyền từ chối yêu cầu!";
                return RedirectToAction("Index");
            }

            var yc = _db.YeuCauXuats.Find(id);
            if (yc == null || yc.TrangThai != "ChoDuyet")
            {
                TempData["Error"] = "Yêu cầu không tồn tại hoặc đã được xử lý.";
                return RedirectToAction("Index");
            }

            yc.TrangThai = "TuChoi";
            yc.NgayXuLy = DateTime.Now;
            yc.NguoiXuLy = CurrentUser();
            yc.LyDoTuChoi = string.IsNullOrWhiteSpace(lyDoTuChoi) ? "Thủ kho từ chối yêu cầu" : lyDoTuChoi.Trim();
            _db.SaveChanges();

            TempData["Success"] = $"Đã từ chối yêu cầu #YC{yc.MaYC}.";
            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult PendingCount()
        {
            if (!IsLoggedIn() || !IsThuKho())
            {
                return Json(new { count = 0, excelCount = 0, soDu = 0, items = Array.Empty<object>(), excelItems = Array.Empty<object>() });
            }

            var pendingRaw = _db.YeuCauXuats
                .Include(y => y.ThietBi)
                .Include(y => y.ChiTiets)
                .ThenInclude(c => c.ThietBi)
                .Where(y => y.TrangThai == "ChoDuyet")
                .OrderByDescending(y => y.NgayYeuCau)
                .ToList();

            var items = pendingRaw.Select(y =>
            {
                var summary = y.ChiTiets.Any()
                    ? string.Join(" + ", y.ChiTiets.Select(c => $"{c.SoLuong} {c.ThietBi?.DonViTinh ?? ""} {c.ThietBi?.TenTB ?? ""}".Trim()))
                    : $"{y.SoLuong} {y.ThietBi?.DonViTinh ?? ""} {y.ThietBi?.TenTB ?? ""}".Trim();

                return new
                {
                    maYC = y.MaYC,
                    loai = y.LoaiYeuCau == "Nhap" ? "Nhập kho" : "Xuất kho",
                    tenKTV = y.TenKTV,
                    summary,
                    khachHang = y.KhachHangHopDong,
                    thoiGian = y.NgayYeuCau.ToString("dd/MM HH:mm")
                };
            }).ToList();

            var excelRaw = _db.ThongBaoKhos
                .Where(t => !t.DaXuatExcel)
                .OrderByDescending(t => t.NgayTao)
                .Take(6)
                .Select(t => new
                {
                    maTBao = t.MaTBao,
                    tieuDe = t.TieuDe,
                    noiDung = t.NoiDung,
                    loai = t.LoaiGiaoDich,
                    maPhieu = t.MaPhieu,
                    thoiGian = t.NgayTao.ToString("dd/MM HH:mm")
                })
                .ToList();

            var excelCount = _db.ThongBaoKhos.Count(t => !t.DaXuatExcel);
            var soDu = TaiKhoanKhoHelper.GetSoDuThuKho(_db);

            return Json(new
            {
                count = items.Count + excelCount,
                pendingCount = items.Count,
                excelCount,
                soDu,
                items,
                excelItems = excelRaw
            });
        }
    }
}
