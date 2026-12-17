(function () {
    const tbody = document.getElementById('rows');
    const form = document.getElementById('previewForm');

    // Đánh lại chỉ số Words[i] để model binding nhận đúng danh sách
    function renumber() {
        [...tbody.rows].forEach((tr, i) => {
            tr.querySelector('.row-no').textContent = i + 1;
            tr.querySelectorAll('[name^="Words["]').forEach(el =>
                el.name = el.name.replace(/^Words\[\d+\]/, `Words[${i}]`));
            tr.classList.toggle('excluded', !tr.querySelector('.row-check').checked);
        });
        const sel = tbody.querySelectorAll('.row-check:checked').length;
        document.getElementById('countSel').textContent = sel;
        document.getElementById('countAll').textContent = tbody.rows.length;
    }

    document.getElementById('btnAddRow').addEventListener('click', () => {
        const tr = document.getElementById('rowTpl').content.firstElementChild.cloneNode(true);
        tbody.appendChild(tr);
        renumber();
        tr.querySelector('[name$=".Word"]').focus();
    });

    tbody.addEventListener('click', e => {
        const del = e.target.closest('.btn-del');
        if (del) { del.closest('tr').remove(); renumber(); }
    });
    tbody.addEventListener('change', e => { if (e.target.classList.contains('row-check')) renumber(); });
    document.getElementById('checkAll').addEventListener('change', e => {
        tbody.querySelectorAll('.row-check').forEach(c => c.checked = e.target.checked);
        renumber();
    });
    form.addEventListener('submit', () => {
        renumber();
        const btn = document.getElementById('btnConfirm');
        const invalid = window.jQuery && jQuery(form).valid && !jQuery(form).valid();
        if (btn && !invalid) {   // chặn bấm 2 lần trong lúc AI đang viết
            setTimeout(() => { btn.disabled = true; }, 0);
            btn.innerHTML = '<span class="spinner-border spinner-border-sm me-2"></span>' + btn.dataset.busy;
        }
    });

    renumber();
})();
