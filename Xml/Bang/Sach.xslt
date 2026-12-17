<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="utf-8"/>
  <xsl:template match="/DuLieu">
    <html lang="vi">
      <head><title>Sách</title><meta name="viewport" content="width=device-width, initial-scale=1"/>
        <link rel="stylesheet" href="../css/library.css"/>
      </head>
      <body><main>
        <a class="btn btn-outline" href="Index">Về dữ liệu XML</a><h1>Sách</h1>
        <div class="table-responsive"><table>
          <tr><th>Mã sách</th><th>Tên sách</th><th>Tác giả</th><th>Thể loại</th><th>Nhà xuất bản</th><th>Giá nhập</th><th>Giá bán</th><th>Tồn kho</th></tr>
          <xsl:for-each select="Sach">
            <tr>
              <td><xsl:value-of select="MaSach"/></td>
              <td><xsl:value-of select="TenSach"/></td>
              <td><xsl:value-of select="TacGia"/></td>
              <td><xsl:value-of select="TheLoai"/></td>
              <td><xsl:value-of select="NhaXuatBan"/></td>
              <td><xsl:value-of select="GiaNhap"/></td>
              <td><xsl:value-of select="GiaBan"/></td>
              <td><xsl:value-of select="SoLuongTon"/></td>
            </tr>
          </xsl:for-each>
        </table></div>
        <xsl:if test="not(Sach)">Chưa có dữ liệu.</xsl:if>
      </main></body>
    </html>
  </xsl:template>
</xsl:stylesheet>
