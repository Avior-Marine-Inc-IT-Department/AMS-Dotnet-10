const form = document.querySelector("form");
const submit = form.querySelector(".submit");
const password = document.getElementById("Password");
const reveal = document.getElementById("reveal");

function showPassword(visible) {
    password.type = visible ? "text" : "password";
    reveal.textContent = visible ? "Hide" : "Show";
    reveal.setAttribute("aria-pressed", String(visible));
}

reveal.hidden = false;
reveal.addEventListener("click", () => showPassword(password.type === "password"));
form.addEventListener("submit", () => {
    showPassword(false);
    submit.disabled = true;
    submit.querySelector("span").textContent = "Signing in…";
});
window.addEventListener("pageshow", () => {
    showPassword(false);
    submit.disabled = false;
    submit.querySelector("span").textContent = "Sign in";
});
