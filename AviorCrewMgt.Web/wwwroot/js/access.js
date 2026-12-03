const directoryFilter = document.querySelector('#directory-filter');
directoryFilter.addEventListener('input', () => {
    const query = directoryFilter.value.trim().toLowerCase();
    for (const link of document.querySelectorAll('.directory-results a')) {
        link.hidden = !link.textContent.toLowerCase().includes(query);
        link.style.display = link.hidden ? 'none' : '';
    }
});
const mode = document.querySelector('#scope-mode');
function updateScope() {
    const options = document.querySelector('#principal-options');
    options.hidden = options.disabled = mode.value === 'inherit';
}
if (mode) {
    mode.addEventListener('change', updateScope);
    updateScope();
}
for (const form of document.querySelectorAll('form[data-review]')) {
    form.addEventListener('submit', event => {
        const selected = [...form.querySelectorAll('option:checked,input[type=checkbox]:checked:not(:disabled)')]
            .map(input => input.labels?.[0]?.textContent.trim() || input.textContent.trim());
        if (!window.confirm([form.dataset.review, ...selected].join('\n'))) event.preventDefault();
    });
}
