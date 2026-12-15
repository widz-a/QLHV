(() => {
    const root = document.documentElement;
    const sizeKey = "qlhv.profile.font";
    const motionKey = "qlhv.profile.motion";
    const motion = matchMedia("(prefers-reduced-motion: reduce)");
    const read = key => { try { return localStorage.getItem(key); } catch { return null; } };
    const write = (key, value) => { try { localStorage.setItem(key, value); } catch { } };
    let selectedFile;
    let previewUrl;

    function applyOptions() {
        root.dataset.profileFont = read(sizeKey) || "normal";
        root.dataset.profileMotion = read(motionKey) === "true" ? "reduce" : "system";
    }

    function clearAvatar() {
        if (previewUrl) URL.revokeObjectURL(previewUrl);
        selectedFile = previewUrl = undefined;
        const input = document.getElementById("profile-avatar-file");
        if (input) input.value = "";
    }

    window.qlhvProfile = {
        async previewAvatar(input) {
            const file = input.files[0];
            if (!file) return { error: "Chưa chọn ảnh." };
            if (file.size > 2 * 1024 * 1024) return { error: "Ảnh không được vượt quá 2 MB." };
            const bytes = new Uint8Array(await file.slice(0, 12).arrayBuffer());
            const jpeg = bytes[0] === 255 && bytes[1] === 216 && bytes[2] === 255;
            const png = [137,80,78,71,13,10,26,10].every((byte, i) => bytes[i] === byte);
            const webp = String.fromCharCode(...bytes.slice(0, 4)) === "RIFF" &&
                String.fromCharCode(...bytes.slice(8, 12)) === "WEBP";
            if (!jpeg && !png && !webp) return { error: "Chỉ chấp nhận ảnh JPG, PNG hoặc WebP hợp lệ." };
            try {
                const image = await createImageBitmap(file);
                const valid = image.width <= 4096 && image.height <= 4096 && image.width * image.height <= 12000000;
                image.close();
                if (!valid) return { error: "Hãy chọn ảnh có kích thước nhỏ hơn." };
                clearAvatar();
                selectedFile = file;
                previewUrl = URL.createObjectURL(file);
                return { url: previewUrl };
            } catch {
                return { error: "Không thể đọc nội dung ảnh." };
            }
        },
        async cropAvatar(zoom, x, y) {
            if (!selectedFile) throw new Error("Chưa chọn ảnh.");
            const image = await createImageBitmap(selectedFile);
            try {
                const edge = Math.min(image.width, image.height) / Number(zoom);
                const canvas = document.createElement("canvas");
                canvas.width = canvas.height = 512;
                canvas.getContext("2d").drawImage(image, (image.width - edge) * x / 100,
                    (image.height - edge) * y / 100, edge, edge, 0, 0, 512, 512);
                const blob = await new Promise(resolve => canvas.toBlob(resolve, "image/webp", 0.88));
                if (!blob) throw new Error("Không thể cắt ảnh.");
                return blob;
            } finally {
                image.close();
            }
        },
        clearAvatar,
        confirmLeave: () => confirm("Hồ sơ có thay đổi chưa lưu. Bạn muốn rời trang?"),
        preferences() {
            return { theme: read("qlhv.theme") || "auto", font: read(sizeKey) || "normal",
                reduce: read(motionKey) === "true", systemReduce: motion.matches };
        },
        savePreferences(theme, font, reduce) {
            write(sizeKey, font);
            write(motionKey, String(reduce));
            applyOptions();
            window.qlhvSetThemePreference?.(theme);
        }
    };
    applyOptions();
})();
