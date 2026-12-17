<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8"/>
  <xsl:template match="/DuLieu">
    <html lang="vi">
      <head><title>Tài khoản</title><meta name="viewport" content="width=device-width, initial-scale=1"/>
        <link rel="stylesheet" href="../css/library.css"/>
      </head>
      <body><main>
        <a class="btn btn-outline" href="Index">Về dữ liệu XML</a><h1>Tài khoản</h1>
        <div class="table-responsive"><table>
          <tr><th>Tài khoản</th><th>Quyền hạn</th><th>Mã nhân viên</th><th>Mã khách hàng</th></tr>
          <xsl:for-each select="TaiKhoan">
            <tr>
              <td><xsl:value-of select="TenTaiKhoan"/></td>
              <td><xsl:value-of select="QuyenHan"/></td>
              <td><xsl:value-of select="MaNhanVien"/></td><td><xsl:value-of select="MaKhachHang"/></td>
            </tr>
          </xsl:for-each>
        </table></div>
        <xsl:if test="not(TaiKhoan)">Chưa có dữ liệu.</xsl:if>
      </main></body>
    </html>
  </xsl:template>
</xsl:stylesheet>
