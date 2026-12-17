<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8"/>
  <xsl:template match="/DuLieu">
    <html lang="vi">
      <head><title>Chi tiết hóa đơn</title><meta name="viewport" content="width=device-width, initial-scale=1"/>
        <link rel="stylesheet" href="../css/library.css"/>
      </head>
      <body><main>
        <a class="btn btn-outline" href="Index">Về dữ liệu XML</a><h1>Chi tiết hóa đơn</h1>
        <div class="table-responsive"><table>
          <tr><th>Mã hóa đơn</th><th>Mã sách</th><th>Số lượng</th><th>Đơn giá</th><th>Thành tiền</th></tr>
          <xsl:for-each select="ChiTietHoaDon">
            <tr>
              <td><xsl:value-of select="MaHoaDon"/></td>
              <td><xsl:value-of select="MaSach"/></td>
              <td><xsl:value-of select="SoLuongMua"/></td>
              <td><xsl:value-of select="DonGia"/></td>
              <td><xsl:value-of select="ThanhTien"/></td>
            </tr>
          </xsl:for-each>
        </table></div>
        <xsl:if test="not(ChiTietHoaDon)">Chưa có dữ liệu.</xsl:if>
      </main></body>
    </html>
  </xsl:template>
</xsl:stylesheet>
