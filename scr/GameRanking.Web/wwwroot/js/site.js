const currentPath = location.pathname.replace(/\/$/, '').toLowerCase();
for (const link of document.querySelectorAll('.app-header a')) {
    const linkPath = new URL(link.href).pathname.replace(/\/$/, '').toLowerCase();
    if (linkPath === currentPath && link.origin === location.origin) {
        link.setAttribute('aria-current', 'page');
    }
}
