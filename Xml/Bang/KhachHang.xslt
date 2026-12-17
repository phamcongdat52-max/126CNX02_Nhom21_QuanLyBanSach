<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8"/>
  <xsl:template match="/DuLieu">
    <html lang="vi">
      <head><title>Khách hàng</title><meta name="viewport" content="width=device-width, initial-scale=1"/>
        <link rel="stylesheet" href="../css/library.css"/>
      </head>
      <body><main>
        <a class="btn btn-outline" href="Index">Về dữ liệu XML</a><h1>Khách hàng</h1>
        <div class="table-responsive"><table>
          <tr><th>Mã khách hàng</th><th>Họ tên</th><th>Điện thoại</th><th>Email</th><th>Địa chỉ</th></tr>
          <xsl:for-each select="KhachHang">
            <tr>
              <td><xsl:value-of select="MaKhachHang"/></td>
              <td><xsl:value-of select="HoTen"/></td>
              <td><xsl:value-of select="SoDienThoai"/></td>
              <td><xsl:value-of select="Email"/></td>
              <td><xsl:value-of select="DiaChi"/></td>
            </tr>
          </xsl:for-each>
        </table></div>
        <xsl:if test="not(KhachHang)">Chưa có dữ liệu.</xsl:if>
      </main></body>
    </html>
  </xsl:template>
</xsl:stylesheet>
