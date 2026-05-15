// =============================================
// NeoShop AI - Main JavaScript
// =============================================

// ---- Toast Notifications ----
function showToast(message, type = 'info') {
    const container = document.getElementById('toastContainer');
    if (!container) return;
    const toast = document.createElement('div');
    toast.className = `toast-msg ${type}`;
    const icons = { success: '✅', error: '❌', info: 'ℹ️', warning: '⚠️' };
    toast.innerHTML = `<span style="margin-right:0.5rem;">${icons[type] || 'ℹ️'}</span>${message}`;
    container.appendChild(toast);
    setTimeout(() => toast.remove(), 3800);
}

// ---- Auth helpers ----
// The server sets a meta tag we can read, OR we check if the user nav link exists
function isLoggedIn() {
    return document.querySelector('meta[name="user-logged-in"]')?.content === 'true'
        || document.getElementById('userNavLink') !== null;
}

function showLoginPrompt(action = 'continue') {
    // Remove existing modal if any
    document.getElementById('loginPromptModal')?.remove();

    const modal = document.createElement('div');
    modal.id = 'loginPromptModal';
    modal.style.cssText = `
        position:fixed;inset:0;z-index:9998;
        display:flex;align-items:center;justify-content:center;
        background:rgba(0,0,0,0.7);backdrop-filter:blur(6px);
        animation:fadeIn 0.2s ease;
    `;
    modal.innerHTML = `
        <div style="
            background:var(--bg-secondary);
            border:1px solid var(--border-color);
            border-radius:20px;
            padding:2.5rem;
            max-width:420px;
            width:90%;
            text-align:center;
            box-shadow:0 30px 60px rgba(0,0,0,0.5);
            animation:slideUp 0.3s ease;
            position:relative;
        ">
            <button onclick="document.getElementById('loginPromptModal').remove()"
                style="position:absolute;top:1rem;right:1rem;background:none;border:none;
                       color:var(--text-muted);font-size:1.2rem;cursor:pointer;line-height:1;">✕</button>
            <div style="font-size:3rem;margin-bottom:1rem;">🔐</div>
            <h3 style="font-weight:800;margin-bottom:0.5rem;color:var(--text-primary);">Login Required</h3>
            <p style="color:var(--text-secondary);margin-bottom:2rem;font-size:0.95rem;">
                You need to be logged in to ${action}.<br>
                Join NeoShop AI for free!
            </p>
            <div style="display:flex;gap:0.75rem;justify-content:center;flex-wrap:wrap;">
                <a href="/Auth/Login?returnUrl=${encodeURIComponent(window.location.pathname)}"
                   class="btn btn-primary ripple-btn"
                   style="padding:0.75rem 1.75rem;font-size:0.95rem;text-decoration:none;">
                    <i class="fa-solid fa-right-to-bracket" style="margin-right:0.4rem;"></i>Login
                </a>
                <a href="/Auth/Register"
                   class="btn btn-outline"
                   style="padding:0.75rem 1.75rem;font-size:0.95rem;text-decoration:none;">
                    <i class="fa-solid fa-user-plus" style="margin-right:0.4rem;"></i>Sign Up Free
                </a>
            </div>
        </div>
    `;
    document.body.appendChild(modal);
    // Close on backdrop click
    modal.addEventListener('click', e => { if (e.target === modal) modal.remove(); });
    // Close on Escape
    const escHandler = e => { if (e.key === 'Escape') { modal.remove(); document.removeEventListener('keydown', escHandler); } };
    document.addEventListener('keydown', escHandler);
}

// ---- Cart State ----
let cartItems = [];

// ---- Cart Drawer ----
function openCart() {
    document.getElementById('cartOverlay')?.classList.add('open');
    document.getElementById('cartDrawer')?.classList.add('open');
    document.body.style.overflow = 'hidden';
    loadCartDrawer();
}
function closeCart() {
    document.getElementById('cartOverlay')?.classList.remove('open');
    document.getElementById('cartDrawer')?.classList.remove('open');
    document.body.style.overflow = '';
}

document.addEventListener('DOMContentLoaded', () => {
    document.getElementById('cartToggle')?.addEventListener('click', () => {
        if (!isLoggedIn()) { showLoginPrompt('view your cart'); return; }
        openCart();
    });
    document.getElementById('cartClose')?.addEventListener('click', closeCart);
    document.getElementById('cartOverlay')?.addEventListener('click', closeCart);
    updateCartBadge();
    initScrollReveal();
    initRippleButtons();
    initNavSearch();
});

// ---- Load Cart Drawer Content ----
async function loadCartDrawer() {
    try {
        const res = await fetch('/Cart/DrawerData');
        if (!res.ok) return;
        const data = await res.json();
        renderCartDrawer(data);
    } catch (e) {
        console.error('Cart load error', e);
    }
}

