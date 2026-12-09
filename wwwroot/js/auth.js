window.candAuth = {
    goiApiPost: async function (url, duLieu) {
        try {
            const res = await fetch(url, {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                credentials: 'same-origin',
                body: JSON.stringify(duLieu)
            });
            let data = null;
            try { data = await res.json(); } catch { }
            return {
                ok: res.ok && (data?.thanhCong !== false),
                status: res.status,
                thongBao: data?.thongBao || (res.ok ? 'Thành công.' : 'Yêu cầu không thành công.'),
                daGuiEmailThat: data?.daGuiEmailThat ?? false,
                maOtpDuPhong: data?.maOtpDuPhong ?? null
            };
        } catch (err) {
            return {
                ok: false,
                status: 0,
                thongBao: 'Không thể kết nối máy chủ API.',
                daGuiEmailThat: false,
                maOtpDuPhong: null
            };
        }
    }
};

window.candCaps = (function () {
    let daDangKy = false;
    let trangThaiCuoi = null; // null = chưa biết, true = đang bật, false = đang tắt

    function apDungTrangThai() {
        const danhSach = document.querySelectorAll('.caps-indicator');
        danhSach.forEach(el => {
            const textEl = el.querySelector('.caps-text');
            el.classList.remove('caps-on', 'caps-off');
            if (trangThaiCuoi === true) {
                el.classList.add('caps-on');
                if (textEl) textEl.textContent = 'Caps Lock đang BẬT — lưu ý phân biệt chữ hoa/thường';
            } else if (trangThaiCuoi === false) {
                el.classList.add('caps-off');
                if (textEl) textEl.textContent = 'Caps Lock đang tắt';
            } else {
                if (textEl) textEl.textContent = 'Caps Lock: nhấn phím để kiểm tra trạng thái';
            }
        });
    }

    function xuLySuKien(e) {
        if (!e || typeof e.getModifierState !== 'function') return;
        const dangBat = e.getModifierState('CapsLock');
        trangThaiCuoi = dangBat;
        apDungTrangThai();
    }

    return {
        khoiTaoTheoDoi: function () {
            if (!daDangKy) {
                ['keydown', 'keyup', 'mousedown', 'focusin'].forEach(ten =>
                    document.addEventListener(ten, xuLySuKien, true));
                daDangKy = true;
            }
            apDungTrangThai();
        }
    };
})();
