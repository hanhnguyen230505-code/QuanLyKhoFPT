using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using QuanLyKhoFPT.Data;
using QuanLyKhoFPT.Helpers;
using QuanLyKhoFPT.Models;

namespace QuanLyKhoFPT.Controllers
{
    public class ThietBiController : Controller
    {
        private readonly AppDbContext _db;

        public ThietBiController(AppDbContext db) => _db = db;

        private bool IsLoggedIn() => HttpContext.Session.GetString("User") != null;
        private bool IsThuKho() => HttpContext.Session.GetString("Role") == "ThuKho";

        // Danh sách thiết bị + Tìm kiếm + Lọc theo loại
        public IActionResult Index(string? keyword, int? maLoai)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var query = _db.ThietBis
                .Include(t => t.LoaiThietBi)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim().ToLower();
                query = query.Where(t => t.TenTB.ToLower().Contains(kw) ||
                                         (t.MaCode != null && t.MaCode.ToLower().Contains(kw)) ||
                                         (t.VaiTroKyThuat != null && t.VaiTroKyThuat.ToLower().Contains(kw)) ||
                                         (t.CachTinhTien != null && t.CachTinhTien.ToLower().Contains(kw)) ||
                                         (t.MoTa != null && t.MoTa.ToLower().Contains(kw)) ||
                                         (t.LoaiThietBi != null && t.LoaiThietBi.TenLoai.ToLower().Contains(kw)));
            }

            if (maLoai.HasValue && maLoai.Value > 0)
            {
                query = query.Where(t => t.MaLoai == maLoai.Value);
            }

            ViewBag.Keyword = keyword;
            ViewBag.MaLoaiSelected = maLoai;
            ViewBag.LoaiThietBis = _db.LoaiThietBis.OrderBy(l => l.TenLoai).ToList();

            ViewBag.TongTonKho = _db.ThietBis.Sum(t => (int?)t.SoLuongTon) ?? 0;
            ViewBag.TongThietBi = _db.ThietBis.Count();
            ViewBag.TongLoai = _db.LoaiThietBis.Count();
            ViewBag.SapHet = _db.ThietBis.Count(t => t.SoLuongTon <= 10);
            ViewBag.TongPhieuNhap = _db.PhieuNhaps.Count();
            ViewBag.TongPhieuXuat = _db.PhieuXuats.Count();
            ViewBag.ChoDuyetCount = _db.YeuCauXuats.Count(y => y.TrangThai == "ChoDuyet");

