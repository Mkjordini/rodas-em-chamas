// ============================================================================
// Rodas em Chamas — Site estático
// ============================================================================

// ============================================================================
// Revelação de elementos ao rolar (Intersection Observer)
// ============================================================================
if ("IntersectionObserver" in window && !window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
    document.documentElement.classList.add("has-reveal");
    const observer = new IntersectionObserver((entries) => {
    entries.forEach(entry => {
        if (entry.isIntersecting) {
            entry.target.classList.add("visible");
        }
    });
}, { threshold: 0.12 });

    document.querySelectorAll(".reveal").forEach(el => observer.observe(el));
}
