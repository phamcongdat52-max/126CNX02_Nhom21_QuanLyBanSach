// Live Search: gửi từ khóa sang Controller, nhận JSON và hiện gợi ý ngay dưới ô tìm kiếm.
const liveSearch = document.querySelector("[data-live-search]");

if (liveSearch) {
    const input = liveSearch.querySelector("input");
    const form = input.closest("form");
    const panel = liveSearch.querySelector(".live-search-results");
    const status = panel.querySelector(".live-search-status");
    const list = panel.querySelector("ul");
    let timer;
    let currentRequest;

    function closeSuggestions() {
        clearTimeout(timer);
        if (currentRequest) currentRequest.abort();
        currentRequest = null;
        panel.hidden = true;
        list.replaceChildren();
        status.textContent = "";
    }

    // Chờ một chút sau khi gõ để không gọi máy chủ liên tục.
    function scheduleSearch() {
        closeSuggestions();
        if (input.value.trim() === "") return;
        timer = setTimeout(loadSuggestions, 200);
    }

    async function loadSuggestions() {
        const request = new AbortController();
        currentRequest = request;

        // Gửi cả các bộ lọc hiện tại để gợi ý khớp với kết quả tìm kiếm.
        const params = new URLSearchParams(new FormData(form));
        const url = liveSearch.dataset.url + "?" + params.toString();

        try {
            const response = await fetch(url, { signal: request.signal, cache: "no-store" });
            if (!response.ok) throw new Error("Không lấy được gợi ý");
            const books = await response.json();
            if (currentRequest !== request) return;

            list.replaceChildren();
            panel.hidden = false;
            status.textContent = books.length === 0
                ? "Không tìm thấy sách phù hợp."
                : "Gợi ý sách";

            for (const book of books) {
                const item = document.createElement("li");
                const link = document.createElement("a");
                link.href = book.url;

                const title = document.createElement("strong");
                title.textContent = book.tenSach;
                const description = document.createElement("span");
                description.textContent = book.maSach + " · " + book.tacGia;
                const price = document.createElement("span");
                price.className = "live-search-price";
                price.textContent = Number(book.giaBan).toLocaleString("vi-VN") + " đ";

                link.append(title, description, price);
                item.append(link);
                list.append(item);
            }
        } catch (error) {
            if (request.signal.aborted || currentRequest !== request) return;
            panel.hidden = false;
            status.textContent = "Không tải được gợi ý. Bạn vẫn có thể nhấn Tìm sách.";
        }
    }

    input.addEventListener("input", scheduleSearch);
    input.addEventListener("focus", scheduleSearch);

    // Giữ nút Tìm sách và phím Enter sử dụng như trước.
    form.addEventListener("submit", closeSuggestions);
    document.addEventListener("click", event => {
        if (!liveSearch.contains(event.target)) closeSuggestions();
    });
    liveSearch.addEventListener("focusout", event => {
        if (event.relatedTarget && !liveSearch.contains(event.relatedTarget)) closeSuggestions();
    });
    liveSearch.addEventListener("keydown", event => {
        if (event.key === "Escape") {
            event.preventDefault();
            input.focus();
            closeSuggestions();
        } else if (event.key === "ArrowDown" && event.target === input && !panel.hidden) {
            const first = list.querySelector("a");
            if (first) {
                event.preventDefault();
                first.focus();
            }
        }
    });
}
