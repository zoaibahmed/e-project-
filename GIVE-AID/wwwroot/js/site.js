// Give-AID Luxury Client Engine & Theme Controller
(function () {
    'use strict';

    // ---------------------------------------------------------
    // 1. Theme Management System (Light / Dark Mode)
    // ---------------------------------------------------------
    const THEME_STORAGE_KEY = 'giveaid_theme_preference';

    function getStoredTheme() {
        return localStorage.getItem(THEME_STORAGE_KEY);
    }

    function getPreferredTheme() {
        const storedTheme = getStoredTheme();
        if (storedTheme) {
            return storedTheme;
        }
        return window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
    }

    function applyTheme(theme) {
        document.documentElement.setAttribute('data-theme', theme);
        document.documentElement.setAttribute('data-bs-theme', theme);
        localStorage.setItem(THEME_STORAGE_KEY, theme);

        // Update Theme Toggle Buttons
        document.querySelectorAll('.theme-toggle-btn').forEach(btn => {
            btn.setAttribute('aria-label', `Switch to ${theme === 'dark' ? 'light' : 'dark'} mode`);
            btn.setAttribute('title', `Switch to ${theme === 'dark' ? 'light' : 'dark'} mode`);
        });

        // Dispatch custom event for charts or components that react to theme
        window.dispatchEvent(new CustomEvent('giveaid:theme-change', { detail: { theme: theme } }));
    }

    // Apply immediately upon execution to prevent FOIT
    applyTheme(getPreferredTheme());

    document.addEventListener('DOMContentLoaded', function () {
        // Wire up all theme toggle buttons
        document.querySelectorAll('.theme-toggle-btn').forEach(btn => {
            btn.addEventListener('click', function (e) {
                e.preventDefault();
                const currentTheme = document.documentElement.getAttribute('data-theme') || 'light';
                const newTheme = currentTheme === 'dark' ? 'light' : 'dark';
                applyTheme(newTheme);
            });
        });

        // Listen for OS system theme changes if user hasn't explicitly set preference
        window.matchMedia('(prefers-color-scheme: dark)').addEventListener('change', e => {
            if (!getStoredTheme()) {
                applyTheme(e.matches ? 'dark' : 'light');
            }
        });

        // ---------------------------------------------------------
        // 2. Scroll Reveal Animations (Intersection Observer)
        // ---------------------------------------------------------
        const revealElements = document.querySelectorAll('.reveal-on-scroll');
        if ('IntersectionObserver' in window && revealElements.length > 0) {
            const revealObserver = new IntersectionObserver((entries, observer) => {
                entries.forEach(entry => {
                    if (entry.isIntersecting) {
                        entry.target.classList.add('is-revealed');
                        observer.unobserve(entry.target);
                    }
                });
            }, {
                root: null,
                threshold: 0.1,
                rootMargin: '0px 0px -40px 0px'
            });

            revealElements.forEach(el => revealObserver.observe(el));
        } else {
            // Fallback for older browsers
            revealElements.forEach(el => el.classList.add('is-revealed'));
        }

        // ---------------------------------------------------------
        // 3. Animated Number Count-Up Statistics
        // ---------------------------------------------------------
        const counterElements = document.querySelectorAll('[data-counter]');
        if ('IntersectionObserver' in window && counterElements.length > 0) {
            const counterObserver = new IntersectionObserver((entries, observer) => {
                entries.forEach(entry => {
                    if (entry.isIntersecting) {
                        const targetEl = entry.target;
                        const targetValue = parseFloat(targetEl.getAttribute('data-counter') || '0');
                        const prefix = targetEl.getAttribute('data-counter-prefix') || '';
                        const suffix = targetEl.getAttribute('data-counter-suffix') || '';
                        const decimals = parseInt(targetEl.getAttribute('data-counter-decimals') || '0', 10);
                        const duration = 1800; // ms
                        const frameDuration = 1000 / 60;
                        const totalFrames = Math.round(duration / frameDuration);
                        let frame = 0;

                        const easeOutQuad = t => t * (2 - t);

                        const counterTimer = setInterval(() => {
                            frame++;
                            const progress = easeOutQuad(frame / totalFrames);
                            const currentVal = (progress * targetValue);

                            let formattedNum = decimals > 0 
                                ? currentVal.toLocaleString('en-US', { minimumFractionDigits: decimals, maximumFractionDigits: decimals })
                                : Math.floor(currentVal).toLocaleString('en-US');

                            targetEl.textContent = `${prefix}${formattedNum}${suffix}`;

                            if (frame === totalFrames) {
                                clearInterval(counterTimer);
                                const finalNum = decimals > 0 
                                    ? targetValue.toLocaleString('en-US', { minimumFractionDigits: decimals, maximumFractionDigits: decimals })
                                    : Math.floor(targetValue).toLocaleString('en-US');
                                targetEl.textContent = `${prefix}${finalNum}${suffix}`;
                            }
                        }, frameDuration);

                        observer.unobserve(targetEl);
                    }
                });
            }, { threshold: 0.2 });

            counterElements.forEach(el => counterObserver.observe(el));
        }

        // ---------------------------------------------------------
        // 4. Hero Quick Donation Preset Selector
        // ---------------------------------------------------------
        const heroChips = document.querySelectorAll('.hero-amount-chip, .hero-amount-chip-btn, .hero-preset-btn');
        const heroAmountInput = document.getElementById('HeroCustomAmount');
        if (heroChips.length > 0 && heroAmountInput) {
            heroChips.forEach(chip => {
                chip.addEventListener('click', function () {
                    heroChips.forEach(c => c.classList.remove('active'));
                    this.classList.add('active');
                    const amt = this.getAttribute('data-amount');
                    heroAmountInput.value = amt;
                });
            });

            heroAmountInput.addEventListener('input', function () {
                heroChips.forEach(c => {
                    if (c.getAttribute('data-amount') === this.value) {
                        c.classList.add('active');
                    } else {
                        c.classList.remove('active');
                    }
                });
            });
        }

        // ---------------------------------------------------------
        // 5. Global Image Error Fallback Handler
        // ---------------------------------------------------------
        document.querySelectorAll('img').forEach(img => {
            img.addEventListener('error', function () {
                if (this.src && !this.src.includes('/images/placeholder.svg')) {
                    this.src = '/images/placeholder.svg';
                }
            });
        });

        // ---------------------------------------------------------
        // 6. Payment Card Input Auto-formatting
        // ---------------------------------------------------------
        const cardInput = document.getElementById('CardNumber');
        if (cardInput) {
            cardInput.addEventListener('input', function (e) {
                let val = e.target.value.replace(/\D/g, '');
                if (val.length > 16) val = val.substring(0, 16);
                let formatted = val.match(/.{1,4}/g)?.join(' ') || val;
                e.target.value = formatted;
            });
        }

        const expiryInput = document.getElementById('ExpiryDate');
        if (expiryInput) {
            expiryInput.addEventListener('input', function (e) {
                let val = e.target.value.replace(/\D/g, '');
                if (val.length > 4) val = val.substring(0, 4);
                if (val.length >= 2) {
                    val = val.substring(0, 2) + '/' + val.substring(2);
                }
                e.target.value = val;
            });
        }

        // ---------------------------------------------------------
        // 7. Live File Preview
        // ---------------------------------------------------------
        const fileInputs = document.querySelectorAll('input[type="file"][data-preview]');
        fileInputs.forEach(input => {
            input.addEventListener('change', function () {
                const previewId = this.getAttribute('data-preview');
                const previewImg = document.getElementById(previewId);
                if (previewImg && this.files && this.files[0]) {
                    const reader = new FileReader();
                    reader.onload = function (e) {
                        previewImg.src = e.target.result;
                        previewImg.classList.remove('d-none');
                    };
                    reader.readAsDataURL(this.files[0]);
                }
            });
        });

        // ---------------------------------------------------------
        // 8. Form Submit Loading Spinner helper
        // ---------------------------------------------------------
        const submitBtns = document.querySelectorAll('form button[type="submit"]');
        submitBtns.forEach(btn => {
            btn.closest('form')?.addEventListener('submit', function () {
                if (this.checkValidity && this.checkValidity()) {
                    btn.disabled = true;
                    btn.innerHTML = `<span class="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true"></span> Processing...`;
                }
            });
        });

        // ---------------------------------------------------------
        // 9. FAQ Real-time Search & Filter
        // ---------------------------------------------------------
        const faqSearchInput = document.getElementById('faqLiveSearch');
        if (faqSearchInput) {
            faqSearchInput.addEventListener('input', function () {
                const term = this.value.toLowerCase().trim();
                const items = document.querySelectorAll('.faq-accordion-item');
                let matches = 0;

                items.forEach(item => {
                    const text = item.textContent.toLowerCase();
                    if (text.includes(term)) {
                        item.style.display = '';
                        matches++;
                    } else {
                        item.style.display = 'none';
                    }
                });

                const noResultMsg = document.getElementById('faqNoResults');
                if (noResultMsg) {
                    noResultMsg.style.display = matches === 0 ? 'block' : 'none';
                }
            });
        }

        // ---------------------------------------------------------
        // 10. Newsletter Form Toast Simulation
        // ---------------------------------------------------------
        const newsletterForm = document.getElementById('newsletterFooterForm');
        if (newsletterForm) {
            newsletterForm.addEventListener('submit', function (e) {
                e.preventDefault();
                const emailInput = document.getElementById('newsletterEmail');
                if (emailInput && emailInput.value) {
                    emailInput.value = '';
                    const btn = newsletterForm.querySelector('button');
                    if (btn) {
                        const oldHtml = btn.innerHTML;
                        btn.innerHTML = '<i class="bi bi-check-lg me-1"></i> Subscribed!';
                        btn.classList.remove('btn-accent-giveaid');
                        btn.classList.add('btn-success');
                        setTimeout(() => {
                            btn.innerHTML = oldHtml;
                            btn.classList.remove('btn-success');
                            btn.classList.add('btn-accent-giveaid');
                        }, 3000);
                    }
                }
            });
        }

    });
})();

