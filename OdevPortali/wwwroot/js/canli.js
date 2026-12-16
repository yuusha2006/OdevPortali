// ---------- SignalR: canlı bildirimler ----------
// Giriş yapmış her kullanıcının tarayıcısı /hubs/bildirim adresine bağlanır (WebSocket).
// Sunucu bu bağlantı üzerinden olay gönderir; burada her olay için ne yapılacağı tanımlanır.
// Sayfalar kendi tepkilerini "canli:..." DOM olaylarını dinleyerek ekler (ör. genel bakış sayaçları).
(() => {
    if (typeof signalR === 'undefined') return; // kütüphane yüklenemediyse site normal çalışmaya devam eder

    const baglanti = new signalR.HubConnectionBuilder()
        .withUrl('/hubs/bildirim')
        .withAutomaticReconnect() // bağlantı koparsa 0, 2, 10, 30 sn sonra yeniden dener
        .build();

    const gosterilen = new Set();
    const ilkKez = id => !gosterilen.has(id) && gosterilen.add(id);
    const yay = (ad, detay) => document.dispatchEvent(new CustomEvent(ad, { detail: detay }));

    // Kullanıcı o ödevin sayfasındaysa (data-canli-odev) sayfanın üstüne "yenile" uyarısı konur
    function sayfaUyarisi(odevId, metin) {
        const hedef = document.querySelector(`[data-canli-odev="${odevId}"]`);
        if (!hedef) return;
        hedef.querySelector('.canli-uyari')?.remove();
        const kutu = document.createElement('div');
        kutu.className = 'alert alert-info d-flex flex-wrap align-items-center gap-2 canli-uyari';
        kutu.setAttribute('role', 'status');
        const yazi = document.createElement('span');
        yazi.textContent = metin;
        const dugme = document.createElement('button');
        dugme.type = 'button';
        dugme.className = 'btn btn-sm btn-primary ms-auto';
        dugme.textContent = 'Sayfayı yenile';
        dugme.addEventListener('click', () => location.reload());
        kutu.append(yazi, dugme);
        hedef.prepend(kutu);
    }

    // Öğretmen/Admin: öğrenci ödev yükledi
    baglanti.on('yeniTeslim', b => {
        if (!ilkKez(b.id)) return;
        const ek = b.yenidenYukleme ? ' (yeniden yükledi)' : '';
        bildirim(`${b.ogrenciAdi}, "${b.odevBaslik}" ödevini teslim etti${ek}.${b.gec ? ' Geç teslim.' : ''}`,
            b.gec ? 'warning' : 'primary', { url: b.url, baglanti: 'Teslimleri aç', sure: 8000 });
        sayfaUyarisi(b.odevId, `${b.ogrenciAdi} bu ödeve yeni bir dosya yükledi.`);
        yay('canli:teslim', b);
    });

    // Panel: sayılar değişti (teslim geldi, not verildi, iade edildi)
    baglanti.on('sayacGuncelle', () => yay('canli:sayac'));

    // Panel: çevrimiçi kullanıcı sayısı
    baglanti.on('cevrimici', s => {
        const el = document.getElementById('cevrimiciSayi');
        if (el) {
            el.textContent = s.toplam;
            el.closest('[data-cevrimici]')?.setAttribute('title',
                `Şu an sitede: ${s.ogrenci} öğrenci, ${s.personel} öğretmen/yönetici`);
        }
        yay('canli:cevrimici', s);
    });

    // Öğrenci: teslimi notlandırıldı veya iade edildi
    baglanti.on('teslimDegerlendirildi', b => {
        const mesaj = b.iade
            ? `"${b.odevBaslik}" ödevin iade edildi. Geri bildirimi okuyup yeniden yükleyebilirsin.`
            : `"${b.odevBaslik}" ödevin notlandırıldı: ${b.puan} / ${b.maksPuan}.`;
        bildirim(mesaj, b.iade ? 'danger' : 'success', { url: b.url, baglanti: 'Ödeve git', sure: 8000 });
        sayfaUyarisi(b.odevId, b.iade ? 'Öğretmenin bu ödevi iade etti.' : 'Öğretmenin bu ödevi notlandırdı.');
        yay('canli:degerlendirme', b);
    });

    // Öğrenci: yeni duyuru
    baglanti.on('yeniDuyuru', b => {
        bildirim(`Yeni duyuru${b.dersKodu ? ` (${b.dersKodu})` : ''}: ${b.baslik}`, 'primary',
            { url: b.url, baglanti: 'Duyurulara git', sure: 8000 });
    });

    baglanti.start().catch(err => console.warn('Canlı bildirim bağlantısı kurulamadı:', err));
})();
