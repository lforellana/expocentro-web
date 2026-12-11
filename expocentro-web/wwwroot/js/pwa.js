// =================================================
// Expocentro · registro del service worker (PWA)
// =================================================

if ("serviceWorker" in navigator) {
    window.addEventListener("load", function () {
        navigator.serviceWorker.register("/sw.js").catch(function (e) {
            console.warn("No se pudo registrar el service worker", e);
        });
    });
}

// Al cerrar sesión se borran las páginas guardadas para uso sin conexión
// (llevan el nombre del usuario en el menú).
function borrarPaginasGuardadas() {
    if ("caches" in window) caches.delete("expocentro-paginas");
}

document.addEventListener("submit", function (e) {
    const accion = (e.target.getAttribute("action") || "").toLowerCase();
    if (accion.endsWith("/cuenta/salir")) borrarPaginasGuardadas();
});

if (location.pathname.toLowerCase().startsWith("/cuenta/sesioncerrada")) {
    borrarPaginasGuardadas();
}