            return View(query.OrderBy(t => t.MaTB).ToList());
        }

        // Xuất danh sách tồn kho ra CSV (mở trực tiếp bằng Excel chuẩn UTF-8)
        public IActionResult ExportTonKhoCsv()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var list = _db.ThietBis
                .Include(t => t.LoaiThietBi)
                .OrderBy(t => t.MaTB)
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine("MaTB,TenThietBi,LoaiThietBi,DonGiaVND,VaiTroKyThuat,GiaLeTachRieng,CachTinhTienThucTe,DonViTinh,SoLuongTon,GiaTriTonKhoVND,TrangThai");
            foreach (var tb in list)
            {
                var code = string.IsNullOrWhiteSpace(tb.MaCode) ? $"TB{tb.MaTB:D2}" : tb.MaCode;
                var trangThai = tb.SoLuongTon == 0 ? "Het hang" : (tb.SoLuongTon <= 10 ? "Sap het" : "San sang");
                sb.AppendLine(string.Join(",",
                    CsvEscape(code),
                    CsvEscape(tb.TenTB),
                    CsvEscape(tb.LoaiThietBi?.TenLoai ?? ""),
                    tb.DonGia.ToString("0"),
                    CsvEscape(tb.VaiTroKyThuat ?? ""),
                    CsvEscape(tb.GiaLe ?? ""),
                    CsvEscape(tb.CachTinhTien ?? ""),
                    CsvEscape(tb.DonViTinh),
                    tb.SoLuongTon.ToString(),
                    (tb.SoLuongTon * tb.DonGia).ToString("0"),
                    CsvEscape(trangThai)));
            }

            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(bytes, "text/csv; charset=utf-8", $"TonKhoFPT_{DateTime.Now:yyyyMMdd_HHmm}.csv");
        }

        // Thêm thiết bị mới
        public IActionResult Create()
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho()) { TempData["Error"] = "Chức năng này chỉ dành cho Thủ kho!"; return RedirectToAction("Index"); }
            ViewBag.MaLoai = new SelectList(_db.LoaiThietBis.OrderBy(l => l.TenLoai), "MaLoai", "TenLoai");
            return View(new ThietBi());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(ThietBi tb)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho()) { TempData["Error"] = "Chức năng này chỉ dành cho Thủ kho!"; return RedirectToAction("Index"); }

            if (ModelState.IsValid)
            {
                _db.ThietBis.Add(tb);
                _db.SaveChanges();
                TempData["Success"] = $"Đã thêm thiết bị \"{tb.TenTB}\" thành công!";
                return RedirectToAction("Index");
            }

            ViewBag.MaLoai = new SelectList(_db.LoaiThietBis.OrderBy(l => l.TenLoai), "MaLoai", "TenLoai", tb.MaLoai);
            return View(tb);
        }

        // Sửa thông tin thiết bị
        public IActionResult Edit(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho()) { TempData["Error"] = "Chức năng này chỉ dành cho Thủ kho!"; return RedirectToAction("Index"); }

            var tb = _db.ThietBis.Find(id);
            if (tb == null)
            {
                TempData["Error"] = "Không tìm thấy thiết bị!";
                return RedirectToAction("Index");
            }

            ViewBag.MaLoai = new SelectList(_db.LoaiThietBis.OrderBy(l => l.TenLoai), "MaLoai", "TenLoai", tb.MaLoai);
            return View(tb);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(ThietBi tb)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho()) { TempData["Error"] = "Chức năng này chỉ dành cho Thủ kho!"; return RedirectToAction("Index"); }

            if (ModelState.IsValid)
            {
                var existing = _db.ThietBis.Find(tb.MaTB);
                if (existing == null)
                {
                    TempData["Error"] = "Thiết bị không còn tồn tại!";
                    return RedirectToAction("Index");
                }

                existing.MaCode = tb.MaCode;
                existing.TenTB = tb.TenTB;
                existing.DonViTinh = tb.DonViTinh;
                existing.SoLuongTon = tb.SoLuongTon;
                existing.DonGia = tb.DonGia;
                existing.VaiTroKyThuat = tb.VaiTroKyThuat;
                existing.GiaLe = tb.GiaLe;
                existing.CachTinhTien = tb.CachTinhTien;
                existing.MoTa = tb.MoTa;
                existing.MaLoai = tb.MaLoai;
                _db.SaveChanges();

                TempData["Success"] = $"Đã cập nhật thiết bị \"{tb.TenTB}\"!";
                return RedirectToAction("Index");
            }

            ViewBag.MaLoai = new SelectList(_db.LoaiThietBis.OrderBy(l => l.TenLoai), "MaLoai", "TenLoai", tb.MaLoai);
            return View(tb);
        }

        // Xóa thiết bị (kèm dọn phiếu và liên kết liên quan)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho()) { TempData["Error"] = "Chức năng này chỉ dành cho Thủ kho!"; return RedirectToAction("Index"); }

            var tb = _db.ThietBis.Find(id);
            if (tb == null)
            {
                TempData["Error"] = "Không tìm thấy thiết bị cần xóa!";
                return RedirectToAction("Index");
            }

            foreach (var kh in _db.KhachHangs.Where(k => k.MaTBGoiY == id))
            {
                kh.MaTBGoiY = null;
            }
            _db.PhieuXuatChiTiets.RemoveRange(_db.PhieuXuatChiTiets.Where(c => c.MaTB == id));
            _db.YeuCauXuatChiTiets.RemoveRange(_db.YeuCauXuatChiTiets.Where(c => c.MaTB == id));
            _db.PhieuNhaps.RemoveRange(_db.PhieuNhaps.Where(p => p.MaTB == id));
            _db.PhieuXuats.RemoveRange(_db.PhieuXuats.Where(p => p.MaTB == id));
            _db.YeuCauXuats.RemoveRange(_db.YeuCauXuats.Where(y => y.MaTB == id));
            _db.ThietBis.Remove(tb);
            _db.SaveChanges();

            TempData["Success"] = $"Đã xóa thiết bị \"{tb.TenTB}\" khỏi kho!";
            return RedirectToAction("Index");
        }

        // Nhập kho (Cộng tồn kho, trừ tiền tài khoản Thủ kho, thông báo xuất Excel & bắt buộc chuyển tới In hóa đơn)
        public IActionResult NhapKho(int? maTB)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho()) { TempData["Error"] = "Chức năng này chỉ dành cho Thủ kho!"; return RedirectToAction("Index"); }
            var thietBis = _db.ThietBis.OrderBy(t => t.MaCode ?? "").ThenBy(t => t.TenTB).ToList();
            var selected = maTB.HasValue ? thietBis.FirstOrDefault(t => t.MaTB == maTB.Value) : null;
            ViewBag.MaTB = new SelectList(thietBis, "MaTB", "TenTB", maTB);
            ViewBag.ThietBis = thietBis;
            ViewBag.SoDuTaiKhoan = TaiKhoanKhoHelper.GetSoDuThuKho(_db);
            return View(new PhieuNhap { MaTB = maTB ?? 0, SoLuong = 1, DonGia = selected?.DonGia ?? 0 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult NhapKho(PhieuNhap pn)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho()) { TempData["Error"] = "Chức năng này chỉ dành cho Thủ kho!"; return RedirectToAction("Index"); }

            var tb = _db.ThietBis.Find(pn.MaTB);
            if (tb != null && pn.SoLuong > 0)
            {
                var donGia = pn.DonGia > 0 ? pn.DonGia : tb.DonGia;
                var tongTien = pn.SoLuong * donGia;

                tb.SoLuongTon += pn.SoLuong; // Cộng tồn kho
                pn.DonGia = donGia;
                pn.TongTien = tongTien;
                pn.NgayNhap = DateTime.Now;
                pn.NguoiNhap = HttpContext.Session.GetString("User");
                _db.PhieuNhaps.Add(pn);
                _db.SaveChanges();

                var (soDuTruoc, soDuSau) = TaiKhoanKhoHelper.GhiNhanBienDong(
                    _db,
                    "NhapKho",
                    pn.MaPN,
                    -tongTien,
                    $"Nhập +{pn.SoLuong} {tb.DonViTinh} {tb.TenTB} | Trừ {-tongTien:N0}đ từ tài khoản | Cần xuất Excel & in hóa đơn");

                pn.SoDuTruoc = soDuTruoc;
                pn.SoDuSau = soDuSau;
                _db.SaveChanges();

                TempData["Success"] = $"Nhập thành công +{pn.SoLuong} {tb.DonViTinh} \"{tb.TenTB}\" (-{tongTien:N0}đ vào tài khoản). Vui lòng in hóa đơn bên dưới!";
                return RedirectToAction("InPhieuNhap", new { id = pn.MaPN });
            }

            ViewBag.Error = tb == null ? "Vui lòng chọn thiết bị hợp lệ!" : "Số lượng nhập phải lớn hơn 0!";
            var thietBis = _db.ThietBis.OrderBy(t => t.MaCode ?? "").ThenBy(t => t.TenTB).ToList();
            ViewBag.MaTB = new SelectList(thietBis, "MaTB", "TenTB", pn.MaTB);
            ViewBag.ThietBis = thietBis;
            ViewBag.SoDuTaiKhoan = TaiKhoanKhoHelper.GetSoDuThuKho(_db);
            return View(pn);
        }

        // Xuất kho trực tiếp cho Kỹ thuật viên (Cộng tiền tài khoản Thủ kho, thông báo xuất Excel & bắt buộc In hóa đơn)
        public IActionResult XuatKho(int? maTB)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho()) { TempData["Error"] = "Chức năng này chỉ dành cho Thủ kho!"; return RedirectToAction("Index"); }
            var thietBis = _db.ThietBis.OrderBy(t => t.MaCode ?? "").ThenBy(t => t.TenTB).ToList();
            ViewBag.MaTB = new SelectList(thietBis, "MaTB", "TenTB", maTB);
            ViewBag.ThietBis = thietBis;
            ViewBag.KtvNames = _db.NguoiDungs
                .Where(u => u.VaiTro == "KTV" && u.HoatDong)
                .OrderBy(u => u.TenDangNhap)
                .Select(u => u.HoTen)
                .ToList();
            ViewBag.NextMaHopDong = OrderCodeHelper.GetNextOrderCode(_db);
            ViewBag.LastApprovedCode = OrderCodeHelper.GetLastApprovedOrderCode(_db);
            ViewBag.SoDuTaiKhoan = TaiKhoanKhoHelper.GetSoDuThuKho(_db);
            return View(new PhieuXuat { MaTB = maTB ?? 0, SoLuong = 1 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult XuatKho(PhieuXuat px, int[]? maTBs = null, int[]? soLuongs = null, decimal[]? donGias = null, string?[]? serials = null)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            if (!IsThuKho()) { TempData["Error"] = "Chức năng này chỉ dành cho Thủ kho!"; return RedirectToAction("Index"); }

            var merged = new Dictionary<int, (int Qty, decimal? Price, List<string> Serials)>();
            if (maTBs != null && soLuongs != null && maTBs.Length > 0)
            {
                for (int i = 0; i < maTBs.Length; i++)
                {
                    var id = maTBs[i];
                    var qty = i < soLuongs.Length ? soLuongs[i] : 0;
                    decimal? price = (donGias != null && i < donGias.Length && donGias[i] > 0) ? donGias[i] : null;
                    var ser = (serials != null && i < serials.Length) ? serials[i]?.Trim() : null;
                    if (id > 0 && qty > 0)
                    {
                        if (!merged.TryGetValue(id, out var entry))
                            entry = (0, price, new List<string>());
                        entry.Qty += qty;
                        if (price.HasValue) entry.Price = price;
                        if (!string.IsNullOrWhiteSpace(ser)) entry.Serials.Add(ser);
                        merged[id] = entry;
                    }
                }
            }
            else if (px.MaTB.HasValue && px.MaTB.Value > 0 && px.SoLuong > 0)
            {
                merged[px.MaTB.Value] = (px.SoLuong, null, new List<string>());
            }

            if (string.IsNullOrWhiteSpace(px.NguoiNhanKTV))
            {
                ViewBag.Error = "Vui lòng nhập tên kỹ thuật viên nhận thiết bị!";
            }
            else if (merged.Count == 0)
            {
                ViewBag.Error = "Vui lòng chọn ít nhất 1 thiết bị với số lượng lớn hơn 0!";
            }
            else
            {
                var devices = new Dictionary<int, ThietBi>();
                foreach (var kv in merged)
                {
                    var tb = _db.ThietBis.Find(kv.Key);
                    if (tb == null)
                    {
                        ViewBag.Error = $"Thiết bị mã #{kv.Key} không tồn tại!";
                        break;
                    }
                    if (tb.SoLuongTon < kv.Value.Qty)
                    {
                        ViewBag.Error = $"Số lượng xuất \"{tb.TenTB}\" ({kv.Value.Qty}) vượt quá tồn kho hiện tại ({tb.SoLuongTon})!";
                        break;
                    }
                    devices[kv.Key] = tb;
                }

                if (ViewBag.Error == null)
                {
                    var chiTiets = new List<PhieuXuatChiTiet>();
                    foreach (var kv in merged)
                    {
                        var tb = devices[kv.Key];
                        tb.SoLuongTon -= kv.Value.Qty;
                        var dg = kv.Value.Price ?? tb.DonGia;
                        chiTiets.Add(new PhieuXuatChiTiet
                        {
                            MaTB = kv.Key,
                            SoLuong = kv.Value.Qty,
                            DonGia = dg,
                            ThanhTien = kv.Value.Qty * dg,
                            SerialList = kv.Value.Serials.Count > 0 ? string.Join(", ", kv.Value.Serials) : null
                        });
                    }

                    var tongTien = chiTiets.Sum(c => c.ThanhTien);
                    px.MaTB = merged.First().Key;
                    px.SoLuong = merged.Values.Sum(v => v.Qty);
                    px.TongTien = tongTien;
                    px.NgayXuat = DateTime.Now;
                    px.NguoiXuat = HttpContext.Session.GetString("User");
                    px.ChiTiets = chiTiets;

                    _db.PhieuXuats.Add(px);
                    _db.SaveChanges();

                    var (soDuTruoc, soDuSau) = TaiKhoanKhoHelper.GhiNhanBienDong(
                        _db,
                        "XuatKho",
                        px.MaPX,
                        +tongTien,
                        $"Xuất {px.SoLuong} thiết bị cho {px.NguoiNhanKTV} | Cộng +{tongTien:N0}đ vào tài khoản | Cần xuất Excel & in hóa đơn");

                    px.SoDuTruoc = soDuTruoc;
                    px.SoDuSau = soDuSau;
                    _db.SaveChanges();

                    TempData["Success"] = $"Xuất thành công {px.ChiTiets.Count} dòng thiết bị (+{tongTien:N0}đ vào tài khoản). Vui lòng in hóa đơn bên dưới!";
                    return RedirectToAction("InPhieuXuat", new { id = px.MaPX });
                }
            }

            var thietBis = _db.ThietBis.OrderBy(t => t.MaCode ?? "").ThenBy(t => t.TenTB).ToList();
            ViewBag.MaTB = new SelectList(thietBis, "MaTB", "TenTB", px.MaTB);
            ViewBag.ThietBis = thietBis;
            ViewBag.KtvNames = _db.NguoiDungs
                .Where(u => u.VaiTro == "KTV" && u.HoatDong)
                .OrderBy(u => u.TenDangNhap)
                .Select(u => u.HoTen)
                .ToList();
            ViewBag.NextMaHopDong = OrderCodeHelper.GetNextOrderCode(_db);
            ViewBag.LastApprovedCode = OrderCodeHelper.GetLastApprovedOrderCode(_db);
            ViewBag.SoDuTaiKhoan = TaiKhoanKhoHelper.GetSoDuThuKho(_db);
            return View(px);
        }

        // Lịch sử Nhập / Xuất kho (Lọc loại phiếu, từ khóa, khoảng ngày)
        public IActionResult LichSu(string? loaiPhieu, string? keyword, DateTime? tuNgay, DateTime? denNgay)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var (nhaps, xuats) = QueryLichSu(keyword, tuNgay, denNgay);

            ViewBag.LoaiPhieu = string.IsNullOrEmpty(loaiPhieu) ? "all" : loaiPhieu;
            ViewBag.Keyword = keyword;
            ViewBag.TuNgay = tuNgay?.ToString("yyyy-MM-dd");
            ViewBag.DenNgay = denNgay?.ToString("yyyy-MM-dd");
            ViewBag.PhieuNhaps = nhaps;
            ViewBag.PhieuXuats = xuats;
            ViewBag.SoDuTaiKhoan = TaiKhoanKhoHelper.GetSoDuThuKho(_db);
            ViewBag.ChuaXuatExcelCount = _db.ThongBaoKhos.Count(t => !t.DaXuatExcel);

            return View();
        }

        public IActionResult ExportLichSuCsv(string? loaiPhieu, string? keyword, DateTime? tuNgay, DateTime? denNgay)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var (nhaps, xuats) = QueryLichSu(keyword, tuNgay, denNgay);
            var filter = string.IsNullOrEmpty(loaiPhieu) ? "all" : loaiPhieu;

            var sb = new StringBuilder();
            sb.AppendLine("LoaiPhieu,MaHoaDon,NgayGio,ThietBi,SoLuong,BienDongTaiKhoanVND,SoDuSauVND,DoiTac_KTV,GhiChu");

            if (filter == "all" || filter == "nhap")
            {
                foreach (var pn in nhaps)
                {
                    var tong = pn.TongTien > 0 ? pn.TongTien : pn.SoLuong * (pn.ThietBi?.DonGia ?? 0);
                    sb.AppendLine(string.Join(",",
                        "NhapKho",
                        $"#PN{pn.MaPN}",
                        pn.NgayNhap.ToString("dd/MM/yyyy HH:mm"),
                        CsvEscape(pn.ThietBi?.TenTB ?? $"TB #{pn.MaTB}"),
                        $"+{pn.SoLuong}",
                        (-tong).ToString("0"),
                        pn.SoDuSau.ToString("0"),
                        CsvEscape(pn.NguoiNhap ?? "Thủ kho FPT"),
                        CsvEscape(pn.GhiChu ?? "")));
                }
            }

            if (filter == "all" || filter == "xuat")
            {
                foreach (var px in xuats)
                {
                    var itemsText = px.ChiTiets.Any()
                        ? string.Join(" + ", px.ChiTiets.Select(c => $"{c.SoLuong} {c.ThietBi?.TenTB ?? $"TB #{c.MaTB}"}"))
                        : $"{px.SoLuong} {px.ThietBi?.TenTB ?? $"TB #{px.MaTB}"}";
                    var totalQty = px.ChiTiets.Any() ? px.ChiTiets.Sum(c => c.SoLuong) : px.SoLuong;
                    var tong = px.TongTien > 0 ? px.TongTien : px.ChiTiets.Sum(c => c.ThanhTien);

                    sb.AppendLine(string.Join(",",
                        "XuatKho",
                        $"#PX{px.MaPX}",
                        px.NgayXuat.ToString("dd/MM/yyyy HH:mm"),
                        CsvEscape(itemsText),
                        $"-{totalQty}",
                        $"+{tong:0}",
                        px.SoDuSau.ToString("0"),
                        CsvEscape(px.NguoiNhanKTV),
                        CsvEscape(px.GhiChu ?? "")));
                }
            }

            // Đánh dấu đã xuất Excel cho các thông báo nếu xuất toàn bộ
            if (IsThuKho() && filter == "all" && string.IsNullOrWhiteSpace(keyword) && !tuNgay.HasValue && !denNgay.HasValue)
            {
                foreach (var tb in _db.ThongBaoKhos.Where(t => !t.DaXuatExcel).ToList())
                {
                    tb.DaXuatExcel = true;
                }
                _db.SaveChanges();
            }

            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(bytes, "text/csv; charset=utf-8", $"HoaDon_LichSuKhoFPT_{DateTime.Now:yyyyMMdd_HHmm}.csv");
        }

        // Xuất Excel (CSV) riêng 1 hóa đơn Nhập kho
        public IActionResult ExportPhieuNhapCsv(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            var pn = _db.PhieuNhaps.Include(p => p.ThietBi).ThenInclude(t => t!.LoaiThietBi).FirstOrDefault(p => p.MaPN == id);
            if (pn == null) return RedirectToAction("LichSu");

            var donGia = pn.DonGia > 0 ? pn.DonGia : (pn.ThietBi?.DonGia ?? 0);
            var tong = pn.TongTien > 0 ? pn.TongTien : pn.SoLuong * donGia;
            var code = string.IsNullOrWhiteSpace(pn.ThietBi?.MaCode) ? $"TB{pn.MaTB:D2}" : pn.ThietBi!.MaCode!;

            var sb = new StringBuilder();
            sb.AppendLine("MaHoaDon,LoaiGiaoDich,NgayNhap,NguoiThucHien,MaThietBi,TenThietBi,DonViTinh,SoLuong,DonGiaVND,ThanhTienVND,BienDongTaiKhoanVND,SoDuTruocVND,SoDuSauVND,GhiChu");
            sb.AppendLine(string.Join(",",
                $"#PN{pn.MaPN}",
                "NhapKho",
                pn.NgayNhap.ToString("dd/MM/yyyy HH:mm"),
                CsvEscape(pn.NguoiNhap ?? "Thủ kho FPT"),
                CsvEscape(code),
                CsvEscape(pn.ThietBi?.TenTB ?? ""),
                CsvEscape(pn.ThietBi?.DonViTinh ?? "Cái"),
                pn.SoLuong.ToString(),
                donGia.ToString("0"),
                tong.ToString("0"),
                (-tong).ToString("0"),
                pn.SoDuTruoc.ToString("0"),
                pn.SoDuSau.ToString("0"),
                CsvEscape(pn.GhiChu ?? "")));

            MarkNotificationExported("NhapKho", id);
            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(bytes, "text/csv; charset=utf-8", $"HoaDon_NhapKho_PN{pn.MaPN}.csv");
        }

        // Xuất Excel (CSV) riêng 1 hóa đơn Xuất kho
        public IActionResult ExportPhieuXuatCsv(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");
            var px = _db.PhieuXuats
                .Include(p => p.ThietBi)
                .Include(p => p.ChiTiets).ThenInclude(c => c.ThietBi)
                .FirstOrDefault(p => p.MaPX == id);
            if (px == null) return RedirectToAction("LichSu");

            var sb = new StringBuilder();
            sb.AppendLine("MaHoaDon,LoaiGiaoDich,NgayXuat,ThuKhoXuat,KTVNhan,MaThietBi,TenThietBi,Serial,DonViTinh,SoLuong,DonGiaVND,ThanhTienVND,TongBienDongTaiKhoanVND,SoDuTruocVND,SoDuSauVND,GhiChu");

            var tongPhieu = px.TongTien > 0 ? px.TongTien : px.ChiTiets.Sum(c => c.ThanhTien);
            if (px.ChiTiets.Any())
            {
                foreach (var c in px.ChiTiets)
                {
                    var code = string.IsNullOrWhiteSpace(c.ThietBi?.MaCode) ? $"TB{c.MaTB:D2}" : c.ThietBi!.MaCode!;
                    var dg = c.DonGia > 0 ? c.DonGia : (c.ThietBi?.DonGia ?? 0);
                    var tt = c.ThanhTien > 0 ? c.ThanhTien : c.SoLuong * dg;
                    sb.AppendLine(string.Join(",",
                        $"#PX{px.MaPX}",
                        "XuatKho",
                        px.NgayXuat.ToString("dd/MM/yyyy HH:mm"),
                        CsvEscape(px.NguoiXuat ?? "Thủ kho FPT"),
                        CsvEscape(px.NguoiNhanKTV),
                        CsvEscape(code),
                        CsvEscape(c.ThietBi?.TenTB ?? ""),
                        CsvEscape(c.SerialList ?? ""),
                        CsvEscape(c.ThietBi?.DonViTinh ?? "Cái"),
                        c.SoLuong.ToString(),
                        dg.ToString("0"),
                        tt.ToString("0"),
                        $"+{tongPhieu:0}",
                        px.SoDuTruoc.ToString("0"),
                        px.SoDuSau.ToString("0"),
                        CsvEscape(px.GhiChu ?? "")));
                }
            }
            else
            {
                var dg = px.ThietBi?.DonGia ?? 0;
                var tt = tongPhieu > 0 ? tongPhieu : px.SoLuong * dg;
                sb.AppendLine(string.Join(",",
                    $"#PX{px.MaPX}",
                    "XuatKho",
                    px.NgayXuat.ToString("dd/MM/yyyy HH:mm"),
                    CsvEscape(px.NguoiXuat ?? "Thủ kho FPT"),
                    CsvEscape(px.NguoiNhanKTV),
                    $"TB{(px.MaTB ?? 0):D2}",
                    CsvEscape(px.ThietBi?.TenTB ?? ""),
                    "",
                    CsvEscape(px.ThietBi?.DonViTinh ?? "Cái"),
                    px.SoLuong.ToString(),
                    dg.ToString("0"),
                    tt.ToString("0"),
                    $"+{tt:0}",
                    px.SoDuTruoc.ToString("0"),
                    px.SoDuSau.ToString("0"),
                    CsvEscape(px.GhiChu ?? "")));
            }

            MarkNotificationExported("XuatKho", id);
            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(bytes, "text/csv; charset=utf-8", $"HoaDon_XuatKho_PX{px.MaPX}.csv");
        }

        // Xuất Excel toàn bộ biến động tài khoản mới thông báo cho Thủ kho
        public IActionResult ExportThongBaoExcel()
        {
            if (!IsLoggedIn() || !IsThuKho()) return RedirectToAction("Index");

            var logs = _db.ThongBaoKhos
                .OrderByDescending(t => t.NgayTao)
                .ToList();

            var sb = new StringBuilder();
            sb.AppendLine("MaThongBao,NgayGio,LoaiGiaoDich,MaHoaDon,TieuDe,NoiDung,BienDongTaiKhoanVND,SoDuSauVND,TrangThaiXuatExcel");
            foreach (var l in logs)
            {
                var maHd = l.LoaiGiaoDich == "NhapKho" ? $"#PN{l.MaPhieu}" : $"#PX{l.MaPhieu}";
                var bienDong = l.SoTienBienDong >= 0 ? $"+{l.SoTienBienDong:0}" : l.SoTienBienDong.ToString("0");
                sb.AppendLine(string.Join(",",
                    $"#TBao{l.MaTBao}",
                    l.NgayTao.ToString("dd/MM/yyyy HH:mm"),
                    l.LoaiGiaoDich,
                    maHd,
                    CsvEscape(l.TieuDe),
                    CsvEscape(l.NoiDung),
                    bienDong,
                    l.SoDuSau.ToString("0"),
                    l.DaXuatExcel ? "Da xuat" : "Moi xuat"));
                l.DaXuatExcel = true;
            }
            _db.SaveChanges();

            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
            return File(bytes, "text/csv; charset=utf-8", $"BienDongTaiKhoanKhoFPT_{DateTime.Now:yyyyMMdd_HHmm}.csv");
        }

        // In hóa đơn Nhập kho chi tiết
        public IActionResult InPhieuNhap(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var pn = _db.PhieuNhaps
                .Include(p => p.ThietBi)
                .ThenInclude(t => t!.LoaiThietBi)
                .FirstOrDefault(p => p.MaPN == id);

            if (pn == null)
            {
                TempData["Error"] = "Không tìm thấy hóa đơn nhập kho cần in!";
                return RedirectToAction("LichSu");
            }

            if (pn.MaYC.HasValue)
            {
                ViewBag.YeuCau = _db.YeuCauXuats.FirstOrDefault(y => y.MaYC == pn.MaYC.Value);
            }

            return View(pn);
        }

        // In hóa đơn Xuất kho chi tiết cho từng thiết bị xuất (hỗ trợ nhiều dòng Combo)
        public IActionResult InPhieuXuat(int id)
        {
            if (!IsLoggedIn()) return RedirectToAction("Login", "Account");

            var px = _db.PhieuXuats
                .Include(p => p.ThietBi)
                .ThenInclude(t => t!.LoaiThietBi)
                .Include(p => p.ChiTiets)
                .ThenInclude(c => c.ThietBi)
                .ThenInclude(t => t!.LoaiThietBi)
                .FirstOrDefault(p => p.MaPX == id);

            if (px == null)
            {
                TempData["Error"] = "Không tìm thấy hóa đơn xuất kho cần in!";
                return RedirectToAction("LichSu");
            }

            if (px.MaYC.HasValue)
            {
                ViewBag.YeuCau = _db.YeuCauXuats.FirstOrDefault(y => y.MaYC == px.MaYC.Value);
            }

            ViewBag.NextMaHopDong = OrderCodeHelper.GetNextOrderCode(_db);
            return View(px);
        }

        private void MarkNotificationExported(string loaiGiaoDich, int maPhieu)
        {
            var items = _db.ThongBaoKhos
                .Where(t => !t.DaXuatExcel && t.LoaiGiaoDich == loaiGiaoDich && t.MaPhieu == maPhieu)
                .ToList();
            if (items.Any())
            {
                items.ForEach(t => t.DaXuatExcel = true);
                _db.SaveChanges();
            }
        }

        private (List<PhieuNhap> Nhaps, List<PhieuXuat> Xuats) QueryLichSu(string? keyword, DateTime? tuNgay, DateTime? denNgay)
        {
            var nhapQuery = _db.PhieuNhaps
                .Include(p => p.ThietBi)
                .AsQueryable();

            var xuatQuery = _db.PhieuXuats
                .Include(p => p.ThietBi)
                .Include(p => p.ChiTiets)
                .ThenInclude(c => c.ThietBi)
                .AsQueryable();

            if (tuNgay.HasValue)
            {
                var from = tuNgay.Value.Date;
                nhapQuery = nhapQuery.Where(p => p.NgayNhap >= from);
                xuatQuery = xuatQuery.Where(p => p.NgayXuat >= from);
            }

            if (denNgay.HasValue)
            {
                var toExclusive = denNgay.Value.Date.AddDays(1);
                nhapQuery = nhapQuery.Where(p => p.NgayNhap < toExclusive);
                xuatQuery = xuatQuery.Where(p => p.NgayXuat < toExclusive);
            }

            var nhaps = nhapQuery.OrderByDescending(p => p.NgayNhap).ToList();
            var xuats = xuatQuery.OrderByDescending(p => p.NgayXuat).ToList();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim();
                nhaps = nhaps.Where(p =>
                    (p.ThietBi?.TenTB.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    (p.GhiChu?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();

                xuats = xuats.Where(p =>
                    (p.ThietBi?.TenTB.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false) ||
                    p.ChiTiets.Any(c => (c.ThietBi?.TenTB.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false) ||
                                        (c.SerialList?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false)) ||
                    p.NguoiNhanKTV.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                    (p.GhiChu?.Contains(kw, StringComparison.OrdinalIgnoreCase) ?? false)).ToList();
            }

            return (nhaps, xuats);
        }

        private static string CsvEscape(string value)
            => $"\"{value.Replace("\"", "\"\"")}\"";
    }
}
