<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8"/>
  <xsl:template match="/DuLieu">
    <html lang="vi">
      <head><title>Hóa đơn</title><meta name="viewport" content="width=device-width, initial-scale=1"/>
        <link rel="stylesheet" href="../css/library.css"/>
      </head>
      <body><main>
        <a class="btn btn-outline" href="Index">Về dữ liệu XML</a><h1>Hóa đơn</h1>
        <div class="table-responsive"><table>
          <tr><th>Mã hóa đơn</th><th>Mã khách hàng</th><th>Mã nhân viên</th><th>Ngày lập</th><th>Trạng thái</th></tr>
          <xsl:for-each select="HoaDonBanSach">
            <tr>
              <td><xsl:value-of select="MaHoaDon"/></td>
              <td><xsl:value-of select="MaKhachHang"/></td>
              <td><xsl:value-of select="MaNhanVien"/></td>
              <td><xsl:value-of select="NgayLap"/></td>
              <td><xsl:value-of select="TrangThai"/></td>
            </tr>
          </xsl:for-each>
        </table></div>
        <xsl:if test="not(HoaDonBanSach)">Chưa có dữ liệu.</xsl:if>
      </main></body>
    </html>
  </xsl:template>
</xsl:stylesheet>
