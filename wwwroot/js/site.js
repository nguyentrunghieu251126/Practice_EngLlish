// Xác nhận trước khi xoá: <form data-confirm="...">
// <form data-loading>: khoá nút + hiện vòng xoay khi đang xử lý (vd: AI viết đoạn văn)
document.addEventListener('submit', function (e) {
    const msg = e.target.getAttribute('data-confirm');
    if (msg && !confirm(msg)) { e.preventDefault(); return; }
    if (e.target.hasAttribute('data-loading')) {
        const b = e.target.querySelector('button:not([type=button])');
        if (b) { b.disabled = true; b.insertAdjacentHTML('afterbegin', '<span class="spinner-border spinner-border-sm me-1"></span>'); }
    }
});

// Đọc to tiếng Anh bằng giọng của trình duyệt
window.speak = function (text, rate) {
    if (!('speechSynthesis' in window) || !text) return;
    speechSynthesis.cancel();
    const u = new SpeechSynthesisUtterance(text);
    u.lang = 'en-US';
    u.rate = rate || 0.9;
    const v = speechSynthesis.getVoices().find(v => v.lang && v.lang.startsWith('en'));
    if (v) u.voice = v;
    speechSynthesis.speak(u);
};