/* ---------------------------------------------------------
   Lenis Smooth Momentum Scrolling Engine
   --------------------------------------------------------- */
(function () {
    'use strict';
    function initLenis() {
        if (typeof Lenis !== 'undefined') {
            const lenis = new Lenis({
                duration: 1.6,
                easing: (t) => Math.min(1, 1.001 - Math.pow(2, -10 * t)),
                orientation: 'vertical',
                gestureOrientation: 'vertical',
                smoothWheel: true,
                wheelMultiplier: 0.85,
                touchMultiplier: 1.5,
                infinite: false,
            });

            function raf(time) {
                lenis.raf(time);
                requestAnimationFrame(raf);
            }
            requestAnimationFrame(raf);
            window.lenis = lenis;
        }
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initLenis);
    } else {
        initLenis();
    }
})();

/* ---------------------------------------------------------
   Scroll-Scrubber Engine v3 — Sticky Full-Bleed Canvas
   --------------------------------------------------------- */
(function () {
    'use strict';

    const TOTAL_FRAMES = 550;
    const FRAME_BASE   = '/frames/frame_';
    const FRAME_EXT    = '.jpg';
    const PAD          = 4;

    function padNum(n, len) { return String(n).padStart(len, '0'); }

    function initScrubber() {
        const canvas = document.getElementById('scrubCanvas');
        const track  = document.getElementById('scrubTrack');
        if (!canvas || !track) return;

        const ctx    = canvas.getContext('2d');
        const images = new Array(TOTAL_FRAMES).fill(null);
        let currentFrame = 0;
        let rafId = null;

        /* ── Match canvas resolution to its display size ── */
        function setCanvasSize() {
            canvas.width  = window.innerWidth;
            canvas.height = window.innerHeight;
        }
        setCanvasSize();
        window.addEventListener('resize', () => { 
            setCanvasSize(); 
            renderFrame(currentFrame); 
        });

        /* ── Render frame with cover-fill (like object-fit:cover) ── */
        function renderFrame(idx) {
            const img = images[idx];
            if (!img || !img.complete || img.naturalWidth === 0) return;
            const cw = canvas.width,  ch = canvas.height;
            const iw = img.naturalWidth  || 1080;
            const ih = img.naturalHeight || 608;
            const scale = Math.max(cw / iw, ch / ih);
            const dw = iw * scale, dh = ih * scale;
            const dx = (cw - dw) / 2, dy = (ch - dh) / 2;
            ctx.clearRect(0, 0, cw, ch);
            ctx.drawImage(img, dx, dy, dw, dh);
        }

        const header = document.querySelector('.site-header-sticky');
        let targetFrame = 0;
        let displayedFrame = 0;
        let isAnimating = false;

        /* ── Slow, ultra-smooth frame lerp loop ── */
        function updateLoop() {
            const diff = targetFrame - displayedFrame;
            if (Math.abs(diff) > 0.02) {
                displayedFrame += diff * 0.075; // gentle, steady cinematic ease
                const idx = Math.min(Math.max(Math.round(displayedFrame), 0), TOTAL_FRAMES - 1);
                if (idx !== currentFrame) {
                    currentFrame = idx;
                    renderFrame(currentFrame);
                }
                rafId = requestAnimationFrame(updateLoop);
            } else {
                displayedFrame = targetFrame;
                const idx = Math.min(Math.max(Math.round(displayedFrame), 0), TOTAL_FRAMES - 1);
                if (idx !== currentFrame) {
                    currentFrame = idx;
                    renderFrame(currentFrame);
                }
                isAnimating = false;
            }
        }

        /* ── Map scroll progress inside track → frame index ── */
        function onScroll() {
            const rect     = track.getBoundingClientRect();
            const trackH   = track.offsetHeight;
            const viewH    = window.innerHeight;
            const totalScrollable = trackH - viewH;
            if (totalScrollable <= 0) return;
            
            // Hide navbar while user is in the video section; reveal when completed or above
            const isInSection = (rect.top <= 60 && rect.bottom >= 80);
            if (header) {
                header.classList.toggle('navbar-hidden-on-scrub', isInSection);
            }

            const progress = Math.min(Math.max(-rect.top / totalScrollable, 0), 1);
            targetFrame = progress * (TOTAL_FRAMES - 1);
            
            if (!isAnimating) {
                isAnimating = true;
                rafId = requestAnimationFrame(updateLoop);
            }
        }

        window.addEventListener('scroll', onScroll, { passive: true });

        /* ── Progressive image loading ── */
        function loadImage(idx) {
            if (images[idx]) return;
            const img = new Image();
            img.onload = () => {
                images[idx] = img;
                if (idx === currentFrame || idx === 0) {
                    renderFrame(currentFrame);
                }
            };
            img.src = FRAME_BASE + padNum(idx + 1, PAD) + FRAME_EXT;
        }

        // First 30 frames immediately for instant responsiveness
        for (let i = 0; i < Math.min(30, TOTAL_FRAMES); i++) {
            loadImage(i);
        }

        // Keyframes throughout the animation
        for (let i = 30; i < TOTAL_FRAMES; i += 5) {
            loadImage(i);
        }
        loadImage(TOTAL_FRAMES - 1);

        // Load all remainder
        setTimeout(() => {
            for (let i = 0; i < TOTAL_FRAMES; i++) {
                loadImage(i);
            }
        }, 300);

        // Initial render trigger
        onScroll();
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initScrubber);
    } else {
        initScrubber();
    }
})();

