// Give-AID Luxury Client Engine & Theme Controller
(function () {
    'use strict';

    // ---------------------------------------------------------
    // 0. World-Class Luxury Lottie Preloader Engine
    // ---------------------------------------------------------
    function initPreloader() {
        const preloader = document.getElementById('giveaid-preloader');
        if (!preloader) return;

        // Check if preloader was already shown in this browser session
        if (sessionStorage.getItem('giveaid_preloader_shown') || preloader.style.display === 'none') {
            preloader.remove();
            return;
        }

        // Mark as shown immediately so login errors or form submissions never re-trigger it
        sessionStorage.setItem('giveaid_preloader_shown', 'true');

        const lottieBox = document.getElementById('preloader-lottie-container');
        if (!lottieBox) {
            preloader.remove();
            return;
        }

        let anim = null;
        if (typeof window.lottie !== 'undefined') {
            anim = window.lottie.loadAnimation({
                container: lottieBox,
                renderer: 'svg',
                loop: true,
                autoplay: true,
                path: '/animations/loading.json' // Active: Option 2 (Loading.json)
            });
        }

        let isHidden = false;
        function dismissPreloader() {
            if (isHidden) return;
            isHidden = true;
            preloader.classList.add('preloader-hidden');
            setTimeout(() => {
                if (anim) anim.destroy();
                preloader.remove();
            }, 700);
        }

        // Show during load + ensure 15 seconds entrance timing on refresh/open
        const MIN_DISPLAY_TIME = 15000; // 15 seconds
        const startTime = Date.now();

        function handlePageLoaded() {
            const elapsed = Date.now() - startTime;
            const remaining = Math.max(0, MIN_DISPLAY_TIME - elapsed);
            setTimeout(dismissPreloader, remaining);
        }

        if (document.readyState === 'complete') {
            handlePageLoaded();
        } else {
            window.addEventListener('load', handlePageLoaded);
        }

        // Safety fallback (16s)
        setTimeout(dismissPreloader, 16000);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initPreloader);
    } else {
        initPreloader();
    }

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
   Universal Scroll-Scrubber Engine — Multi-Page & Dynamic Badges
   --------------------------------------------------------- */
(function () {
    'use strict';

    function padNum(n, len) { return String(n).padStart(len, '0'); }

    function setupScrubber(track) {
        const canvas = track.querySelector('canvas');
        if (!canvas) return;

        const totalFrames = parseInt(track.dataset.totalFrames || '550', 10);
        const frameBase   = track.dataset.framesBase || '/frames/frame_';
        const frameExt    = track.dataset.frameExt || '.jpg';
        const pad         = 4;

        const badgeEl     = track.querySelector('#howWeHelpBadge');
        const headlineEl  = track.querySelector('#howWeHelpHeadline');
        const sublineEl   = track.querySelector('#howWeHelpSubline');

        const ctx    = canvas.getContext('2d');
        const images = new Array(totalFrames).fill(null);
        let currentFrame = 0;
        let targetFrame = 0;
        let displayedFrame = 0;
        let isAnimating = false;
        let rafId = null;

        function setCanvasSize() {
            canvas.width  = window.innerWidth;
            canvas.height = window.innerHeight;
        }
        setCanvasSize();
        window.addEventListener('resize', () => { 
            setCanvasSize(); 
            renderFrame(currentFrame); 
        });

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

        function updateBadges(progress) {
            if (!badgeEl) return;
            if (progress < 0.33) {
                badgeEl.innerHTML = '<i class="bi bi-laptop me-2"></i>Stage 1: Digital Donation';
                if (headlineEl) headlineEl.textContent = '1. A Contributor Initiates Aid';
                if (sublineEl) sublineEl.textContent = 'Donors contribute through our transparent, verified humanitarian ledger.';
            } else if (progress < 0.66) {
                badgeEl.innerHTML = '<i class="bi bi-box-seam-fill me-2"></i>Stage 2: Mobilization & Loading';
                if (headlineEl) headlineEl.textContent = '2. Volunteers Mobilize Fleets';
                if (sublineEl) sublineEl.textContent = 'Certified relief rations and emergency medical kits are packed into Give-AID transport trucks.';
            } else {
                badgeEl.innerHTML = '<i class="bi bi-geo-alt-fill me-2"></i>Stage 3: Ground Delivery';
                if (headlineEl) headlineEl.textContent = '3. Hands-On Field Distribution';
                if (sublineEl) sublineEl.textContent = 'Supplies arrive in rural zones, directly reaching families and children in need.';
            }
        }

        function updateLoop() {
            const diff = targetFrame - displayedFrame;
            if (Math.abs(diff) > 0.02) {
                displayedFrame += diff * 0.075;
                const idx = Math.min(Math.max(Math.round(displayedFrame), 0), totalFrames - 1);
                if (idx !== currentFrame) {
                    currentFrame = idx;
                    renderFrame(currentFrame);
                }
                rafId = requestAnimationFrame(updateLoop);
            } else {
                displayedFrame = targetFrame;
                const idx = Math.min(Math.max(Math.round(displayedFrame), 0), totalFrames - 1);
                if (idx !== currentFrame) {
                    currentFrame = idx;
                    renderFrame(currentFrame);
                }
                isAnimating = false;
            }
        }

        const header = document.querySelector('.site-header-sticky');

        function onScroll() {
            const rect     = track.getBoundingClientRect();
            const trackH   = track.offsetHeight;
            const viewH    = window.innerHeight;
            const totalScrollable = trackH - viewH;
            if (totalScrollable <= 0) return;

            const isInSection = (rect.top <= 60 && rect.bottom >= 80);
            if (header && isInSection) {
                header.classList.add('navbar-hidden-on-scrub');
            } else if (header) {
                const anyActive = Array.from(document.querySelectorAll('.scrub-track')).some(t => {
                    const r = t.getBoundingClientRect();
                    return r.top <= 60 && r.bottom >= 80;
                });
                if (!anyActive) header.classList.remove('navbar-hidden-on-scrub');
            }

            const progress = Math.min(Math.max(-rect.top / totalScrollable, 0), 1);
            targetFrame = progress * (totalFrames - 1);
            updateBadges(progress);

            if (!isAnimating) {
                isAnimating = true;
                rafId = requestAnimationFrame(updateLoop);
            }
        }

        window.addEventListener('scroll', onScroll, { passive: true });

        function loadImage(idx) {
            if (images[idx]) return;
            const img = new Image();
            img.onload = () => {
                images[idx] = img;
                if (idx === currentFrame || idx === 0) {
                    renderFrame(currentFrame);
                }
            };
            img.src = frameBase + padNum(idx + 1, pad) + frameExt;
        }

        for (let i = 0; i < Math.min(30, totalFrames); i++) loadImage(i);
        for (let i = 30; i < totalFrames; i += 5) loadImage(i);
        loadImage(totalFrames - 1);

        setTimeout(() => {
            for (let i = 0; i < totalFrames; i++) loadImage(i);
        }, 300);

        onScroll();
    }

    function initAllScrubbers() {
        document.querySelectorAll('.scrub-track').forEach(setupScrubber);
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initAllScrubbers);
    } else {
        initAllScrubbers();
    }
})();