function renderCartDrawer(data) {
    const body = document.getElementById('cartDrawerBody');
    const footer = document.getElementById('cartDrawerFooter');
    if (!body) return;

    if (!data.items || data.items.length === 0) {
        body.innerHTML = `
            <div style="text-align:center;padding:3rem 1rem;color:var(--text-muted);">
                <i class="fa-solid fa-bag-shopping" style="font-size:3rem;margin-bottom:1rem;opacity:0.3;display:block;"></i>
                <p>Your cart is empty</p>
                <a href="/Product" class="btn btn-primary mt-3" style="font-size:0.9rem;">Start Shopping</a>
            </div>`;
        if (footer) footer.style.display = 'none';
        return;
    }

    body.innerHTML = data.items.map(item => `
        <div class="cart-item-row" id="cart-item-${item.productID}">
            <img src="${item.imageURL || '/img/placeholder.jpg'}" class="cart-item-img" alt="${item.name}" onerror="this.src='/img/placeholder.jpg'">
            <div style="flex:1;min-width:0;">
                <div style="font-weight:600;font-size:0.9rem;white-space:nowrap;overflow:hidden;text-overflow:ellipsis;">${item.name}</div>
                <div style="color:var(--accent);font-weight:700;margin:0.25rem 0;">$${item.price.toFixed(2)}</div>
                <div style="display:flex;align-items:center;gap:0.5rem;margin-top:0.5rem;">
                    <button class="qty-btn" onclick="updateCartQty(${item.productID}, ${item.quantity - 1})">−</button>
                    <span style="font-weight:600;min-width:20px;text-align:center;">${item.quantity}</span>
                    <button class="qty-btn" onclick="updateCartQty(${item.productID}, ${item.quantity + 1})">+</button>
                    <button class="btn-danger-sm ms-auto" onclick="removeFromCart(${item.productID})">
                        <i class="fa-solid fa-trash-can"></i>
                    </button>
                </div>
            </div>
        </div>`).join('');

    if (footer) {
        footer.style.display = 'block';
        document.getElementById('drawerSubtotal').textContent = '$' + data.subtotal.toFixed(2);
        document.getElementById('drawerTax').textContent = '$' + data.tax.toFixed(2);
        document.getElementById('drawerTotal').textContent = '$' + data.total.toFixed(2);
    }
}

// ---- Add to Cart ----
async function addToCart(productId, quantity = 1, btn = null) {
    // Check login first
    if (!isLoggedIn()) { showLoginPrompt('add this item to cart'); return; }

    if (btn) {
        btn.disabled = true;
        const orig = btn.innerHTML;
        btn.innerHTML = '<span class="spinner" style="width:18px;height:18px;border-width:2px;display:inline-block;vertical-align:middle;"></span>';
        setTimeout(() => { btn.disabled = false; btn.innerHTML = orig; }, 1500);
    }

    try {
        const res = await fetch('/Cart/Add', {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
            body: `productId=${productId}&quantity=${quantity}`
        });
        const data = await res.json();
        if (res.status === 401 || data.requireLogin) { showLoginPrompt('add items to cart'); return; }
        if (data.success) {
            updateCartBadgeCount(data.cartCount);
            showToast(data.message, 'success');
            if (document.getElementById('cartDrawer')?.classList.contains('open'))
                loadCartDrawer();
        } else {
            showToast(data.message, 'error');
        }
    } catch (e) {
        showToast('Failed to add to cart', 'error');
    }
}

// ---- Update Cart Quantity ----
async function updateCartQty(productId, quantity) {
    try {
        const res = await fetch('/Cart/Update', {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
            body: `productId=${productId}&quantity=${quantity}`
        });
        const data = await res.json();
        if (data.success) {
            updateCartBadgeCount(data.cartCount);
            loadCartDrawer();
        }
    } catch (e) { console.error(e); }
}

// ---- Remove from Cart ----
async function removeFromCart(productId) {
    try {
        const res = await fetch('/Cart/Remove', {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
            body: `productId=${productId}`
        });
        const data = await res.json();
        if (data.success) {
            updateCartBadgeCount(data.cartCount);
            loadCartDrawer();
            showToast('Item removed from cart', 'info');
        }
    } catch (e) { console.error(e); }
}

// ---- Cart Badge ----
async function updateCartBadge() {
    try {
        const res = await fetch('/Cart/Count');
        const data = await res.json();
        updateCartBadgeCount(data.count);
    } catch (e) {}
}

function updateCartBadgeCount(count) {
    const badge = document.getElementById('cartBadge');
    if (!badge) return;
    badge.textContent = count;
    badge.style.display = count > 0 ? 'flex' : 'none';
    badge.classList.remove('cart-badge-pop');
    void badge.offsetWidth;
    if (count > 0) badge.classList.add('cart-badge-pop');
}

