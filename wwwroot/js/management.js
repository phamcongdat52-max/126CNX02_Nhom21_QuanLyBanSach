// Chuẩn hóa từ khóa tìm kiếm, giữ nguyên nội dung hiển thị trên trang.
function chuanHoaTimKiem(chuoi) {
    return chuoi.trim().toLocaleLowerCase("vi")
        .normalize("NFD")
        .replace(/[\u0300-\u036f]/g, "")
        .replace(/đ/g, "d");
}

for (const table of document.querySelectorAll(".table-responsive > .table")) {
    if (table.closest(".invoice") || table.hasAttribute("data-no-filter")) continue;

    const rows = Array.from(table.tBodies[0].rows);
    const headers = Array.from(table.tHead.rows[0].cells, cell => cell.textContent.trim());
    for (const row of rows) {
        Array.from(row.cells).forEach((cell, i) => cell.dataset.label = headers[i]);
    }
    const stockIndex = headers.indexOf("Tồn kho");
    const tools = document.createElement("div");
    tools.className = "list-tools";
    const search = document.createElement("input");
    search.type = "search";
    search.placeholder = "Tìm trong danh sách";
    search.setAttribute("aria-label", search.placeholder);
    const label = document.createElement("label");
    label.className = "field";
    label.textContent = "Tìm kiếm";
    label.append(search);
    tools.append(label);
    const categories = document.createElement("select");
    const categoryIndex = headers.indexOf("Thể loại");
    if (categoryIndex >= 0) {
        categories.setAttribute("aria-label", "Thể loại");
        categories.add(new Option("Tất cả thể loại", ""));
        const names = new Set(rows.map(row => row.cells[categoryIndex].firstChild.textContent.trim()));
        for (const name of names) categories.add(new Option(name, name));
        categories.addEventListener("change", refresh);
        tools.append(categories);
    }

    const filter = document.createElement("select");
    if (stockIndex >= 0) {
        filter.setAttribute("aria-label", "Lọc tồn kho");
        filter.add(new Option("Tất cả sách", "all"));
        filter.add(new Option("Tồn từ 5 cuốn trở xuống", "low"));
        filter.add(new Option("Hết hàng", "out"));
        if (new URLSearchParams(location.search).get("sapHet") === "true") filter.value = "low";
        tools.append(filter);
    }
    const count = document.createElement("output");
    tools.append(count);
    table.parentElement.before(tools);

    function refresh() {
        let found = 0;
        const keyword = chuanHoaTimKiem(search.value);
        for (const row of rows) {
            const stock = Number(row.cells[stockIndex]?.textContent);
            const excluded = (filter.value === "low" && stock > 5) || (filter.value === "out" && stock !== 0);
            const wrongCategory = categories.value && row.cells[categoryIndex].firstChild.textContent.trim() !== categories.value;
            row.hidden = excluded || wrongCategory || !chuanHoaTimKiem(row.textContent).includes(keyword);
            if (!row.hidden) found++;
        }
        count.textContent = found + " kết quả";
    }

    search.addEventListener("input", refresh);
    filter.addEventListener("change", refresh);
    refresh();
}



// Đóng menu khi chọn nhóm khác, bấm ra ngoài hoặc nhấn Escape.
const bookMenus = document.querySelectorAll(".mast .book-menu");
document.addEventListener("click", event => {
    for (const menu of bookMenus) {
        if (!menu.contains(event.target)) menu.open = false;
    }
});
document.addEventListener("keydown", event => {
    if (event.key !== "Escape") return;
    for (const menu of bookMenus) {
        if (menu.open) {
            menu.open = false;
            menu.querySelector("summary").focus();
        }
    }
});

// Lọc và sắp xếp thẻ sách trong trang quản lý.
const inventory = document.querySelector("#inventory");
if (inventory) {
    const filters = document.querySelector("#bookFilters");
    const search = filters.querySelector("input");
    const category = filters.querySelector("#category");
    const stock = filters.querySelector("#stock");
    const sort = filters.querySelector("#sort");
    const cards = Array.from(inventory.children);
    if (new URLSearchParams(location.search).get("sapHet") === "true") stock.value = "low";

    function showBooks() {
        const query = chuanHoaTimKiem(search.value);
        let count = 0;
        for (const card of cards) {
            const quantity = Number(card.dataset.stock);
            card.hidden = !chuanHoaTimKiem(card.textContent).includes(query)
                || (category.value !== "" && card.dataset.category !== category.value)
                || (stock.value === "low" && quantity > 5)
                || (stock.value === "out" && quantity !== 0);
            if (!card.hidden) count++;
        }
        document.querySelector(".records output").textContent = count + " đầu sách";
        document.querySelector(".records .empty-state").hidden = count > 0;
    }

    function sortBooks() {
        cards.sort((a,b) => {
            if (sort.value === "name")
                return a.querySelector("h3").textContent.localeCompare(b.querySelector("h3").textContent, "vi");
            const difference = Number(a.dataset.price) - Number(b.dataset.price);
            return sort.value === "asc" ? difference : -difference;
        });
        inventory.append(...cards);
    }
    filters.addEventListener("input", showBooks);
    sort.addEventListener("change", sortBooks);
    sortBooks();
    showBooks();
}
