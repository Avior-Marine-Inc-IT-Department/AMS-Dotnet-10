const shell = document.querySelector(".app-shell");
const menuToggle = document.getElementById("menu-toggle");
const railToggle = document.getElementById("rail-toggle");
const sidebarPanel = document.getElementById("sidebar-panel");
const accessGroup = sidebarPanel.querySelector(".nav-group");
const mobileLayout = window.matchMedia("(max-width: 767px)");
const preference = "avior.sidebar.compact";
let compact = window.matchMedia("(max-width: 1023px)").matches;
try {
    const saved = localStorage.getItem(preference);
    if (saved !== null) compact = saved === "true";
} catch { /* Keep the session preference if storage is unavailable. */ }

function setMenuOpen(open) {
    menuToggle.setAttribute("aria-expanded", String(open));
    sidebarPanel.hidden = !open;
}

function syncSidebar() {
    const mobile = mobileLayout.matches;
    const rail = compact && !mobile;
    shell.classList.toggle("is-compact", rail);
    menuToggle.hidden = !mobile;
    railToggle.hidden = mobile;
    railToggle.setAttribute("aria-expanded", String(!rail));
    railToggle.title = rail ? "Expand sidebar" : "Collapse sidebar";
    railToggle.setAttribute("aria-label", railToggle.title);
    setMenuOpen(!mobile);
    if (accessGroup) {
        accessGroup.open = !rail && accessGroup.querySelector("summary").dataset.active === "true";
    }
}

railToggle.addEventListener("click", () => {
    shell.classList.add("animate-rail");
    compact = !compact;
    try { localStorage.setItem(preference, String(compact)); } catch { /* Storage is optional. */ }
    syncSidebar();
});
menuToggle.addEventListener("click", () => setMenuOpen(sidebarPanel.hidden));

function closeFlyout(event) {
    if (compact && !mobileLayout.matches && accessGroup?.open && !accessGroup.contains(event.target)) {
        accessGroup.open = false;
    }
}
document.addEventListener("click", closeFlyout);
document.addEventListener("focusin", closeFlyout);
document.addEventListener("keydown", event => {
    if (event.key !== "Escape") return;
    if (mobileLayout.matches && !sidebarPanel.hidden) {
        setMenuOpen(false);
        menuToggle.focus();
    } else if (compact && accessGroup?.open) {
        accessGroup.open = false;
        accessGroup.querySelector("summary").focus();
    }
});
mobileLayout.addEventListener("change", syncSidebar);
syncSidebar();