/* ---------------------------------------------------------
   Custom Cursor Engine — Dot + Lagging Ring
   --------------------------------------------------------- */
(function () {
    'use strict';

    function initCursor() {
        const dot  = document.getElementById('cursor-dot');
        const ring = document.getElementById('cursor-ring');
        if (!dot || !ring) return;

        let mouseX = window.innerWidth / 2, mouseY = window.innerHeight / 2;
        let ringX  = mouseX, ringY = mouseY;
        let isStarted = false;

        document.addEventListener('mousemove', (e) => {
            mouseX = e.clientX;
            mouseY = e.clientY;
            dot.style.left = mouseX + 'px';
            dot.style.top  = mouseY + 'px';
            if (!isStarted) {
                isStarted = true;
                ringX = mouseX;
                ringY = mouseY;
                document.body.classList.add('cursor-active');
            }
        });

        function animateRing() {
            const lerp = 0.18;
            ringX += (mouseX - ringX) * lerp;
            ringY += (mouseY - ringY) * lerp;
            ring.style.left = ringX + 'px';
            ring.style.top  = ringY + 'px';
            requestAnimationFrame(animateRing);
        }
        requestAnimationFrame(animateRing);

        const hoverTargets = 'a, button, label, input, select, textarea, [role="button"], .btn, .nav-link, .card, .dropdown-item';
        document.addEventListener('mouseover', (e) => {
            if (e.target.closest(hoverTargets)) {
                document.body.classList.add('cursor-hover');
            }
        });
        document.addEventListener('mouseout', (e) => {
            if (e.target.closest(hoverTargets)) {
                document.body.classList.remove('cursor-hover');
            }
        });

        document.addEventListener('mouseleave', () => {
            document.body.classList.remove('cursor-active');
        });
        document.addEventListener('mouseenter', () => {
            document.body.classList.add('cursor-active');
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initCursor);
    } else {
        initCursor();
    }
})();
