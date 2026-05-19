const sideBar = document.getElementById("sideBar");
const sidebarToggle = document.getElementById("sidebarToggle");

if (sideBar && sidebarToggle) {
    sidebarToggle.addEventListener("click", function () {
        sideBar.classList.toggle("open");

        if (sideBar.classList.contains("open")) {
            sidebarToggle.innerHTML = "✕";
        } else {
            sidebarToggle.innerHTML = "☰";
        }
    });
}