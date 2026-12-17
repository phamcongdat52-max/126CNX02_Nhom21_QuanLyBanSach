<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8"/>
  <xsl:template match="/DuLieu">
    <html lang="vi">
      <head><title>Phiếu nhập</title><meta name="viewport" content="width=device-width, initial-scale=1"/>
        <link rel="stylesheet" href="../css/library.css"/>
      </head>
      <body><main>
        <a class="btn btn-outline" href="Index">Về dữ liệu XML</a><h1>Phiếu nhập</h1>
        <div class="table-responsive"><table>
          <tr><th>Mã phiếu</th><th>Mã nhân viên</th><th>Mã sách</th><th>Số lượng</th><th>Giá nhập</th><th>Ngày nhập</th></tr>
          <xsl:for-each select="PhieuNhapSach">
            <tr>
              <td><xsl:value-of select="MaPhieuNhap"/></td>
              <td><xsl:value-of select="MaNhanVien"/></td>
              <td><xsl:value-of select="MaSach"/></td>
              <td><xsl:value-of select="SoLuongNhap"/></td>
              <td><xsl:value-of select="GiaNhap"/></td>
              <td><xsl:value-of select="NgayNhap"/></td>
            </tr>
          </xsl:for-each>
        </table></div>
        <xsl:if test="not(PhieuNhapSach)">Chưa có dữ liệu.</xsl:if>
      </main></body>
    </html>
  </xsl:template>
</xsl:stylesheet>
