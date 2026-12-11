using System.Text.RegularExpressions;
using QuanLyKhoFPT.Data;

namespace QuanLyKhoFPT.Helpers
{
    public static class OrderCodeHelper
    {
        private static readonly Regex OrderCodeRegex = new(
            @"^((?:HĐ|HD|ĐH|DH)[\p{L}\d\s\-_/]*?|[A-Z]{2,5}[\-_][A-Z0-9\-_]*?)(\d+)$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        public static string? ExtractLeadingOrderCode(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var firstPart = text.Split(" - ", 2, StringSplitOptions.TrimEntries)[0].Trim();
            if (firstPart.Length > 40) return null;
            return OrderCodeRegex.IsMatch(firstPart) ? firstPart : null;
        }

        public static string IncrementCode(string code)
        {
            var match = OrderCodeRegex.Match(code.Trim());
            if (!match.Success) return $"{code}-01";

            var prefix = match.Groups[1].Value;
            var digits = match.Groups[2].Value;
            if (long.TryParse(digits, out var num))
            {
                return prefix + (num + 1).ToString().PadLeft(digits.Length, '0');
            }
            return code;
        }

        public static string GetNextOrderCode(AppDbContext db)
        {
            var candidates = new List<string>();

            foreach (var maHd in db.KhachHangs.Select(k => k.MaHopDong).ToList())
            {
                if (!string.IsNullOrWhiteSpace(maHd)) candidates.Add(maHd.Trim());
            }

            foreach (var ycText in db.YeuCauXuats.Select(y => y.KhachHangHopDong).ToList())
            {
                var extracted = ExtractLeadingOrderCode(ycText);
                if (extracted != null) candidates.Add(extracted);
            }

            foreach (var pxNote in db.PhieuXuats.Where(p => p.GhiChu != null).Select(p => p.GhiChu!).ToList())
            {
                var extracted = ExtractLeadingOrderCode(pxNote);
                if (extracted != null) candidates.Add(extracted);
            }

            string? bestPrefix = null;
            long bestNum = -1;
            int bestWidth = 4;

            foreach (var code in candidates)
            {
                var match = OrderCodeRegex.Match(code);
                if (!match.Success) continue;

                if (long.TryParse(match.Groups[2].Value, out var num))
                {
                    if (num > bestNum)
                    {
                        bestNum = num;
                        bestPrefix = match.Groups[1].Value;
                        bestWidth = match.Groups[2].Value.Length;
                    }
                }
            }

            if (bestPrefix == null || bestNum < 0)
            {
                return $"HĐ HN-{DateTime.Now.Year}-0001";
            }

            return bestPrefix + (bestNum + 1).ToString().PadLeft(bestWidth, '0');
        }

        public static string? GetLastApprovedOrderCode(AppDbContext db)
        {
            var last = db.YeuCauXuats
                .Where(y => y.TrangThai == "DaXuat")
                .OrderByDescending(y => y.NgayXuLy ?? y.NgayYeuCau)
                .Select(y => y.KhachHangHopDong)
                .FirstOrDefault();

            return ExtractLeadingOrderCode(last);
        }
    }
}
