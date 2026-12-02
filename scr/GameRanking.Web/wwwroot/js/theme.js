(() => {
    const root = document.documentElement;
    const key = 'gameranking-theme';
    const preferred = window.matchMedia('(prefers-color-scheme: dark)');

    function savedTheme() {
        try {
            return localStorage.getItem(key);
        } catch {
            return null;
        }
    }

    function applyTheme(value) {
        const theme = value === 'light' || value === 'dark'
            ? value : preferred.matches ? 'dark' : 'light';
        root.dataset.bsTheme = theme;
        const button = document.querySelector('[data-theme-toggle]');
        if (button) {
            button.setAttribute('aria-pressed', String(theme === 'dark'));
            button.querySelector('[data-theme-state]').textContent = theme === 'dark' ? 'Bật' : 'Tắt';
        }
    }

    // Áp dụng trước khi tải CSS. Lựa chọn thủ công vẫn hoạt động khi lưu trữ bị chặn.
    let selection = savedTheme();
    applyTheme(selection);
    document.addEventListener('DOMContentLoaded', () => {
        applyTheme(selection);
        const button = document.querySelector('[data-theme-toggle]');
        button?.addEventListener('click', () => {
            selection = root.dataset.bsTheme === 'dark' ? 'light' : 'dark';
            applyTheme(selection);
            try {
                localStorage.setItem(key, selection);
            } catch {
                // Giữ theme đã chọn trên trang hiện tại.
            }
        });
    });
    window.addEventListener('storage', event => {
        if (event.key === key || event.key === null) {
            selection = savedTheme();
            applyTheme(selection);
        }
    });
    preferred.addEventListener('change', () => {
        if (selection !== 'light' && selection !== 'dark') {
            applyTheme(null);
        }
    });
})();