/* ---------------------------------------------------------
   Custom Luxury Cursor Engine — Dot + Lagging Ring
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

        const hoverTargets = 'a, button, label, input, select, textarea, [role="button"], .btn, .nav-link, .card, .dropdown-item, .quick-chip-btn, .theme-toggle-btn';
        document.addEventListener('mouseover', (e) => {
            if (e.target && e.target.closest && e.target.closest(hoverTargets)) {
                document.body.classList.add('cursor-hover');
            }
        });
        document.addEventListener('mouseout', (e) => {
            if (e.target && e.target.closest && e.target.closest(hoverTargets)) {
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

/* ---------------------------------------------------------
   Hero Interactive Features (Word Cycler, Impact Calculator & 3D Tilt)
   --------------------------------------------------------- */
(function () {
    'use strict';

    function initHeroInteractions() {
        // 1. Kinetic Word Cycler
        const typewriterEl = document.getElementById('heroTypewriter');
        if (typewriterEl) {
            const phrases = [
                "Children's Education",
                "Emergency Relief",
                "Clean Water Access",
                "Frontline Healthcare",
                "Poverty Eradication",
                "Disaster Response"
            ];
            let phraseIdx = 0;
            setInterval(() => {
                phraseIdx = (phraseIdx + 1) % phrases.length;
                typewriterEl.style.opacity = '0';
                typewriterEl.style.transform = 'translateY(8px)';
                setTimeout(() => {
                    typewriterEl.textContent = phrases[phraseIdx];
                    typewriterEl.style.opacity = '1';
                    typewriterEl.style.transform = 'translateY(0)';
                }, 300);
            }, 3200);
        }

        // 2. Preset Donation Amount Switcher & Impact Calculator
        const presetBtns  = document.querySelectorAll('.hero-preset-btn');
        const customInput = document.getElementById('HeroCustomAmount');
        const impactText  = document.getElementById('heroImpactText');

        function getImpactMessage(amount) {
            const num = parseFloat(amount) || 0;
            if (num < 30) return "Provides 1 week of clean drinking water for a child";
            if (num < 75) return "Feeds an entire displaced family of 4 for 2 weeks";
            if (num < 175) return "Supplies emergency medical care kits & antibiotics";
            if (num < 350) return "Funds child literacy supplies & tuition for 6 months";
            return "Equips a field shelter and emergency sanitation station";
        }

        presetBtns.forEach(btn => {
            btn.addEventListener('click', function () {
                presetBtns.forEach(b => b.classList.remove('active'));
                this.classList.add('active');
                const amt = this.getAttribute('data-amount');
                const impact = this.getAttribute('data-impact') || getImpactMessage(amt);
                if (customInput && amt) customInput.value = amt;
                if (impactText) impactText.textContent = impact;
            });
        });

        if (customInput) {
            customInput.addEventListener('input', function () {
                const val = this.value;
                let matched = false;
                presetBtns.forEach(btn => {
                    if (btn.getAttribute('data-amount') === val) {
                        btn.classList.add('active');
                        matched = true;
                    } else {
                        btn.classList.remove('active');
                    }
                });
                if (impactText) impactText.textContent = getImpactMessage(val);
            });
        }

        // 3. 3D Tilt Physics for Hero Spotlight & Luxury Cards
        const tiltElements = document.querySelectorAll('.card-tiltable, #heroSpotlightCard');
        tiltElements.forEach(card => {
            card.addEventListener('mousemove', (e) => {
                const rect = card.getBoundingClientRect();
                const x = e.clientX - rect.left;
                const y = e.clientY - rect.top;
                const centerX = rect.width / 2;
                const centerY = rect.height / 2;
                const rotateX = ((y - centerY) / centerY) * -6;
                const rotateY = ((x - centerX) / centerX) * 6;
                card.style.transform = `perspective(1000px) rotateX(${rotateX}deg) rotateY(${rotateY}deg) translateY(-6px)`;
            });

            card.addEventListener('mouseleave', () => {
                card.style.transform = '';
            });
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initHeroInteractions);
    } else {
        initHeroInteractions();
    }
})();

/* ---------------------------------------------------------
   Animated Counter Numbers & Scroll Reveal Engine
   --------------------------------------------------------- */
(function () {
    'use strict';

    function animateCounter(el) {
        const targetVal = parseFloat(el.getAttribute('data-counter')) || 0;
        const prefix    = el.getAttribute('data-counter-prefix') || '';
        const suffix    = el.getAttribute('data-counter-suffix') || '';
        const duration  = 1800; // ms
        const startTime = performance.now();

        function updateNumber(now) {
            const elapsed  = now - startTime;
            const progress = Math.min(elapsed / duration, 1);
            // Ease out expo
            const easeVal  = progress === 1 ? 1 : 1 - Math.pow(2, -10 * progress);
            const current  = Math.floor(easeVal * targetVal);

            el.textContent = `${prefix}${current.toLocaleString()}${suffix}`;

            if (progress < 1) {
                requestAnimationFrame(updateNumber);
            } else {
                el.textContent = `${prefix}${Math.floor(targetVal).toLocaleString()}${suffix}`;
            }
        }

        requestAnimationFrame(updateNumber);
    }

    // ---------------------------------------------------------
    // 14. Give-AID AI Assistant & Live Support Chatbot Engine
    // ---------------------------------------------------------
    function initChatbot() {
        const toggleBtn = document.getElementById('chatbot-toggle-btn');
        const chatWindow = document.getElementById('chatbot-window');
        const closeBtn = document.getElementById('chatbot-close-btn');
        const clearBtn = document.getElementById('chatbot-clear-btn');
        const chatForm = document.getElementById('chatbot-form');
        const inputField = document.getElementById('chatbot-input-field');
        const messagesBody = document.getElementById('chatbot-messages-body');
        const typingIndicator = document.getElementById('chatbot-typing-indicator');
        const iconOpen = document.querySelector('.chatbot-icon-open');
        const iconClose = document.querySelector('.chatbot-icon-close');

        if (!toggleBtn || !chatWindow || !chatForm) return;

        let isOpen = false;

        function setChatState(open) {
            isOpen = open;
            if (isOpen) {
                chatWindow.style.display = 'flex';
                if (iconOpen) iconOpen.style.display = 'none';
                if (iconClose) iconClose.style.display = 'block';
                if (inputField) setTimeout(() => inputField.focus(), 250);
            } else {
                chatWindow.style.display = 'none';
                if (iconOpen) iconOpen.style.display = 'block';
                if (iconClose) iconClose.style.display = 'none';
            }
        }

        toggleBtn.addEventListener('click', (e) => {
            e.stopPropagation();
            setChatState(!isOpen);
        });

        if (closeBtn) {
            closeBtn.addEventListener('click', (e) => {
                e.stopPropagation();
                setChatState(false);
            });
        }

        function scrollToBottom() {
            if (messagesBody) {
                messagesBody.scrollTop = messagesBody.scrollHeight;
            }
        }

        function appendUserMessage(text) {
            const div = document.createElement('div');
            div.className = 'chat-msg chat-msg-user';
            div.innerHTML = `
                <div class="chat-avatar-sm" style="background-color: var(--brand-accent);">
                    <i class="bi bi-person-fill"></i>
                </div>
                <div class="chat-bubble-user">
                    <p class="mb-0">${escapeHtml(text)}</p>
                </div>
            `;
            messagesBody.appendChild(div);
            scrollToBottom();
        }

        function appendBotMessage(html) {
            const div = document.createElement('div');
            div.className = 'chat-msg chat-msg-bot';
            div.innerHTML = `
                <div class="chat-avatar-sm">
                    <i class="bi bi-robot"></i>
                </div>
                <div class="chat-bubble-bot">
                    ${html}
                </div>
            `;
            messagesBody.appendChild(div);
            scrollToBottom();
        }

        function escapeHtml(str) {
            return String(str)
                .replace(/&/g, '&amp;')
                .replace(/</g, '&lt;')
                .replace(/>/g, '&gt;')
                .replace(/"/g, '&quot;');
        }

        // Intelligent Knowledge Base Matcher
        function generateBotResponse(rawQuery) {
            const q = rawQuery.toLowerCase().trim();

            if (q.includes('ticket') || q.includes('query') || q.includes('support') || q.includes('human') || q.includes('agent') || q.includes('help team') || q.includes('problem') || q.includes('complaint')) {
                return `
                    <p class="mb-1 fw-bold text-main"><i class="bi bi-headset text-warning me-1"></i> Give-AID Support Desk</p>
                    <p class="small text-muted mb-2">You can raise a direct query or support ticket with our administrative team anytime. Track ticket progress in real-time:</p>
                    <div class="d-flex flex-wrap gap-2">
                        <a href="/User/MyQueries" class="chat-ticket-link"><i class="bi bi-ticket-detailed-fill"></i> Open Support Ticket &rarr;</a>
                        <a href="/Home/Contact" class="chat-action-link"><i class="bi bi-envelope-fill"></i> Contact Page</a>
                    </div>
                `;
            }

            if (q.includes('100%') || q.includes('direct') || q.includes('disbursal') || q.includes('fee') || q.includes('overhead')) {
                return `
                    <p class="mb-1 fw-bold text-main"><i class="bi bi-shield-fill-check text-success me-1"></i> 100% Direct Disbursal</p>
                    <p class="small text-muted mb-2">We guarantee that 100% of your tax-deductible contribution goes straight to verified frontline relief operations with <strong>zero platform deductions</strong>.</p>
                    <a href="/Donate" class="chat-action-link"><i class="bi bi-heart-fill"></i> View Welfare Causes &rarr;</a>
                `;
            }

            if (q.includes('donate') || q.includes('give') || q.includes('payment') || q.includes('card') || q.includes('money') || q.includes('fund')) {
                return `
                    <p class="mb-1 fw-bold text-main"><i class="bi bi-heart-fill text-danger me-1"></i> Secure Contribution Portal</p>
                    <p class="small text-muted mb-2">You can donate using preset amounts ($25, $50, $100, $250, $500) or enter a custom amount. We accept Credit and Debit cards via 256-bit SSL encryption.</p>
                    <a href="/Donate" class="chat-action-link"><i class="bi bi-arrow-right-circle-fill"></i> Go to Donation Page &rarr;</a>
                `;
            }

            if (q.includes('tax') || q.includes('receipt') || q.includes('invoice') || q.includes('501') || q.includes('deductible') || q.includes('pdf')) {
                return `
                    <p class="mb-1 fw-bold text-main"><i class="bi bi-file-earmark-pdf-fill text-warning me-1"></i> 501(c)(3) Tax Deductibility</p>
                    <p class="small text-muted mb-2">All donations are 501(c)(3) tax deductible. An official PDF tax receipt is automatically generated and available immediately under your account ledger.</p>
                    <a href="/User/MyDonations" class="chat-action-link"><i class="bi bi-file-earmark-check-fill"></i> My Receipts &rarr;</a>
                `;
            }

            if (q.includes('programme') || q.includes('program') || q.includes('volunteer') || q.includes('drive') || q.includes('event') || q.includes('register') || q.includes('spots')) {
                return `
                    <p class="mb-1 fw-bold text-main"><i class="bi bi-compass-fill text-primary me-1"></i> Volunteer &amp; Welfare Drives</p>
                    <p class="small text-muted mb-2">Explore active emergency food distribution, medical clinics, and education workshops. You can view real-time remaining spots and enroll in seconds.</p>
                    <a href="/Programmes" class="chat-action-link"><i class="bi bi-calendar3-event-fill"></i> Browse All Drives &rarr;</a>
                `;
            }

            if (q.includes('ngo') || q.includes('partner') || q.includes('organization') || q.includes('charity')) {
                return `
                    <p class="mb-1 fw-bold text-main"><i class="bi bi-building-check text-primary me-1"></i> Accredited NGO Partners</p>
                    <p class="small text-muted mb-2">Give-AID unites over 140+ accredited humanitarian organizations. Every NGO partner undergoes strict compliance and financial transparency audits.</p>
                    <a href="/Home/NGOs" class="chat-action-link"><i class="bi bi-arrow-up-right-circle-fill"></i> View NGO Directory &rarr;</a>
                `;
            }

            if (q.includes('account') || q.includes('login') || q.includes('signup') || q.includes('register') || q.includes('profile')) {
                return `
                    <p class="mb-1 fw-bold text-main"><i class="bi bi-person-circle text-primary me-1"></i> Member Dashboard</p>
                    <p class="small text-muted mb-2">Manage your contributions, track registered volunteer drives, view your lifetime impact metrics, and open support tickets.</p>
                    <a href="/User/Dashboard" class="chat-action-link"><i class="bi bi-speedometer2"></i> Open Dashboard &rarr;</a>
                `;
            }

            // Fallback response
            return `
                <p class="mb-1 fw-semibold text-main">Thank you for your question!</p>
                <p class="small text-muted mb-2">I am continually learning about Give-AID's welfare initiatives. You can explore our causes or speak with our human support team directly:</p>
                <div class="d-flex flex-wrap gap-2">
                    <a href="/User/MyQueries" class="chat-ticket-link"><i class="bi bi-ticket-detailed-fill"></i> Open Support Ticket &rarr;</a>
                    <a href="/Donate" class="chat-action-link"><i class="bi bi-heart-fill"></i> Donate Now &rarr;</a>
                </div>
            `;
        }

        function handleSendMessage(text) {
            if (!text || !text.trim()) return;
            appendUserMessage(text);
            if (inputField) inputField.value = '';

            // Show Typing Indicator
            if (typingIndicator) {
                typingIndicator.style.display = 'flex';
                scrollToBottom();
            }

            // Simulated AI processing time (350ms)
            setTimeout(() => {
                if (typingIndicator) typingIndicator.style.display = 'none';
                const botReply = generateBotResponse(text);
                appendBotMessage(botReply);
            }, 380);
        }

        // Form Submit
        chatForm.addEventListener('submit', (e) => {
            e.preventDefault();
            const text = inputField.value.trim();
            handleSendMessage(text);
        });

        // Quick Suggestion Chips Click
        document.addEventListener('click', (e) => {
            const chip = e.target.closest('.quick-chip-btn');
            if (chip) {
                const query = chip.getAttribute('data-query');
                if (query) {
                    handleSendMessage(query);
                }
            }
        });

        // Clear Chat Conversation
        if (clearBtn) {
            clearBtn.addEventListener('click', () => {
                if (messagesBody) {
                    messagesBody.innerHTML = `
                        <div class="chat-msg chat-msg-bot">
                            <div class="chat-avatar-sm">
                                <i class="bi bi-robot"></i>
                            </div>
                            <div class="chat-bubble-bot">
                                <p class="mb-1 fw-semibold">👋 Welcome to Give-AID!</p>
                                <p class="mb-2 small">Conversation cleared. How can I assist you with donations, volunteer drives, or support?</p>
                                <div class="chatbot-quick-chips mt-2">
                                    <button type="button" class="quick-chip-btn" data-query="How does 100% direct aid work?">✨ 100% Direct Disbursal</button>
                                    <button type="button" class="quick-chip-btn" data-query="How do I donate to a cause?">❤️ How to Donate</button>
                                    <button type="button" class="quick-chip-btn" data-query="How can I register for a volunteer programme?">📅 Volunteer Drives</button>
                                    <button type="button" class="quick-chip-btn" data-query="I want to open a support ticket">🎫 Open Support Ticket</button>
                                </div>
                            </div>
                        </div>
                    `;
                }
            });
        }
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', () => {
            initChatbot();
        });
    } else {
        initChatbot();
    }
})();
