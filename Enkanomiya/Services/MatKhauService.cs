using System.Security.Cryptography;
namespace QuanLyNhaHangMVC.Services;
// PBKDF2 va salt ngau nhien: khong luu mat khau dang ro trong SQL Server.
public static class MatKhauService
{
    public static string TaoHash(string password)
    {
        var salt=RandomNumberGenerator.GetBytes(16);
        var hash=Rfc2898DeriveBytes.Pbkdf2(password,salt,210000,HashAlgorithmName.SHA256,32);
        return $"{Convert.ToBase64String(salt)}:{Convert.ToBase64String(hash)}";
    }
    public static bool KiemTra(string password,string stored)
    {
        try
        {
            var p=stored.Split(':');
            var salt=Convert.FromBase64String(p[0]);
            var expected=Convert.FromBase64String(p[1]);
            var actual=Rfc2898DeriveBytes.Pbkdf2(password,salt,210000,HashAlgorithmName.SHA256,32);
            return CryptographicOperations.FixedTimeEquals(actual,expected);
        } catch {return false;}
    }
}
