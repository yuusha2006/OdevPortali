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

    const yay = (ad, detay) => document.dispatchEvent(new CustomEvent(ad, { detail: detay }));

    // Bildirim türüne göre toast rengi ve bağlantı yazısı
    const turler = {
        teslim: { renk: 'primary', link: 'Teslimleri aç' },
        gec: { renk: 'warning', link: 'Teslimleri aç' },
        not: { renk: 'success', link: 'Ödeve git' },
        iade: { renk: 'danger', link: 'Ödeve git' },
        duyuru: { renk: 'primary', link: 'Duyurulara git' },
        odev: { renk: 'primary', link: 'Ödeve git' }
    };
    const sayfaMesaji = {
        teslim: 'Bu ödeve yeni bir dosya yüklendi.',
        gec: 'Bu ödeve yeni bir dosya yüklendi.',
        not: 'Öğretmenin bu ödevi notlandırdı.',
        iade: 'Öğretmenin bu ödevi iade etti.'
    };

    // Menüdeki okunmamış bildirim rozeti (sayfa yüklenirken sunucudan gelen sayı üzerine eklenir)
    function rozetiArtir() {
        document.querySelectorAll('[data-bildirim-rozeti]').forEach(r => {
            const yeni = (parseInt(r.textContent) || 0) + 1;
            r.textContent = yeni > 99 ? '99+' : yeni;
            r.classList.remove('d-none');
        });
    }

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

    // Kişiye özel bildirim: yeni teslim (öğretmen), not/iade ve duyuru (öğrenci).
    // Aynı bildirim veritabanına da kaydedilmiştir; Bildirimlerim sayfasında görünür.
    baglanti.on('bildirim', b => {
        const tur = turler[b.tur] ?? turler.duyuru;
        bildirim(b.mesaj, tur.renk, { url: b.url, baglanti: tur.link, sure: 8000 });
        rozetiArtir();
        if (b.odevId && sayfaMesaji[b.tur]) sayfaUyarisi(b.odevId, sayfaMesaji[b.tur]);
        yay('canli:bildirim', b);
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

    baglanti.start().catch(err => console.warn('Canlı bildirim bağlantısı kurulamadı:', err));
})();
