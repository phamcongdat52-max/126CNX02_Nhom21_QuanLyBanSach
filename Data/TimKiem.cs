using System.Globalization;
using System.Text;

namespace QuanLySachWeb.Data;

public static class TimKiem
{
    // Bỏ dấu tiếng Việt và chuyển về chữ thường để so sánh từ khóa.
    public static string ChuanHoa(string? chuoi)
    {
        if (string.IsNullOrWhiteSpace(chuoi))
            return "";

        string tachDau = chuoi.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        StringBuilder ketQua = new StringBuilder();
        foreach (char kyTu in tachDau)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(kyTu) != UnicodeCategory.NonSpacingMark)
            {
                if (kyTu == 'đ')
                    ketQua.Append('d');
                else
                    ketQua.Append(kyTu);
            }
        }
        return ketQua.ToString();
    }
}
