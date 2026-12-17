const allBooks = document.getElementById("all-books");
const books = Array.from(document.querySelectorAll('input[name="chon"]:enabled'));
const checkout = document.getElementById("checkout");

function refreshTotal() {
    const selected = books.filter(book => book.checked);
    let count = 0;
    let total = 0;
    for (const book of selected) {
        count += Number(book.dataset.count);
        total += Number(book.dataset.price) * Number(book.dataset.count);
    }
    allBooks.disabled = books.length === 0;
    allBooks.checked = selected.length > 0 && selected.length === books.length;
    allBooks.indeterminate = selected.length > 0 && selected.length < books.length;
    checkout.querySelector("button").disabled = selected.length === 0;
    document.getElementById("picked-total").textContent =
        count + " cuốn đã chọn · " + total.toLocaleString("vi-VN") + " đ";
}
allBooks.addEventListener("change", () => {
    for (const book of books) book.checked = allBooks.checked;
    refreshTotal();
});
for (const book of books) book.addEventListener("change", refreshTotal);
window.addEventListener("pageshow", refreshTotal);
refreshTotal();
