// ---------- Ortak AJAX yardımcıları ----------

// Sayfadaki anti-forgery token'ı (layout'ta @Html.AntiForgeryToken() ile basılır)
function csrfToken() {
    const el = document.querySelector('input[name="__RequestVerificationToken"]');
    return el ? el.value : '';
}

// JSON POST (anti-forgery header'ı ile)
// Hata durumunda kullanıcıya gösterilebilecek açıklayıcı bir mesajla Error fırlatır.
async function postJson(url, data) {
    let res;
    try {
        res = await fetch(url, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'RequestVerificationToken': csrfToken()
            },
            body: JSON.stringify(data ?? {})
        });
    } catch {
        throw new Error('Sunucuya ulaşılamadı. Uygulamanın çalıştığından emin olup sayfayı yenileyin.');
    }
    const json = res.headers.get('content-type')?.includes('application/json');
    if (json) return res.json();
    // Oturum düştüyse istek giriş sayfasına yönlenir (HTML döner)
    if (res.redirected || res.status === 401 || res.status === 403) {
        throw new Error('Oturumunuz sona ermiş. Sayfayı yenileyip tekrar giriş yapın.');
    }
    if (res.status === 400) {
        throw new Error('Güvenlik doğrulaması başarısız. Sayfayı yenileyip tekrar deneyin.');
    }
    throw new Error(`Sunucu hatası (${res.status}). Daha sonra tekrar deneyin.`);
}

// Bootstrap toast bildirimi. secenekler: { url: tıklanınca gidilecek adres, baglanti: link yazısı, sure: ms }
function bildirim(mesaj, tur = 'success', secenekler = {}) {
    let kap = document.getElementById('toastKap');
    if (!kap) {
        kap = document.createElement('div');
        kap.id = 'toastKap';
        kap.className = 'toast-container position-fixed bottom-0 end-0 p-3';
        document.body.appendChild(kap);
    }
    const el = document.createElement('div');
    el.className = `toast align-items-center text-bg-${tur} border-0`;
    el.setAttribute('role', 'status');
    el.innerHTML = `<div class="d-flex"><div class="toast-body"></div>
        <button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Kapat"></button></div>`;
    const govde = el.querySelector('.toast-body');
    govde.textContent = mesaj;
    if (secenekler.url) {
        // Mesaj metni textContent ile yazılır (HTML enjeksiyonu olmaz); link ayrı bir eleman olarak eklenir
        const a = document.createElement('a');
        a.href = secenekler.url;
        a.className = 'd-block mt-1 fw-semibold text-reset';
        a.textContent = secenekler.baglanti || 'Görüntüle';
        govde.appendChild(a);
    }
    kap.appendChild(el);
    const t = new bootstrap.Toast(el, { delay: secenekler.sure ?? 3000 });
    t.show();
    el.addEventListener('hidden.bs.toast', () => el.remove());
}

// Silme formlarında onay sor
document.addEventListener('submit', e => {
    const msg = e.target.getAttribute('data-onay');
    if (msg && !confirm(msg)) e.preventDefault();
});
