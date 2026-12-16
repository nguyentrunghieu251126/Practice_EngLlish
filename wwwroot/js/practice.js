/* Luyện tập trong trang chi tiết bài học: 1) Anh→Việt  2) Việt→Anh  3) Đọc đoạn văn */
(function () {
    const L = window.LESSON || { words: [] };
    const words = L.words || [];
    const $ = (sel, root = document) => root.querySelector(sel);
    const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
    const shuffle = a => { a = a.slice(); for (let i = a.length - 1; i > 0; i--) { const j = Math.floor(Math.random() * (i + 1)); [a[i], a[j]] = [a[j], a[i]]; } return a; };

    // nút loa ở danh sách từ
    document.addEventListener('click', e => {
        const b = e.target.closest('[data-speak]');
        if (b) { e.preventDefault(); speak(b.dataset.speak); }
    });
    const hide = $('#hideMeaning');
    if (hide) hide.addEventListener('change', () => document.querySelectorAll('.meaning').forEach(m => {
        m.style.filter = hide.checked ? 'blur(6px)' : '';
        m.onclick = hide.checked ? () => m.style.filter = '' : null;
    }));

    // mở đúng tab theo #hash (vd: sau khi lưu đoạn văn)
    const tabBtn = document.querySelector(`[data-hash="${location.hash.slice(1)}"]`);
    if (tabBtn) bootstrap.Tab.getOrCreateInstance(tabBtn).show();
    document.querySelectorAll('[data-hash]').forEach(b => b.addEventListener('shown.bs.tab', () => history.replaceState(null, '', '#' + b.dataset.hash)));

    // ================================================================ BÀI TRẮC NGHIỆM (1. Anh→Việt, 2. Việt→Anh)
    const token = () => (document.querySelector('input[name="__RequestVerificationToken"]') || {}).value || '';
    const fmtTime = s => { s = Math.max(0, Math.round(s)); return String(Math.floor(s / 60)).padStart(2, '0') + ':' + String(s % 60).padStart(2, '0'); };
    const store = {      // lưu bài đang làm dở trong trình duyệt để quay lại làm tiếp
        get(k) { try { return JSON.parse(localStorage.getItem(k)); } catch { return null; } },
        set(k, v) { try { localStorage.setItem(k, JSON.stringify(v)); } catch { } },
        del(k) { try { localStorage.removeItem(k); } catch { } }
    };

    function Exam(root, historyEl, mode) {
        const enVi = mode === 'en-vi';
        const KEY = `vocabup-exam-${L.id}-${mode}`;
        const byId = Object.fromEntries(words.map(w => [w.id, w]));
        let st = null, timer = null;

        // ---------- tạo đề
        function makeQuestion(w) {
            const correct = enVi ? w.meaning : w.word;
            const pool = [...new Set(words.filter(x => x.id !== w.id).map(x => enVi ? x.meaning : x.word))].filter(x => x !== correct);
            return { wordId: w.id, correct, options: shuffle([correct, ...shuffle(pool).slice(0, 3)]) };
        }

        function newExam(list) {
            st = { qs: shuffle(list).map(makeQuestion), ans: {}, cur: 0, elapsed: 0, startedAt: Date.now() };
            save(); renderExam();
        }

        function save() { if (st) store.set(KEY, { ...st, elapsed: elapsed() }); }
        function elapsed() { return st.elapsed + (Date.now() - st.startedAt) / 1000; }
        const answeredCount = () => Object.keys(st.ans).length;
        const nextUnanswered = from => {
            for (let k = 1; k <= st.qs.length; k++) { const i = (from + k) % st.qs.length; if (st.ans[i] === undefined) return i; }
            return -1;
        };

        // ---------- giao diện làm bài
        function renderExam() {
            clearInterval(timer);
            root.innerHTML = `
            <div class="row g-3">
              <div class="col-lg-8">
                <div class="card-soft p-4 h-100" id="qCard"></div>
              </div>
              <div class="col-lg-4">
                <div class="card-soft p-3">
                  <div class="d-flex justify-content-between align-items-center mb-2">
                    <div class="fw-bold">Bài làm</div>
                    <div class="small text-muted"><i class="bi bi-stopwatch"></i> <span id="clock">00:00</span></div>
                  </div>
                  <div class="small mb-2">Đã làm <b id="doneCount">0</b>/${st.qs.length} câu</div>
                  <div class="progress quiz-progress mb-3"><div class="progress-bar" id="doneBar"></div></div>
                  <div class="q-grid" id="qGrid"></div>
                  <div class="d-flex gap-3 small text-muted my-2">
                    <span><span class="q-dot done"></span> Đã làm</span><span><span class="q-dot"></span> Chưa làm</span>
                  </div>
                  <button class="btn btn-outline-primary w-100 mb-2" id="btnNextEmpty"><i class="bi bi-skip-forward"></i> Câu chưa làm tiếp theo</button>
                  <button class="btn btn-primary w-100" id="btnSubmit"><i class="bi bi-send-check"></i> Nộp bài</button>
                  <button class="btn btn-link btn-sm w-100 text-muted mt-1" id="btnRestart">Làm lại từ đầu</button>
                </div>
              </div>
            </div>`;
            $('#qGrid', root).innerHTML = st.qs.map((q, i) => `<button class="q-num" data-i="${i}">${i + 1}</button>`).join('');
            $('#qGrid', root).addEventListener('click', e => { const b = e.target.closest('.q-num'); if (b) go(+b.dataset.i); });
            $('#btnNextEmpty', root).addEventListener('click', () => { const i = nextUnanswered(st.cur); if (i >= 0) go(i); });
            $('#btnSubmit', root).addEventListener('click', trySubmit);
            $('#btnRestart', root).addEventListener('click', () => { if (confirm('Bỏ bài đang làm và làm lại từ đầu?')) newExam(words); });
            const tick = () => { const c = $('#clock', root); if (c) c.textContent = fmtTime(elapsed()); };
            tick(); timer = setInterval(() => { tick(); }, 1000);
            renderQuestion();
        }

        function renderQuestion() {
            const i = st.cur, q = st.qs[i], w = byId[q.wordId] || {};
            const picked = st.ans[i];
            $('#qCard', root).innerHTML = `
                <div class="d-flex justify-content-between small text-muted mb-3">
                    <span>Câu <b class="text-dark">${i + 1}</b>/${st.qs.length}</span>
                    <span>${picked === undefined ? '<span class="text-warning"><i class="bi bi-circle"></i> Chưa làm</span>' : '<span class="text-success"><i class="bi bi-check-circle"></i> Đã chọn</span>'}</span>
                </div>
                <div class="text-center small text-muted">${enVi ? 'Chọn nghĩa tiếng Việt đúng' : 'Chọn từ tiếng Anh đúng'}</div>
                <div class="quiz-prompt">${esc(enVi ? w.word : w.meaning)}
                    ${enVi ? `<button class="btn btn-link p-0 fs-4" data-speak="${esc(w.word)}"><i class="bi bi-volume-up"></i></button>` : ''}</div>
                <div class="quiz-sub">${w.pos ? '(' + esc(w.pos) + ')' : ''}${!enVi && w.topic ? ' · ' + esc(w.topic) : ''}&nbsp;</div>
                <div>${q.options.map((o, k) => `<button class="quiz-option ${picked === o ? 'selected' : ''}" data-v="${esc(o)}"><span class="key">${'ABCD'[k]}</span>${esc(o)}</button>`).join('')}</div>
                <div class="d-flex justify-content-between mt-3">
                    <button class="btn btn-light" id="prev" ${i === 0 ? 'disabled' : ''}><i class="bi bi-chevron-left"></i> Câu trước</button>
                    ${picked !== undefined ? '<button class="btn btn-link btn-sm text-muted" id="clearAns">Bỏ chọn</button>' : ''}
                    <button class="btn btn-light" id="next" ${i === st.qs.length - 1 ? 'disabled' : ''}>Câu sau <i class="bi bi-chevron-right"></i></button>
                </div>
                <div class="small text-muted text-center mt-3 d-none d-md-block">Phím tắt: 1–4 hoặc A–D để chọn · ← → để chuyển câu</div>`;
            $('#qCard', root).querySelectorAll('.quiz-option').forEach(b => b.addEventListener('click', () => pick(b.dataset.v)));
            $('#prev', root).addEventListener('click', () => go(i - 1));
            $('#next', root).addEventListener('click', () => go(i + 1));
            const cl = $('#clearAns', root);
            if (cl) cl.addEventListener('click', () => { delete st.ans[i]; save(); renderQuestion(); });
            updateGrid();
        }

        function updateGrid() {
            root.querySelectorAll('.q-num').forEach(b => {
                const i = +b.dataset.i;
                b.classList.toggle('done', st.ans[i] !== undefined);
                b.classList.toggle('current', i === st.cur);
            });
            const n = answeredCount();
            $('#doneCount', root).textContent = n;
            $('#doneBar', root).style.width = (n / st.qs.length * 100) + '%';
        }

        function go(i) { if (i < 0 || i >= st.qs.length) return; st.cur = i; save(); renderQuestion(); }

        function pick(v) {
            st.ans[st.cur] = v; save();
            renderQuestion();
            // tự chuyển sang câu chưa làm kế tiếp
            const nx = nextUnanswered(st.cur);
            if (nx >= 0) setTimeout(() => { if (st && st.ans[st.cur] === v) go(nx); }, 350);
        }

        // ---------- nộp bài
        function trySubmit() {
            const left = st.qs.length - answeredCount();
            if (left === 0) return submit();
            const m = document.getElementById('unansweredModal');
            m.querySelector('.um-count').textContent = left;
            const modal = bootstrap.Modal.getOrCreateInstance(m);
            m.querySelector('.um-continue').onclick = () => { modal.hide(); go(st.ans[0] === undefined ? 0 : nextUnanswered(0)); };
            m.querySelector('.um-submit').onclick = () => { modal.hide(); submit(); };
            modal.show();
        }

        async function submit() {
            const btn = $('#btnSubmit', root);
            btn.disabled = true; btn.innerHTML = '<span class="spinner-border spinner-border-sm"></span> Đang chấm...';
            const payload = {
                lessonId: L.id, mode, durationSeconds: Math.round(elapsed()),
                answers: st.qs.map((q, i) => ({ wordId: q.wordId, selected: st.ans[i] ?? null }))
            };
            let result, saved = true;
            try {
                const res = await fetch(L.urls.submit, {
                    method: 'POST',
                    headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': token() },
                    body: JSON.stringify(payload)
                });
                if (!res.ok) throw new Error('HTTP ' + res.status);
                result = await res.json();
            } catch (err) {
                // mất mạng: vẫn chấm điểm tại chỗ, chỉ là không lưu được lịch sử
                saved = false;
                const answers = st.qs.map((q, i) => {
                    const w = byId[q.wordId];
                    return { question: enVi ? w.word : w.meaning, correctAnswer: q.correct, selected: st.ans[i] ?? null, isCorrect: st.ans[i] === q.correct };
                });
                const correct = answers.filter(a => a.isCorrect).length;
                result = { total: answers.length, answered: answeredCount(), correct, score: Math.floor(correct * 100 / answers.length), duration: payload.durationSeconds, answers };
            }
            const wrongIds = st.qs.filter((q, i) => !result.answers[i] || !result.answers[i].isCorrect).map(q => q.wordId);
            clearInterval(timer);
            store.del(KEY);
            st = null;
            renderResult(result, wrongIds, saved);
            loadHistory();
        }

        // ---------- kết quả
        function renderResult(r, wrongIds, saved) {
            const color = r.score >= 80 ? 'text-success' : r.score >= 50 ? 'text-warning' : 'text-danger';
            const blank = r.total - r.answered, wrong = r.answered - r.correct;
            root.innerHTML = `
            <div class="card-soft p-4">
                ${saved ? '' : '<div class="alert alert-warning py-2 small">Không kết nối được máy chủ nên lần làm bài này chưa được lưu vào lịch sử.</div>'}
                <div class="row align-items-center g-3 mb-3">
                    <div class="col-md-4 text-center">
                        <div class="display-4 fw-bold ${color}">${r.score}%</div>
                        <div class="text-muted">Đúng ${r.correct}/${r.total} câu</div>
                    </div>
                    <div class="col-md-8">
                        <div class="row g-2 text-center">
                            <div class="col-3"><div class="stat-box"><div class="fs-4 fw-bold text-success">${r.correct}</div><div class="small text-muted">Đúng</div></div></div>
                            <div class="col-3"><div class="stat-box"><div class="fs-4 fw-bold text-danger">${wrong}</div><div class="small text-muted">Sai</div></div></div>
                            <div class="col-3"><div class="stat-box"><div class="fs-4 fw-bold text-secondary">${blank}</div><div class="small text-muted">Bỏ trống</div></div></div>
                            <div class="col-3"><div class="stat-box"><div class="fs-4 fw-bold">${fmtTime(r.duration)}</div><div class="small text-muted">Thời gian</div></div></div>
                        </div>
                    </div>
                </div>
                <div class="d-flex flex-wrap gap-2 justify-content-center mb-4">
                    ${wrongIds.length ? `<button class="btn btn-primary" id="retryWrong"><i class="bi bi-arrow-repeat"></i> Làm lại ${wrongIds.length} câu sai / bỏ trống</button>` : ''}
                    <button class="btn btn-outline-primary" id="retryAll"><i class="bi bi-plus-circle"></i> Làm bài mới</button>
                </div>
                <h6 class="fw-bold">Xem lại bài làm</h6>
                ${answersTable(r.answers)}
            </div>`;
            const rw = $('#retryWrong', root);
            if (rw) rw.addEventListener('click', () => newExam(wrongIds.map(id => byId[id]).filter(Boolean)));
            $('#retryAll', root).addEventListener('click', () => newExam(words));
            root.scrollIntoView({ behavior: 'smooth', block: 'start' });
        }

        // ---------- lịch sử
        async function loadHistory() {
            if (!historyEl) return;
            historyEl.innerHTML = '<div class="text-muted small">Đang tải lịch sử...</div>';
            try {
                const res = await fetch(`${L.urls.history}?lessonId=${L.id}&mode=${mode}`);
                const list = await res.json();
                renderHistory(list);
            } catch { historyEl.innerHTML = '<div class="text-muted small">Không tải được lịch sử làm bài.</div>'; }
        }

        function renderHistory(list) {
            if (!list.length) {
                historyEl.innerHTML = `<div class="card-soft p-3"><h6 class="fw-bold mb-1"><i class="bi bi-clock-history me-1"></i>Lịch sử làm bài</h6><div class="text-muted small">Chưa có lần làm bài nào.</div></div>`;
                return;
            }
            const best = Math.max(...list.map(a => a.score));
            const avg = Math.round(list.reduce((t, a) => t + a.score, 0) / list.length);
            historyEl.innerHTML = `
            <div class="card-soft p-3">
                <div class="d-flex flex-wrap justify-content-between align-items-center gap-2 mb-2">
                    <h6 class="fw-bold mb-0"><i class="bi bi-clock-history me-1"></i>Lịch sử làm bài</h6>
                    <div class="small text-muted">${list.length} lần · cao nhất <b class="text-success">${best}%</b> · trung bình <b>${avg}%</b>
                        <button class="btn btn-link btn-sm text-danger p-0 ms-2" id="clearHist">Xoá lịch sử</button></div>
                </div>
                <div class="table-responsive">
                <table class="table table-sm align-middle mb-0 small">
                    <thead class="table-light"><tr><th>#</th><th>Thời điểm nộp</th><th>Điểm</th><th>Đúng</th><th>Bỏ trống</th><th>Thời gian</th><th></th></tr></thead>
                    <tbody>${list.map((a, k) => `<tr>
                        <td class="text-muted">${list.length - k}</td><td>${esc(a.submittedAt)}</td>
                        <td><span class="badge ${a.score >= 80 ? 'bg-success' : a.score >= 50 ? 'bg-warning text-dark' : 'bg-danger'}">${a.score}%</span></td>
                        <td>${a.correct}/${a.total}</td><td>${a.total - a.answered}</td><td>${fmtTime(a.duration)}</td>
                        <td class="text-end"><button class="btn btn-sm btn-light" data-attempt="${a.id}">Xem</button></td></tr>`).join('')}</tbody>
                </table></div>
            </div>`;
            historyEl.querySelectorAll('[data-attempt]').forEach(b => b.addEventListener('click', () => showAttempt(b.dataset.attempt)));
            $('#clearHist', historyEl).addEventListener('click', async () => {
                if (!confirm('Xoá toàn bộ lịch sử làm bài của phần này?')) return;
                const body = new URLSearchParams({ lessonId: L.id, mode });
                await fetch(L.urls.clear, { method: 'POST', headers: { 'RequestVerificationToken': token() }, body });
                loadHistory();
            });
        }

        async function showAttempt(id) {
            const m = document.getElementById('attemptModal');
            const body = m.querySelector('.modal-body');
            body.innerHTML = '<div class="text-center py-4"><span class="spinner-border"></span></div>';
            bootstrap.Modal.getOrCreateInstance(m).show();
            try {
                const a = await (await fetch(`${L.urls.attempt}/${id}`)).json();
                body.innerHTML = `<div class="mb-3">Nộp lúc <b>${esc(a.submittedAt)}</b> · Điểm <b>${a.score}%</b> · Đúng ${a.correct}/${a.total} · Thời gian ${fmtTime(a.duration)}</div>` + answersTable(a.answers);
            } catch { body.innerHTML = 'Không tải được chi tiết.'; }
        }

        function answersTable(answers) {
            return `<div class="table-responsive"><table class="table table-sm align-middle small mb-0">
                <thead class="table-light"><tr><th>#</th><th>Câu hỏi</th><th>Bạn chọn</th><th>Đáp án đúng</th></tr></thead>
                <tbody>${answers.map((a, i) => `<tr class="${a.isCorrect ? '' : 'table-danger-soft'}">
                    <td class="text-muted">${i + 1}</td><td class="fw-semibold">${esc(a.question)}</td>
                    <td>${a.selected == null ? '<span class="text-muted fst-italic">bỏ trống</span>' : `<span class="${a.isCorrect ? 'text-success' : 'text-danger'}"><i class="bi ${a.isCorrect ? 'bi-check-lg' : 'bi-x-lg'}"></i> ${esc(a.selected)}</span>`}</td>
                    <td>${esc(a.correctAnswer)}</td></tr>`).join('')}</tbody></table></div>`;
        }

        // phím tắt khi tab đang mở
        document.addEventListener('keydown', e => {
            if (!st || !root.offsetParent || /INPUT|TEXTAREA/.test(e.target.tagName) || document.querySelector('.modal.show')) return;
            const k = e.key.toUpperCase();
            const idx = '1234'.indexOf(k) >= 0 ? '1234'.indexOf(k) : 'ABCD'.indexOf(k);
            if (idx >= 0 && k.length === 1) {
                const b = root.querySelectorAll('.quiz-option')[idx];
                if (b) { e.preventDefault(); pick(b.dataset.v); }
            } else if (e.key === 'ArrowRight') go(st.cur + 1);
            else if (e.key === 'ArrowLeft') go(st.cur - 1);
        });

        // ---------- khởi động: làm tiếp bài dở nếu có
        if (words.length < 2) {
            root.innerHTML = '<div class="card-soft p-4 text-center text-muted">Cần ít nhất 2 từ vựng để làm bài trắc nghiệm.</div>';
        } else {
            const saved = store.get(KEY);
            if (saved && Array.isArray(saved.qs) && saved.qs.length && saved.qs.every(q => byId[q.wordId])) {
                st = { ...saved, startedAt: Date.now() };
                renderExam();
                $('#qCard', root).insertAdjacentHTML('afterbegin', '<div class="alert alert-info py-2 small"><i class="bi bi-arrow-counterclockwise"></i> Đang tiếp tục bài làm dở lần trước.</div>');
            } else newExam(words);
        }
        loadHistory();
        window.addEventListener('beforeunload', save);
    }

    const tabs = { 'en-vi': ['#quizEnVi', '#historyEnVi'], 'vi-en': ['#quizViEn', '#historyViEn'] };
    const exams = {};
    const openExam = mode => { if (!exams[mode] && $(tabs[mode][0])) exams[mode] = Exam($(tabs[mode][0]), $(tabs[mode][1]), mode) || true; };
    Object.keys(tabs).forEach(mode => {
        const b = document.querySelector(`[data-hash="${mode}"]`);
        if (b) b.addEventListener('shown.bs.tab', () => openExam(mode));
    });
    if (tabs[location.hash.slice(1)]) openExam(location.hash.slice(1));

    // ================================================================ 3. đọc đoạn văn
    const reEsc = s => s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
    function wordPattern(w) {
        const parts = w.trim().split(/\s+/);
        const last = parts.pop();
        let p;
        if (/[^aeiou]y$/i.test(last)) p = reEsc(last.slice(0, -1)) + '(?:y|ies|ied|ying)';
        else if (/e$/i.test(last)) p = reEsc(last.slice(0, -1)) + '(?:e|es|ed|ing)';
        else p = reEsc(last) + '(?:s|es|ed|ing)?';
        return [...parts.map(reEsc), p].join('\\s+');
    }

    // mỗi chủ đề 1 đoạn văn: tô màu từ vựng của cả bài
    const sortedWords = words.filter(w => w.word && w.word.trim()).sort((a, b) => b.word.length - a.word.length);
    const vocabRe = sortedWords.length
        ? new RegExp('\\b(?:' + sortedWords.map(w => '(' + wordPattern(w.word) + ')').join('|') + ')\\b', 'gi') : null;

    document.querySelectorAll('.reading-card').forEach(card => {
        const el = card.querySelector('.passage');
        if (!el) return;
        const raw = el.textContent.trim();
        const topic = (card.dataset.topic || '').toLowerCase();
        const topicWords = words.filter(w => (w.topic || '').trim().toLowerCase() === topic);
        const found = new Set();
        let html = esc(raw);
        if (vocabRe) html = html.replace(vocabRe, (m, ...groups) => {
            const i = groups.findIndex((g, k) => k < sortedWords.length && g !== undefined);
            const w = sortedWords[i];
            found.add(w.id);
            const t = esc(w.word) + (w.pos ? ' (' + esc(w.pos) + ')' : '');
            return '<mark class="vocab" tabindex="0" data-word="' + esc(w.word) + '" data-bs-toggle="popover" data-bs-trigger="focus" data-bs-placement="top"'
                 + ' data-bs-title="' + t + '" data-bs-content="' + esc(w.meaning) + '">' + m + '</mark>';
        });
        el.innerHTML = html.split(/\n\s*\n/).map(p => '<p>' + p.replace(/\n(?![^<]*>)/g, '<br>') + '</p>').join('');
        el.querySelectorAll('[data-bs-toggle="popover"]').forEach(m => new bootstrap.Popover(m));
        el.addEventListener('click', e => { const m = e.target.closest('mark.vocab'); if (m) speak(m.dataset.word); });
        el.dataset.raw = raw;

        const total = (raw.match(/[\p{L}\p{N}'-]+/gu) || []).length;
        const inTopic = topicWords.filter(w => found.has(w.id)).length;
        const missing = topicWords.filter(w => !found.has(w.id));
        const extra = words.filter(w => found.has(w.id) && (w.topic || '').trim().toLowerCase() !== topic);
        card.querySelector('.reading-count').innerHTML = `${total} từ · có ${inTopic}/${topicWords.length} từ vựng của chủ đề`
            + (extra.length ? ` · dùng thêm ${extra.length} từ chủ đề khác` : '')
            + (missing.length ? `<div class="mt-1">Chưa xuất hiện: ${missing.map(w => `<span class="badge bg-light text-dark border">${esc(w.word)}</span>`).join(' ')}</div>` : '');

        let reading = false;
        const rb = card.querySelector('.btn-read');
        if (rb) rb.addEventListener('click', () => {
            if (reading) { speechSynthesis.cancel(); reading = false; rb.innerHTML = '<i class="bi bi-play-fill"></i> Nghe'; return; }
            speak(raw, 0.85); reading = true; rb.innerHTML = '<i class="bi bi-stop-fill"></i> Dừng';
        });
        const mb = card.querySelector('.btn-marks');
        if (mb) mb.addEventListener('click', () => {
            el.classList.toggle('hide-marks');
            mb.innerHTML = el.classList.contains('hide-marks') ? '<i class="bi bi-highlighter"></i> Hiện tô màu' : '<i class="bi bi-highlighter"></i> Ẩn tô màu';
        });
    });

    // nhớ chủ đề đang xem để sau khi lưu / tạo đoạn văn vẫn ở đúng chủ đề
    const TOPIC_KEY = `vocabup-topic-${L.id}`;
    document.querySelectorAll('.topic-tabs [data-bs-toggle="pill"]').forEach(b =>
        b.addEventListener('shown.bs.tab', () => { try { sessionStorage.setItem(TOPIC_KEY, b.dataset.bsTarget); } catch { } }));
    try {
        const t = sessionStorage.getItem(TOPIC_KEY);
        const b = t && document.querySelector(`.topic-tabs [data-bs-target="${t}"]`);
        if (b) bootstrap.Tab.getOrCreateInstance(b).show();
    } catch { }

    // ================================================================ THÊM / SỬA TỪ VỰNG
    const wordModalEl = document.getElementById('wordModal');
    const wordForm = document.getElementById('wordForm');
    function openWordForm(data, tab) {
        if (!wordForm) return;
        const f = n => wordForm.querySelector(`[name="${n}"]`);
        f('Id').value = data.id || 0;
        f('Word').value = data.word || '';
        f('PartOfSpeech').value = data.pos || '';
        f('Topic').value = data.topic || '';
        f('Meaning').value = data.meaning || '';
        f('ExampleEn').value = data.en || '';
        f('ExampleVi').value = data.vi || '';
        f('ReturnTab').value = tab || 'words';
        wordModalEl.querySelector('.modal-title').textContent = data.id ? 'Sửa từ vựng' : 'Thêm từ mới';
        const del = document.getElementById('btnDeleteWord');
        del.classList.toggle('d-none', !data.id);
        del.onclick = () => {
            if (!confirm(`Xoá từ "${data.word}" khỏi bài học?`)) return;
            const df = document.getElementById('deleteWordForm');
            df.querySelector('[name=id]').value = data.id;
            df.querySelector('[name=returnTab]').value = tab || 'words';
            df.submit();
        };
        const modal = bootstrap.Modal.getOrCreateInstance(wordModalEl);
        modal.show();
        wordModalEl.addEventListener('shown.bs.modal', () => f(data.word ? 'Meaning' : 'Word').focus(), { once: true });
    }
    document.addEventListener('click', e => {
        const ed = e.target.closest('[data-word-edit]');
        if (ed) { const w = words.find(x => x.id == ed.dataset.wordEdit); if (w) openWordForm(w, ed.dataset.tab); return; }
        const add = e.target.closest('[data-word-add]');
        if (add) openWordForm({ topic: add.dataset.topic || '' }, add.dataset.tab);
    });

    // bôi đen từ trong đoạn văn → nút "Thêm ... vào bài"
    const selBtn = document.getElementById('selectionAdd');
    let selData = null;
    function checkSelection() {
        const sel = window.getSelection();
        const text = sel && sel.toString().replace(/\s+/g, ' ').trim().replace(/^[^\p{L}]+|[^\p{L}]+$/gu, '');
        const anchor = sel && sel.anchorNode && (sel.anchorNode.nodeType === 1 ? sel.anchorNode : sel.anchorNode.parentElement);
        const card = anchor && anchor.closest && anchor.closest('.reading-card');
        if (!text || !card || text.split(' ').length > 5 || text.length > 60) { selBtn.classList.add('d-none'); selData = null; return; }
        const raw = card.querySelector('.passage').dataset.raw || '';
        const sentence = (raw.match(/[^.!?]+[.!?]*/g) || []).find(s => s.toLowerCase().includes(text.toLowerCase())) || '';
        const exists = words.find(w => w.word.toLowerCase() === text.toLowerCase());
        selData = exists ? { w: exists } : { w: { word: text, topic: card.dataset.topic, en: sentence.trim() } };
        selBtn.querySelector('span').textContent = exists ? `Sửa "${text}"` : `Thêm "${text}" vào bài`;
        const r = sel.getRangeAt(0).getBoundingClientRect();
        selBtn.style.top = (window.scrollY + r.bottom + 8) + 'px';
        selBtn.style.left = Math.max(8, Math.min(window.scrollX + r.left, window.scrollX + document.documentElement.clientWidth - 240)) + 'px';
        selBtn.classList.remove('d-none');
    }
    if (selBtn) {
        document.addEventListener('mouseup', () => setTimeout(checkSelection, 10));
        document.addEventListener('touchend', () => setTimeout(checkSelection, 300));
        document.addEventListener('selectionchange', () => { if (!window.getSelection().toString().trim()) selBtn.classList.add('d-none'); });
        selBtn.addEventListener('mousedown', e => e.preventDefault());
        selBtn.addEventListener('click', () => {
            if (!selData) return;
            selBtn.classList.add('d-none');
            openWordForm(selData.w, 'reading');
            window.getSelection().removeAllRanges();
        });
    }
})();
