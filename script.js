// Rodas em Chamas — site reformulado
// JS mínimo: revelação ao rolar + tamanho real do ZIP. Sem dependências.

// Revelação de elementos ao rolar (respeita prefers-reduced-motion)
if ("IntersectionObserver" in window && !window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
    document.documentElement.classList.add("has-reveal");
    const observer = new IntersectionObserver((entries) => {
        entries.forEach(entry => {
            if (entry.isIntersecting) {
                entry.target.classList.add("visible");
                observer.unobserve(entry.target);
            }
        });
    }, { threshold: 0.12, rootMargin: "0px 0px -40px 0px" });

    document.querySelectorAll(".reveal").forEach(el => observer.observe(el));
}

// Tamanho real do ZIP no botão de download (evita número defasado no HTML)
(function () {
    const btn = document.getElementById("btnDownload");
    if (!btn || !btn.href) return;
    fetch(btn.href, { method: "HEAD" })
        .then(res => {
            const len = res.headers.get("content-length");
            if (!len) return;
            const mb = (parseInt(len, 10) / (1024 * 1024)).toFixed(0);
            btn.textContent = "Baixar ZIP (" + mb + " MB)";
        })
        .catch(() => { /* mantém o texto do HTML */ });
})();