// ---- Scroll Reveal ----
function initScrollReveal() {
    const observer = new IntersectionObserver((entries) => {
        entries.forEach(e => { if (e.isIntersecting) { e.target.classList.add('visible'); } });
    }, { threshold: 0.1 });
    document.querySelectorAll('.reveal').forEach(el => observer.observe(el));
}

// ---- Ripple Effect ----
function initRippleButtons() {
    document.querySelectorAll('.ripple-btn').forEach(btn => {
        btn.addEventListener('click', function(e) {
            const ripple = document.createElement('span');
            ripple.className = 'ripple';
            const rect = this.getBoundingClientRect();
            const size = Math.max(rect.width, rect.height);
            ripple.style.cssText = `width:${size}px;height:${size}px;left:${e.clientX-rect.left-size/2}px;top:${e.clientY-rect.top-size/2}px;`;
            this.appendChild(ripple);
            setTimeout(() => ripple.remove(), 700);
        });
    });
}

// ---- Live Search ----
function initNavSearch() {
    const input = document.getElementById('navSearch');
    const suggestions = document.getElementById('searchSuggestions');
    if (!input || !suggestions) return;

    let debounceTimer;
    input.addEventListener('input', () => {
        clearTimeout(debounceTimer);
        const q = input.value.trim();
        if (q.length < 2) { suggestions.classList.remove('show'); return; }
        debounceTimer = setTimeout(async () => {
            try {
                const res = await fetch(`/Home/LiveSearch?q=${encodeURIComponent(q)}`);
                const data = await res.json();
                if (data.length === 0) { suggestions.classList.remove('show'); return; }
                suggestions.innerHTML = data.map(p => `
                    <div class="search-suggestion-item" onclick="window.location='/Product/Detail/${p.productID}'">
                        <img src="${p.imageURL || '/img/placeholder.jpg'}" alt="${p.name}" onerror="this.src='/img/placeholder.jpg'">
                        <div>
                            <div style="font-weight:600;font-size:0.9rem;">${p.name}</div>
                            <div style="color:var(--text-muted);font-size:0.78rem;">${p.category} · ${p.price}</div>
                        </div>
                    </div>`).join('');
                suggestions.classList.add('show');
            } catch (e) {}
        }, 300);
    });

    document.addEventListener('click', e => {
        if (!input.contains(e.target) && !suggestions.contains(e.target))
            suggestions.classList.remove('show');
    });

    input.addEventListener('keydown', e => {
        if (e.key === 'Enter' && input.value.trim())
            window.location = `/Product?q=${encodeURIComponent(input.value.trim())}`;
    });
}

// ---- Wishlist Toggle ----
async function toggleWishlist(productId, btn) {
    if (!isLoggedIn()) { showLoginPrompt('manage your wishlist'); return; }
    try {
        const res = await fetch('/Product/ToggleWishlist', {
            method: 'POST',
            headers: { 'Content-Type': 'application/x-www-form-urlencoded' },
            body: `productId=${productId}`
        });
        const data = await res.json();
        if (res.status === 401 || data.requireLogin) { showLoginPrompt('manage your wishlist'); return; }
        if (data.success) {
            btn.classList.toggle('active', data.inWishlist);
            showToast(data.inWishlist ? 'Added to wishlist ❤️' : 'Removed from wishlist', data.inWishlist ? 'success' : 'info');
        } else {
            showToast(data.message, 'error');
        }
    } catch (e) { showToast('Error updating wishlist', 'error'); }
}

// =============================================
// THEME SWITCHER
// =============================================
(function initTheme() {
    const saved = localStorage.getItem('neoshop-theme') || 'dark';
    applyTheme(saved);
})();

function applyTheme(theme) {
    document.documentElement.setAttribute('data-theme', theme);
    localStorage.setItem('neoshop-theme', theme);
    // Mark active button
    document.querySelectorAll('.theme-btn').forEach(btn => {
        btn.classList.toggle('active', btn.dataset.theme === theme);
    });
}

document.addEventListener('DOMContentLoaded', () => {
    // Re-apply saved theme after DOM ready (for button active states)
    const saved = localStorage.getItem('neoshop-theme') || 'dark';
    applyTheme(saved);

    // Theme panel toggle
    const toggle = document.getElementById('themeToggle');
    const panel  = document.getElementById('themePanel');

    toggle?.addEventListener('click', (e) => {
        e.stopPropagation();
        panel?.classList.toggle('open');
    });

    document.addEventListener('click', (e) => {
        if (!panel?.contains(e.target) && e.target !== toggle)
            panel?.classList.remove('open');
    });

    // Theme buttons
    document.querySelectorAll('.theme-btn').forEach(btn => {
        btn.addEventListener('click', () => {
            applyTheme(btn.dataset.theme);
            panel?.classList.remove('open');
            showToast(`Theme changed to ${btn.dataset.theme}`, 'success');
        });
    });
});
