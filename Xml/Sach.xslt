<?xml version="1.0" encoding="UTF-8"?>
<xsl:stylesheet version="1.0" xmlns:xsl="http://www.w3.org/1999/XSL/Transform">
  <xsl:output method="html" encoding="UTF-8"/>
  <xsl:param name="basePath"/>

  <xsl:template match="/">
    <html lang="vi">
      <head>
        <meta charset="utf-8"/>
        <meta name="viewport" content="width=device-width, initial-scale=1"/>
        <title>Danh mục XML | Nhà Sách</title>
        <link rel="stylesheet" href="{$basePath}/css/library.css"/>
      </head>
      <body class="app-shell">
        <main class="site-width page-content">
          <header class="page-heading">
            <h1>Danh mục XML</h1>
            <a class="btn btn-outline" href="{$basePath}/XmlSach">Về trang đồng bộ</a>
          </header>
          <div class="table-responsive" tabindex="0" role="region" aria-label="Bảng danh mục XML">
            <table class="table">
              <thead>
                <tr>
                  <th scope="col">Mã sách</th>
                  <th scope="col">Tên sách</th>
                  <th scope="col">Tác giả</th>
                  <th scope="col">Thể loại</th>
                  <th scope="col">Giá bán (đ)</th>
                </tr>
              </thead>
              <tbody>
                <xsl:for-each select="DanhMucSach/Sach">
                  <tr>
                    <td><xsl:value-of select="@MaSach"/></td>
                    <td><xsl:value-of select="TenSach"/></td>
                    <td><xsl:value-of select="TacGia"/></td>
                    <td><xsl:value-of select="TheLoai"/></td>
                    <td><xsl:value-of select="GiaBan"/></td>
                  </tr>
                </xsl:for-each>
              </tbody>
            </table>
          </div>
        </main>
      </body>
    </html>
  </xsl:template>
</xsl:stylesheet>
