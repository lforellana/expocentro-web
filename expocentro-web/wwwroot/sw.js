// =================================================
// Expocentro · service worker
// =================================================
// Estrategia:
//  - Cáscara de la app (estilos, scripts, logos, página sin conexión):
//    se guarda al instalar y se sirve desde la caché (se actualiza en segundo plano).
//  - Páginas públicas (Espacios, Servicios, Cómo llegar, Cotización):
//    red primero; si no hay señal, la última copia guardada.
//  - Todo lo demás (solicitudes, tickets, calendario, administración, POST):
//    siempre a la red y no se guarda en el dispositivo. Si no hay señal se
//    muestra /offline.html en lugar del error del navegador.
// Al cambiar la cáscara, subir VERSION para que se descarte la caché anterior.

const VERSION = "v1";
const CACHE_CASCARA = "expocentro-cascara-" + VERSION;
const CACHE_PAGINAS = "expocentro-paginas"; // se borra al cerrar sesión (pwa.js)
const OFFLINE = "/offline.html";

const CASCARA = [
    OFFLINE,
    "/css/site.css",
    "/js/site.js",
    "/js/pwa.js",
    "/lib/bootstrap/dist/css/bootstrap.min.css",
    "/lib/bootstrap/dist/js/bootstrap.bundle.min.js",
    "/lib/jquery/dist/jquery.min.js",
    "/images/logo-expocentro.png",
    "/images/expocentro-simbolo.png",
    "/images/iconos/icono-192.png",
    "/favicon.ico"
];

const PUBLICAS = ["/espacios", "/servicios", "/como-llegar", "/solicitar-cotizacion"];
const ESTATICOS = /^\/(css|js|lib|images)\/|^\/favicon\.ico$/;

self.addEventListener("install", function (e) {
    e.waitUntil(
        caches.open(CACHE_CASCARA)
            .then(function (c) { return c.addAll(CASCARA); })
            .then(function () { return self.skipWaiting(); })
    );
});

self.addEventListener("activate", function (e) {
    e.waitUntil(
        caches.keys()
            .then(function (claves) {
                return Promise.all(claves
                    .filter(function (k) { return k.startsWith("expocentro-cascara-") && k !== CACHE_CASCARA; })
                    .map(function (k) { return caches.delete(k); }));
            })
            .then(function () { return self.clients.claim(); })
    );
});

self.addEventListener("fetch", function (e) {
    const req = e.request;
    if (req.method !== "GET") return;               // POST y demás: directo a la red

    const url = new URL(req.url);
    if (url.origin !== self.location.origin) return; // CDN (íconos, calendario): el navegador decide

    if (req.mode === "navigate") {
        e.respondWith(PUBLICAS.includes(url.pathname.toLowerCase()) ? paginaPublica(req) : paginaPrivada(req));
        return;
    }

    if (ESTATICOS.test(url.pathname)) {
        e.respondWith(recurso(req));
    }
    // Datos (p. ej. eventos del calendario, disponibilidad): sin respondWith → siempre a la red
});

// Pantallas con datos del usuario: nunca se guardan; sin señal → página sin conexión
async function paginaPrivada(req) {
    try {
        return await fetch(req);
    } catch {
        return (await caches.match(OFFLINE)) || Response.error();
    }
}

// Páginas públicas: red primero y copia de respaldo
async function paginaPublica(req) {
    const cache = await caches.open(CACHE_PAGINAS);
    try {
        const resp = await fetch(req);
        if (resp.ok) cache.put(req, resp.clone());
        return resp;
    } catch {
        return (await cache.match(req)) || (await caches.match(OFFLINE)) || Response.error();
    }
}

// Cáscara: caché primero y actualización en segundo plano.
// Las URLs llevan ?v=<hash> (asp-append-version); sin señal se acepta cualquier versión guardada.
async function recurso(req) {
    const cache = await caches.open(CACHE_CASCARA);
    const guardado = await cache.match(req);
    const red = fetch(req)
        .then(function (resp) {
            if (resp.ok) cache.put(req, resp.clone());
            return resp;
        })
        .catch(function () { return null; });

    if (guardado) return guardado;
    return (await red) || (await cache.match(req, { ignoreSearch: true })) || Response.error();
}
