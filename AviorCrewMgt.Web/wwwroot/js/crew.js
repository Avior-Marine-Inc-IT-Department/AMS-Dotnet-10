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

const government = document.getElementById("government");
if (government) {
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
    });
    window.addEventListener("pagehide", () => hideCurrent?.());
}
