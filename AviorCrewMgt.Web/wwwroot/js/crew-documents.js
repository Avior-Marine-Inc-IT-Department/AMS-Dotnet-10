function setupDocuments(root, lifetime) {
    const category = root.querySelector("#doc-category");
    const status = root.querySelector("#doc-status");
    const search = root.querySelector("input");
    const audit = root.querySelector(".doc-audit");
    const activity = new Map();
    function showActivity() {
        const latest = activity.get(category.value);
        audit.hidden = !latest;
        audit.textContent = latest ? `Last activity by ${latest.actor} · ${latest.date}` : "";
    }
    const buttons = [...root.querySelectorAll("button[data-category]")];
    const rows = [...root.querySelectorAll("tbody tr")].map(row => ({
        row, text: [row.cells[0].querySelector("strong"), row.cells[0].querySelector("small"), row.cells[1]]
            .map(cell => cell.textContent.trim().toLowerCase()).join(" ")
    }));

    function filter() {
        const query = search.value.trim().toLowerCase();
        let count = 0;
        for (const { row, text } of rows) {
            const value = row.dataset.status;
            const group = ["VALID", "EXPIRED", "TO EXPIRE", "NO EXPIRY"].includes(value) ? value : "OTHER";
            row.hidden = category.value !== row.dataset.category
                || (status.value !== "" && status.value !== group) || !text.includes(query);
            if (!row.hidden) count++;
        }
        for (const button of buttons) {
            const selected = button.dataset.category === category.value;
            button.setAttribute("aria-pressed", String(selected));
            if (selected) root.querySelector(".doc-heading h2").textContent = button.firstChild.textContent.trim();
        }
        root.querySelector(".doc-heading span").textContent = count + (count === 1 ? " record" : " records");
        root.querySelector(".doc-empty").hidden = count !== 0;
        root.querySelector("table").hidden = count === 0;
        showActivity();
    }
    buttons.forEach(button => button.addEventListener("click", () => {
        category.value = button.dataset.category;
        filter();
    }));
    category.addEventListener("change", filter);
    status.addEventListener("change", filter);
    search.addEventListener("input", filter);
    root.querySelector("#doc-reset").addEventListener("click", () => {
        status.value = search.value = "";
        filter();
    });
    filter();

    if (rows.length) {
        fetch(root.closest(".crew").dataset.auditUrl, { signal: lifetime, cache: "no-store", redirect: "error" })
            .then(response => response.ok ? response.json() : [])
            .then(records => {
                for (const entry of records) activity.set(String(entry.categoryId), entry);
                showActivity();
            })
            .catch(() => { /* An unavailable audit should not prevent document access. */ });
    }

    setupPreview(root, lifetime);
}

function setupPreview(root, lifetime) {
    const dialog = root.querySelector("dialog");
    const content = dialog.querySelector(".doc-content");
    let request;
    let url;
    function clearPreview() {
        request?.abort();
        content.replaceChildren();
        if (url) URL.revokeObjectURL(url);
        url = null;
    }
    dialog.addEventListener("close", clearPreview);
    lifetime.addEventListener("abort", clearPreview);
    window.addEventListener("pagehide", () => {
        dialog.close();
        clearPreview();
    }, { signal: lifetime });

    for (const link of root.querySelectorAll(".doc-preview")) {
        link.addEventListener("click", async event => {
            if (event.ctrlKey || event.metaKey || event.shiftKey || !dialog.showModal) return;
            event.preventDefault();
            clearPreview();
            request = new AbortController();
            const { signal } = request;
            dialog.querySelector("h2").textContent = link.dataset.title;
            dialog.querySelector("a").href = link.nextElementSibling.href;
            content.textContent = "Loading preview…";
            dialog.showModal();
            try {
                const response = await fetch(link.href, { signal, cache: "no-store", redirect: "error" });
                if (response.status === 415) {
                    content.textContent = "Preview unavailable for this format. Use Download to open the file.";
                    return;
                }
                if (!response.ok) throw new Error();
                const blob = await response.blob();
                if (signal.aborted) return;
                const pdf = blob.type === "application/pdf";
                if (!pdf && !["image/png", "image/jpeg"].includes(blob.type)) throw new Error();
                if (pdf && navigator.pdfViewerEnabled === false) {
                    content.textContent = "This browser cannot preview PDFs. Use Download to open the file.";
                    return;
                }
                const media = document.createElement(pdf ? "iframe" : "img");
                media.title = media.alt = link.dataset.title;
                media.addEventListener("error", () => {
                    if (!signal.aborted) content.textContent = "Unable to display this file.";
                });
                url = URL.createObjectURL(blob);
                media.src = url;
                content.replaceChildren(media);
            } catch {
                if (!signal.aborted) content.textContent = "Preview unavailable. Refresh the page and try again.";
            }
        });
    }
}
