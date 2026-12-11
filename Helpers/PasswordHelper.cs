using Microsoft.AspNetCore.Identity;
using QuanLyKhoFPT.Models;

namespace QuanLyKhoFPT.Helpers
{
    public static class PasswordHelper
    {
        private static readonly PasswordHasher<NguoiDung> Hasher = new();

        public static string Hash(NguoiDung user, string plainPassword)
            => Hasher.HashPassword(user, plainPassword);

        public static bool Verify(NguoiDung user, string plainPassword)
        {
            if (string.IsNullOrEmpty(user.MatKhau)) return false;

            // Hỗ trợ kiểm tra cả mật khẩu đã hash và dữ liệu cũ (nếu có)
            try
            {
                var result = Hasher.VerifyHashedPassword(user, user.MatKhau, plainPassword);
                return result == PasswordVerificationResult.Success
                    || result == PasswordVerificationResult.SuccessRehashNeeded;
            }
            catch (FormatException)
            {
                return user.MatKhau == plainPassword;
            }
        }
    }
}
