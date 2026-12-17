<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8"/>
  <xsl:template match="/DuLieu">
    <html lang="vi">
      <head><title>Nhân viên</title><meta name="viewport" content="width=device-width, initial-scale=1"/>
        <link rel="stylesheet" href="../css/library.css"/>
      </head>
      <body><main>
        <a class="btn btn-outline" href="Index">Về dữ liệu XML</a><h1>Nhân viên</h1>
        <div class="table-responsive"><table>
          <tr><th>Mã nhân viên</th><th>Họ tên</th><th>Vai trò</th><th>Địa chỉ</th><th>Điện thoại</th></tr>
          <xsl:for-each select="NhanVien">
            <tr>
              <td><xsl:value-of select="MaNhanVien"/></td>
              <td><xsl:value-of select="HoTen"/></td><td><xsl:value-of select="VaiTro"/></td>
              <td><xsl:value-of select="DiaChi"/></td>
              <td><xsl:value-of select="SoDienThoai"/></td>
            </tr>
          </xsl:for-each>
        </table></div>
        <xsl:if test="not(NhanVien)">Chưa có dữ liệu.</xsl:if>
      </main></body>
    </html>
  </xsl:template>
</xsl:stylesheet>
