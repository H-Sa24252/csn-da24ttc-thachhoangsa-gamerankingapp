const adminNavigation = document.getElementById('admin-navigation');
const adminMenuButton = document.querySelector('[aria-controls="admin-navigation"]');

adminNavigation.addEventListener('show.bs.offcanvas', () => {
    adminMenuButton.setAttribute('aria-expanded', 'true');
});
adminNavigation.addEventListener('hidden.bs.offcanvas', () => {
    adminMenuButton.setAttribute('aria-expanded', 'false');
});
