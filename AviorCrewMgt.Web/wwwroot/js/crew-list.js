const form = document.getElementById("crew-filter");
if (form) {
    const filters = document.getElementById("crew-filters");
    const toggle = form.querySelector(".filter-toggle");
    function setFiltersOpen(open) {
        toggle.setAttribute("aria-expanded", String(open));
        filters.hidden = !open;
    }
    toggle.hidden = false;
    setFiltersOpen(filters.dataset.active === "yes");
    toggle.addEventListener("click", () => setFiltersOpen(filters.hidden));
    form.querySelectorAll(".list-order select").forEach(select => {
        select.addEventListener("change", () => form.requestSubmit());
    });

}
