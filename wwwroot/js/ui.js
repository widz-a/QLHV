(() => {
    const root = document.documentElement;
    const storageKey = "qlhv.theme";
    const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
    const mobile = matchMedia("(max-width: 760px)");
    const compact = matchMedia("(max-width: 1100px)");
    const visibleItems = new WeakSet();
    let scrollFrame;
    let transition;
    let themeRequest = 0;
    let loginIntroHandled = false;
    let loginIntro;

    function getTheme() {
        try {
            const saved = localStorage.getItem(storageKey);
            if (saved === "day" || saved === "night") return saved;
        } catch { /* The theme still works when storage is unavailable. */ }
        return new Date().getHours() >= 18 ? "night" : "day";
    }

    function syncThemeButtons() {
        const toggle = document.querySelector("[data-ui-theme-toggle]");
        if (toggle) {
            const label = root.dataset.theme === "night" ? "Chuyển sang ban ngày" : "Chuyển sang ca trực đêm";
            toggle.title = label;
            toggle.setAttribute("aria-label", label);
        }
        for (const button of document.querySelectorAll("[data-ui-theme]")) {
            button.setAttribute("aria-pressed", String(button.dataset.uiTheme === root.dataset.theme));
        }
    }

    function setTheme(theme, automatic = false) {
        try { localStorage.setItem(storageKey, automatic ? "auto" : theme); } catch { /* Optional persistence. */ }
        const request = ++themeRequest;
        transition?.skipTransition();
        if (root.dataset.theme === theme) return;

        const update = () => {
            if (request !== themeRequest) return;
            root.dataset.theme = theme;
            syncThemeButtons();
        };

        if (reducedMotion.matches || root.dataset.profileMotion === "reduce" || !document.startViewTransition) {
            update();
            return;
        }

        transition = document.startViewTransition(update);
    }

    function syncScroll() {
        scrollFrame = undefined;
        const shell = document.querySelector(".command-shell");
        if (!shell) return;
        shell.querySelector(".command-topbar")?.classList.toggle("is-scrolled", window.scrollY > 8);
        const offset = reducedMotion.matches || root.dataset.profileMotion === "reduce" || mobile.matches ? 0 : Math.min(20, Math.max(0, window.scrollY * 0.055));
        shell.style.setProperty("--scene-offset", `${offset}px`);
        shell.style.setProperty("--hero-offset", `${offset}px`);
    }

    function scheduleScroll() {
        if (scrollFrame === undefined) scrollFrame = requestAnimationFrame(syncScroll);
    }

    function setSidebar(shell, open, restoreFocus = true) {
        const toggle = shell.querySelector("[data-sidebar-toggle]");
        const sidebar = shell.querySelector(".command-sidebar");
        const main = shell.querySelector(".command-main");
        shell.classList.toggle("is-sidebar-open", mobile.matches && open);
        main.inert = mobile.matches && open;
        const expanded = mobile.matches ? open : !shell.classList.contains("is-sidebar-compact");
        toggle.setAttribute("aria-expanded", String(expanded));
        toggle.setAttribute("aria-label", expanded && !mobile.matches ? "Thu gọn menu" : "Mở menu");
        if (mobile.matches && open) sidebar.querySelector("button").focus();
        else if (restoreFocus) toggle.focus();
    }

    function animateCount(element) {
        const text = element.textContent.trim();
        if (reducedMotion.matches || root.dataset.profileMotion === "reduce" || !/^\d+(?:\s*\/\s*\d+)?$/.test(text)) return;
        const targets = text.split("/").map(Number);
        if (!targets.every(Number.isSafeInteger) || targets.every(value => value === 0)) return;

        let start;
        function frame(now) {
            if (!element.isConnected || element.textContent.trim() !== text || reducedMotion.matches) {
                element.classList.remove("ui-counting");
                delete element.dataset.uiCountDisplay;
                return;
            }
            start ??= now;
            const progress = Math.min(1, (now - start) / 520);
            if (progress === 1) {
                element.classList.remove("ui-counting");
                delete element.dataset.uiCountDisplay;
                return;
            }
            element.dataset.uiCountDisplay = targets
                .map(value => Math.round(value * (1 - (1 - progress) ** 3)))
                .join(" / ");
            element.classList.add("ui-counting");
            requestAnimationFrame(frame);
        }
        requestAnimationFrame(frame);
    }

    const observer = "IntersectionObserver" in window ? new IntersectionObserver(entries => {
        for (const { target, isIntersecting } of entries) {
            if (!isIntersecting) continue;
            observer.unobserve(target);
            visibleItems.add(target);
            if (target.matches(".kpi-value, [data-ui-count]")) animateCount(target);
            if (target.hasAttribute("data-ui-reveal")) target.classList.add("is-visible");
        }
    }, { threshold: 0.15 }) : null;

    function syncLayout() {
        syncThemeButtons();
        syncLoginIntro();
        const shell = document.querySelector(".command-shell");
        if (!shell) return;
        const open = shell.classList.contains("is-sidebar-open");
        if (!open) setSidebar(shell, false, false);
        for (const item of shell.querySelectorAll(".kpi-value, [data-ui-count], [data-ui-reveal]")) {
            if (!visibleItems.has(item)) observer?.observe(item);
        }
        scheduleScroll();
    }

    function syncLoginIntro() {
        if (!/^\/dang-nhap\/?$/i.test(location.pathname)) {
            loginIntro?.finish();
            return;
        }

        const frame = document.querySelector(".auth-frame");
        if (loginIntro) {
            if (frame && frame !== loginIntro.frame) protectLoginFrame(frame);
            return;
        }

        const template = document.getElementById("login-intro-template");
        if (loginIntroHandled || !template || !frame) return;

        loginIntroHandled = true;
        if (reducedMotion.matches || frame.contains(document.activeElement)) return;

        try {
            if (sessionStorage.getItem("qlhv.loginIntro") === "shown") return;
            sessionStorage.setItem("qlhv.loginIntro", "shown");
        } catch { /* Still play at most once in the current document. */ }

        // Blazor can replace prerendered login markup during hydration.
        const overlay = template.content.firstElementChild.cloneNode(true);
        document.body.append(overlay);
        loginIntro = { started: performance.now(), frame: null, finish };
        protectLoginFrame(frame);
        overlay.hidden = false;

        function finish() {
            clearTimeout(timer);
            overlay.removeEventListener("animationend", onAnimationEnd);
            reducedMotion.removeEventListener("change", onMotionChange);
            overlay.hidden = true;
            const activeFrame = loginIntro.frame;
            activeFrame.classList.remove("is-login-intro-running");
            activeFrame.style.removeProperty("--login-form-delay");
            activeFrame.inert = false;
            loginIntro = undefined;
        }

        function onAnimationEnd(event) {
            if (event.target === overlay && event.animationName === "login-intro-overlay") finish();
        }

        function onMotionChange(event) {
            if (event.matches) finish();
        }

        const timer = setTimeout(finish, 1550);
        overlay.addEventListener("animationend", onAnimationEnd);
        reducedMotion.addEventListener("change", onMotionChange);
    }

    function protectLoginFrame(frame) {
        loginIntro.frame = frame;
        const elapsed = performance.now() - loginIntro.started;
        frame.style.setProperty("--login-form-delay", `${1000 - elapsed}ms`);
        frame.inert = true;
        frame.classList.add("is-login-intro-running");
    }

    root.dataset.theme = getTheme();
    window.qlhvSetThemePreference = choice => {
        if (choice === "auto") setTheme(new Date().getHours() >= 18 ? "night" : "day", true);
        else if (choice === "day" || choice === "night") setTheme(choice);
    };

    window.addEventListener("focus", () => {
        if (document.querySelector(".command-shell") && getTheme() !== root.dataset.theme) {
            let automatic = true;
            try { automatic = !["day", "night"].includes(localStorage.getItem(storageKey)); } catch { }
            setTheme(getTheme(), automatic);
        }
    });

    document.addEventListener("click", event => {
        const quickActions = document.querySelector(".quick-actions[open]");
        if (quickActions && (!quickActions.contains(event.target) || event.target.closest(".quick-actions-menu a"))) {
            quickActions.open = false;
        }
        const theme = event.target.closest("[data-ui-theme]");
        if (theme) setTheme(theme.dataset.uiTheme);
        if (event.target.closest("[data-ui-theme-toggle]")) setTheme(root.dataset.theme === "night" ? "day" : "night");

        const shell = event.target.closest(".command-shell");
        if (!shell) return;
        if (event.target.closest("[data-sidebar-toggle]")) {
            if (mobile.matches) setSidebar(shell, true);
            else if (compact.matches) {
                shell.classList.toggle("is-sidebar-compact");
                setSidebar(shell, false);
            }
        } else if (event.target.closest("[data-sidebar-close]")) {
            setSidebar(shell, false);
        } else if (shell.classList.contains("is-sidebar-open") &&
            event.target.closest(".nav-link-item, .brand-home, .sidebar-footer .btn-logout")) {
            setSidebar(shell, false);
        }
    });

    document.addEventListener("keydown", event => {
        const quickActions = document.querySelector(".quick-actions[open]");
        if (event.key === "Escape" && quickActions) {
            quickActions.open = false;
            quickActions.querySelector("summary").focus();
            return;
        }
        const shell = document.querySelector(".command-shell.is-sidebar-open");
        if (!shell) return;
        if (event.key === "Escape") {
            event.preventDefault();
            setSidebar(shell, false);
        } else if (event.key === "Tab") {
            const controls = shell.querySelectorAll(".command-sidebar button, .command-sidebar a[href]");
            const first = controls[0];
            const last = controls[controls.length - 1];
            if (event.shiftKey && document.activeElement === first) {
                event.preventDefault();
                last.focus();
            } else if (!event.shiftKey && document.activeElement === last) {
                event.preventDefault();
                first.focus();
            }
        }
    });

    const pointerMotion = matchMedia("(pointer: fine) and (min-width: 761px) and (prefers-reduced-motion: no-preference)");
    let pointerFrame;
    window.addEventListener("pointermove", event => {
        if (!pointerMotion.matches || root.dataset.profileMotion === "reduce") return;
        cancelAnimationFrame(pointerFrame);
        pointerFrame = requestAnimationFrame(() => {
            const backdrop = document.querySelector(".command-backdrop");
            if (!backdrop) return;
            backdrop.style.setProperty("--scene-x", `${(event.clientX / innerWidth - .5) * 16}px`);
            backdrop.style.setProperty("--scene-y", `${(event.clientY / innerHeight - .5) * 16}px`);
        });
    }, { passive: true });

    window.addEventListener("scroll", scheduleScroll, { passive: true });
    reducedMotion.addEventListener("change", scheduleScroll);
    mobile.addEventListener("change", () => {
        const shell = document.querySelector(".command-shell");
        if (shell) setSidebar(shell, false, false);
        scheduleScroll();
    });

    // Observe the initial markup as well as later Blazor navigation, before the form can flash.
    new MutationObserver(syncLayout).observe(root, { childList: true, subtree: true });
    document.addEventListener("DOMContentLoaded", syncLayout, { once: true });
})();
