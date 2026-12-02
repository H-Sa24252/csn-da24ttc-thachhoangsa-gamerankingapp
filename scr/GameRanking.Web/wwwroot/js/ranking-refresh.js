const rankingRows = document.getElementById('ranking-rows');
const rankingStatus = document.getElementById('ranking-status');
const podium = document.getElementById('ranking-podium');

function updatePodium() {
    if (!podium) return;

    const levelTable = rankingRows.closest('.rankings-level') !== null;
    const rows = Array.from(rankingRows.rows).slice(0, 3);
    podium.querySelectorAll('.podium-slot').forEach((slot, index) => {
        const row = rows[index];
        // Lấy hạng đã render từ server, cùng dữ liệu với bảng ở mỗi lần cập nhật.
        slot.hidden = row?.querySelector('.rank-number')?.textContent !== '#' + (index + 1);
        if (slot.hidden) return;

        slot.querySelector('.podium-name').textContent = row.cells[1].textContent.trim();
        slot.querySelector('.podium-metric').textContent = levelTable
            ? 'Cấp ' + row.cells[2].textContent + ' · ' + row.cells[3].textContent + ' EXP'
            : row.cells[2].textContent + ' điểm';
    });
    podium.hidden = podium.querySelector('.podium-slot:not([hidden])') === null;
}

updatePodium();

async function refreshRanking() {
    try {
        if (!document.hidden) {
            // URL do Razor tạo chứa rows=true cùng q và top đang áp dụng.
            const response = await fetch(rankingRows.dataset.refreshUrl, { signal: AbortSignal.timeout(5000) });
            if (response.ok) {
                rankingRows.innerHTML = await response.text();
                updatePodium();
                setRankingStatus('Tự động cập nhật');
            } else {
                setRankingStatus('Tạm gián đoạn. Đang hiển thị dữ liệu lần trước.');
            }
        }
    } catch {
        // Giữ các dòng hiện tại và thử lại theo chu kỳ cũ.
        setRankingStatus('Tạm gián đoạn. Đang hiển thị dữ liệu lần trước.');
    } finally {
        window.setTimeout(refreshRanking, 5000);
    }
}

function setRankingStatus(message) {
    if (rankingStatus && rankingStatus.textContent !== message) {
        rankingStatus.textContent = message;
    }
}

window.setTimeout(refreshRanking, 5000);
