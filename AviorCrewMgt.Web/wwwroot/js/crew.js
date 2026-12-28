const feedback = document.querySelector(".profile-feedback");
let feedbackTimer;
function announce(message) {
    clearTimeout(feedbackTimer);
    feedback.textContent = message;
    feedbackTimer = setTimeout(() => feedback.textContent = "", 3000);
}

const portrait = document.querySelector(".crew-photo img");
if (portrait) {
    const zoom = document.querySelector(".crew-photo button");
    const viewer = document.querySelector(".photo-viewer");
    const image = viewer.querySelector("img");
    function checkPortrait() {
        portrait.hidden = !portrait.naturalWidth;
        zoom.hidden = portrait.hidden || !viewer.showModal;
    }
    portrait.addEventListener("load", checkPortrait);
    portrait.addEventListener("error", checkPortrait);
    if (portrait.complete) checkPortrait();
    zoom.addEventListener("click", () => {
        image.src = portrait.src;
        viewer.showModal();
    });
    image.addEventListener("error", () => {
        viewer.close();
        announce("Photo unavailable.");
    });
    viewer.addEventListener("close", () => image.removeAttribute("src"));
}

if (navigator.clipboard?.writeText) {
    for (const button of document.querySelectorAll(".copy-id")) {
        button.hidden = false;
        button.addEventListener("click", async () => {
            try {
                await navigator.clipboard.writeText(button.previousElementSibling.textContent);
                announce("Identifier copied.");
            } catch {
                announce("Copy unavailable. Select the number to copy it manually.");
            }
        });
    }
}

function setupPersonal(signal) {
    const government = document.getElementById("government");
    if (!government) return;
    let hideCurrent;
    for (const button of government.querySelectorAll(".reveal-id")) {
        const output = button.previousElementSibling;
        const mask = output.textContent;
        const label = button.closest("div").querySelector("dt").textContent;
        button.hidden = false;
        button.addEventListener("click", async () => {
            if (button.hasAttribute("aria-busy")) return;
            const wasOpen = output.textContent !== mask;
            hideCurrent?.();
            if (wasOpen) return;

            const request = new AbortController();
            let timeout;
            hideCurrent = () => {
                request.abort();
                clearTimeout(timeout);
                output.textContent = mask;
                button.removeAttribute("aria-busy");
                button.textContent = "Show";
                button.setAttribute("aria-label", "Show " + label);
                hideCurrent = null;
            };

            button.setAttribute("aria-busy", "true");
            const data = new FormData(government);
            data.set("field", button.value);
            try {
                const response = await fetch(government.action, {
                    method: "POST", body: data, signal: request.signal, redirect: "error", cache: "no-store"
                });
                if (!response.ok) throw new Error();
                const value = await response.json();
                if (request.signal.aborted) return;
                output.textContent = value;
                button.removeAttribute("aria-busy");
                button.textContent = "Hide";
                button.setAttribute("aria-label", "Hide " + label);
                timeout = setTimeout(hideCurrent, 15000);
            } catch {
                if (request.signal.aborted) return;
                hideCurrent();
                announce("Unable to display this identifier.");
            }
        });
    }
    government.querySelector("details").addEventListener("toggle", event => {
        if (!event.target.open) hideCurrent?.();
    });
    document.addEventListener("visibilitychange", () => {
        if (document.hidden) hideCurrent?.();
    }, { signal });
    signal.addEventListener("abort", () => hideCurrent?.());
    window.addEventListener("pagehide", () => hideCurrent?.(), { signal });
}

const panel = document.querySelector("#profile-content");
const nav = document.querySelector(".profile-nav");
const picker = nav.querySelector("details");
const links = [...nav.querySelectorAll(".profile-tabs a")];
let lifetime;
let navigation;

function setupSection() {
    lifetime = new AbortController();
    const documents = panel.querySelector(".documents");
    const contracts = panel.querySelector(".contracts");
    const current = links[contracts ? 2 : documents ? 1 : 0];
    for (const link of links) link.removeAttribute("aria-current");
    current.setAttribute("aria-current", "page");
    picker.querySelector("summary").firstChild.textContent = current.textContent + " ";
    for (const link of picker.querySelectorAll("a")) link.hidden = link.href === current.href;
    if (documents) setupDocuments(documents, lifetime.signal);
    else if (contracts) setupPreview(contracts, lifetime.signal);
    else setupPersonal(lifetime.signal);
}

async function switchSection(url, push) {
    navigation?.abort();
    navigation = new AbortController();
    const { signal } = navigation;
    panel.setAttribute("aria-busy", "true");
    if (picker.open) {
        picker.open = false;
        picker.querySelector("summary").focus({ preventScroll: true });
    }
    try {
        const response = await fetch(url, {
            headers: { "X-Profile-Section": "1" }, cache: "no-store", redirect: "error", signal
        });
        if (!response.ok) throw new Error();
        const fragment = document.createElement("template");
        fragment.innerHTML = await response.text();
        if (signal.aborted) return;
        if (!fragment.content.firstElementChild?.matches(".documents, .contracts, #personal")) throw new Error();
        lifetime.abort();
        panel.replaceChildren(fragment.content);
        if (push && url !== location.href) history.pushState(null, "", url);
        setupSection();
    } catch {
        if (signal.aborted) return;
        lifetime.abort();
        panel.textContent = "Section unavailable. Refresh the page to try again.";
    } finally {
        if (!signal.aborted) panel.removeAttribute("aria-busy");
    }
}

nav.addEventListener("click", event => {
    const link = event.target.closest("a");
    if (!link || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
    event.preventDefault();
    switchSection(link.href, true);
});
window.addEventListener("popstate", () => switchSection(location.href, false));
setupSection();
