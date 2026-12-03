const menuToggle = document.getElementById("menu-toggle");
const sidebarPanel = document.getElementById("sidebar-panel");
const mobileLayout = window.matchMedia("(max-width: 767px)");

function setMenuOpen(open) {
    menuToggle.setAttribute("aria-expanded", String(open));
    sidebarPanel.hidden = !open;
}

function syncSidebar() {
    menuToggle.hidden = !mobileLayout.matches;
    setMenuOpen(!mobileLayout.matches);
}

menuToggle.addEventListener("click", () => setMenuOpen(sidebarPanel.hidden));
document.addEventListener("keydown", event => {
    if (event.key === "Escape" && mobileLayout.matches && !sidebarPanel.hidden) {
        setMenuOpen(false);
        menuToggle.focus();
    }
});
mobileLayout.addEventListener("change", syncSidebar);
syncSidebar();
