// ==========================================================================
// DIRECTBITE FRONTEND ENGINE
// Cohesive client-side controller for Customer portal & Admin panel.
// Uses Fetch API & WebSockets.
// ==========================================================================

// Müşteri cihazı açıldığında doğrudan ana omurgaya (Gateway/Tracker) bağlanacak.
// Geliştirme ortamında localhost veya cihazın kendi sunucusu kabul edilir.
// Prodüksiyonda burası "api.directbite.app" gibi sabit bir Tracker adresi olacaktır.
const TRACKER_HOST = window.location.hostname || "localhost";
const TRACKER_BASE = `http://${TRACKER_HOST}:5050`;

function getNodeApiBase(node) {
    if (!node) return TRACKER_BASE;
    // If it's an ngrok or public domain, use https and no port
    if (node.host.includes('.ngrok') || node.host.includes('.app')) {
        return `https://${node.host}`;
    }
    
    // DEMO FIX: Ağ içi testlerde Gateway 'localhost' olarak kaydetmişse,
    // ve müşteri telefondan (LAN IP ile) bağlanıyorsa localhost'u ezip LAN IP'ye çevir.
    let targetHost = node.host;
    if (targetHost === 'localhost' && window.location.hostname !== 'localhost') {
        targetHost = window.location.hostname;
    }

    return `http://${targetHost}:${node.port || 5050}`;
}

function getNodeWsBase(node) {
    if (!node) return `ws://${TRACKER_HOST}:5050`;
    if (node.host.includes('.ngrok') || node.host.includes('.app')) {
        return `wss://${node.host}`;
    }
    
    let targetHost = node.host;
    if (targetHost === 'localhost' && window.location.hostname !== 'localhost') {
        targetHost = window.location.hostname;
    }
    
    return `ws://${targetHost}:${node.port || 5050}`;
}

// Global Application State
const state = {
    nodes: [],
    selectedNode: null,
    categories: [],
    products: [],
    cart: JSON.parse(localStorage.getItem('directbite_cart')) || [], 
    cartNodeId: localStorage.getItem('directbite_cart_node') || null,
    activeTrackingOrderId: localStorage.getItem('directbite_active_order') || null,
    activeTrackingNodeStr: localStorage.getItem('directbite_active_node') || null,
    activeOrderDetails: JSON.parse(localStorage.getItem('directbite_active_details')) || null,
    pastOrders: JSON.parse(localStorage.getItem('directbite_past_orders')) || [],
    trackingSocket: null
};

// Document Elements
const el = {
    toastContainer: document.getElementById('toast-container'),
    currentLocation: document.getElementById('current-location'),
    
    // Tabs
    tabDiscover: document.getElementById('tab-discover'),
    tabMenu: document.getElementById('tab-menu'),
    tabCart: document.getElementById('tab-cart'),
    tabTracker: document.getElementById('tab-tracker'),

    // Nav Buttons
    navDiscover: document.getElementById('nav-btn-discover'),
    navCart: document.getElementById('nav-btn-cart'),
    navTracker: document.getElementById('nav-btn-tracker'),
    cartBadge: document.getElementById('cart-badge'),

    // Discover Tab
    nodeList: document.getElementById('node-list'),
    
    // Menu Tab
    activeRestaurantName: document.getElementById('active-restaurant-name'),
    activeRestaurantDesc: document.getElementById('active-restaurant-desc'),
    activeCuisine: document.getElementById('active-cuisine'),
    menuCategories: document.getElementById('menu-categories'),
    productsGrid: document.getElementById('products-grid'),
    
    // Cart Tab
    cartItems: document.getElementById('cart-items'),
    checkoutSection: document.getElementById('checkout-section'),
    cartSubtotal: document.getElementById('cart-subtotal'),
    cartTotal: document.getElementById('cart-total'),
    btnCheckout: document.getElementById('btn-checkout'),
    custName: document.getElementById('cust-name'),
    custPhone: document.getElementById('cust-phone'),
    custAddress: document.getElementById('cust-address'),
    
    // Tracker Tab
    trackerContainer: document.getElementById('tracker-container'),
    noActiveOrder: document.getElementById('no-active-order'),
    trackOrderId: document.getElementById('track-order-id'),
    trackerStatusTitle: document.getElementById('tracker-status-title'),
    trackerStatusDesc: document.getElementById('tracker-status-desc'),
    trackerTime: document.getElementById('tracker-time'),
    pastOrdersList: document.getElementById('past-orders-list')
};

// Start the App
window.addEventListener('DOMContentLoaded', async () => {
    try {
        await init();
    } catch (e) {
        document.getElementById('node-list').innerHTML = `<div style="color:red; padding:20px;"><b>INIT ERROR:</b> ${e.message}<br/>${e.stack}</div>`;
    }
});

window.onerror = function(msg, url, lineNo, columnNo, error) {
    const list = document.getElementById('node-list');
    if(list) list.innerHTML = `<div style="color:red; padding:20px;"><b>GLOBAL ERROR:</b> ${msg}<br/>Line: ${lineNo}</div>`;
    return false;
};

// Initialization
async function init() {
    checkCustomerProfile();
    showToast(`Bağlanılıyor...`, "fa-network-wired");
    
    // Load cart from storage
    updateCartUI();
    renderPastOrders();

    // Sadece Tracker'dan Node'ları çek (Sıfır Depolama / Ephemeral)
    await refreshNodes();
    
    // Aktif bekleyen sipariş varsa (Order Recovery)
    if (state.activeTrackingOrderId && state.activeTrackingNodeStr) {
        try {
            const node = JSON.parse(state.activeTrackingNodeStr);
            state.selectedNode = node;
            startOrderTracking(state.activeTrackingOrderId, false);
            showToast("Mevcut siparişiniz kurtarıldı.", "fa-rotate-right");
        } catch (e) {
            console.error("Order recovery failed", e);
        }
    } else if (state.nodes.length > 0) {
        selectNode(state.nodes[0]);
    }
    
    // Auto-refresh nodes every 5 seconds if on discover tab
    setInterval(() => {
        if (document.getElementById('tab-discover').classList.contains('active')) {
            refreshNodes();
        }
    }, 5000);
}

// ==========================================================================
// CUSTOMER PROFILE (ONBOARDING)
// ==========================================================================

function checkCustomerProfile() {
    const profileJson = localStorage.getItem('directbite_customer_profile');
    if (!profileJson) {
        document.getElementById('customerOnboardingModal').classList.remove('hidden');
    } else {
        const p = JSON.parse(profileJson);
        if (el.custName) el.custName.value = p.name || '';
        if (el.custPhone) el.custPhone.value = p.phone || '';
        if (el.custAddress) el.custAddress.value = p.address || '';
    }
}

window.saveCustomerProfile = () => {
    const name = document.getElementById('custNameInput').value.trim();
    const phone = document.getElementById('custPhoneInput').value.trim();
    const address = document.getElementById('custAddressInput').value.trim();

    if (!name || !phone || !address) {
        alert("Lütfen tüm alanları doldurun.");
        return;
    }

    const profile = { name, phone, address };
    localStorage.setItem('directbite_customer_profile', JSON.stringify(profile));
    
    if (el.custName) el.custName.value = name;
    if (el.custPhone) el.custPhone.value = phone;
    if (el.custAddress) el.custAddress.value = address;
    
    document.getElementById('customerOnboardingModal').classList.add('hidden');
    showToast("Profil kaydedildi. Restoranlar aranıyor...", "fa-user-check");
    refreshNodes();
};

// ==========================================================================
// MOBILE NAVIGATION (TABS)
// ==========================================================================

window.switchTab = (tabId) => {
    // Hide all tabs
    el.tabDiscover.classList.add('hidden');
    el.tabMenu.classList.add('hidden');
    el.tabCart.classList.add('hidden');
    el.tabTracker.classList.add('hidden');

    // Remove active from nav buttons
    el.navDiscover.classList.remove('active');
    el.navCart.classList.remove('active');
    el.navTracker.classList.remove('active');

    // Show selected
    if (tabId === 'discover') {
        el.tabDiscover.classList.remove('hidden');
        el.navDiscover.classList.add('active');
    } else if (tabId === 'menu') {
        el.tabMenu.classList.remove('hidden');
        // Keep discover nav active to show we're in the explore flow
        el.navDiscover.classList.add('active');
    } else if (tabId === 'cart') {
        el.tabCart.classList.remove('hidden');
        el.navCart.classList.add('active');
    } else if (tabId === 'tracker') {
        el.tabTracker.classList.remove('hidden');
        el.navTracker.classList.add('active');
    }
};

// ==========================================================================
// DATA RETRIEVAL (REST CLIENTS)
// ==========================================================================

async function loadCatalogData() {
    if (!state.selectedNode) return;
    const nodeApi = getNodeApiBase(state.selectedNode);
    try {
        const [catsRes, prodsRes] = await Promise.all([
            fetch(`${nodeApi}/api/categories`),
            fetch(`${nodeApi}/api/products`)
        ]);

        if (catsRes.ok && prodsRes.ok) {
            const rawCategories = await catsRes.json();
            const rawProducts = await prodsRes.json();
            state.categories = rawCategories.filter(c => c !== null);
            state.products = rawProducts.filter(p => p !== null);
            renderCategoryTabs();
            renderCatalog();
        } else {
            console.error("Catalog fetch failed");
        }
    } catch (err) {
        console.error("Error loading catalog data:", err);
    }
}

async function refreshNodes() {
    try {
        const res = await fetch(`${TRACKER_BASE}/api/discovery/nodes`);
        if (res.ok) {
            state.nodes = await res.json();
            renderNodes();
        } else {
            showToast("Ağ hatası: " + res.status, "fa-triangle-exclamation");
        }
    } catch (err) {
        console.warn("Could not reach discovery node registry. Running offline catalog.");
        el.nodeList.innerHTML = `<div class="empty-state"><i class="fa-solid fa-triangle-exclamation"></i><p>Ağa ulaşılamıyor. Çevrimdışı.</p></div>`;
    }
}

// ==========================================================================
// RENDER CUSTOMER VIEWS
// ==========================================================================

function renderNodes() {
    if (state.nodes.length === 0) {
        el.nodeList.innerHTML = `
            <div class="empty-state">
                <i class="fa-solid fa-store-slash"></i>
                <p>Aktif düğüm bulunamadı.</p>
            </div>`;
        return;
    }

    el.nodeList.innerHTML = state.nodes.map(node => `
        <div class="node-item ${state.selectedNode && state.selectedNode.nodeId === node.nodeId ? 'active' : ''}" onclick="selectNodeById('${node.nodeId}')">
            <h4><i class="fa-solid fa-circle-nodes text-primary"></i> ${escapeHtml(node.name)}</h4>
            <span class="subtitle" style="margin: 2px 0 6px 0;">${escapeHtml(node.cuisineType)}</span>
            <div class="node-meta">
                <span><i class="fa-solid fa-map-pin"></i> ${node.distance ? node.distance.toFixed(1) + ' km' : 'Yakında'}</span>
                <span><i class="fa-solid fa-bolt text-success"></i> Aktif</span>
            </div>
        </div>
    `).join('');
}

window.selectNodeById = (id) => {
    const node = state.nodes.find(n => n.nodeId === id);
    if (node) selectNode(node);
};

function selectNode(node) {
    state.selectedNode = node;
    el.activeRestaurantName.textContent = node.name;
    el.activeRestaurantDesc.textContent = node.description;
    el.activeCuisine.textContent = node.cuisineType;
    el.currentLocation.textContent = "Bağlanıldı: " + node.name;
    
    // P2P: Seçilen restorandan doğrudan menüyü çek
    loadCatalogData();
    
    // Menü sekmesine geç
    switchTab('menu');
}

function renderCategoryTabs() {
    let tabsHtml = `<button class="category-tab active" onclick="filterCategory('all')">Hepsi</button>`;
    state.categories.forEach(cat => {
        tabsHtml += `<button class="category-tab" onclick="filterCategory('${cat.id}')">${escapeHtml(cat.name)}</button>`;
    });
    el.menuCategories.innerHTML = tabsHtml;
}

window.filterCategory = (catId) => {
    // Toggle active class
    const buttons = el.menuCategories.querySelectorAll('.category-tab');
    buttons.forEach(btn => btn.classList.remove('active'));
    event.target.classList.add('active');

    renderCatalog(catId);
};

function renderCatalog(categoryId = 'all') {
    let filtered = state.products;
    if (categoryId !== 'all') {
        filtered = state.products.filter(p => p.categoryId === categoryId);
    }

    if (filtered.length === 0) {
        el.productsGrid.innerHTML = `
            <div class="empty-state" style="grid-column: 1/-1;">
                <i class="fa-solid fa-plate-wheat"></i>
                <p>Bu kategoride ürün bulunmuyor.</p>
            </div>`;
        return;
    }

    el.productsGrid.innerHTML = filtered.map(prod => `
        <div class="glass-card product-card">
            <div class="product-info">
                <h3>${escapeHtml(prod.name)}</h3>
                <p class="muted">${escapeHtml(prod.description)}</p>
                <div class="product-ingredients">${escapeHtml(prod.ingredients)}</div>
                <div class="badge badge-success">${prod.isAvailable ? 'Mevcut' : 'Tükendi'}</div>
            </div>
            <div class="product-footer">
                <span class="product-price">${prod.price.toLocaleString('tr-TR', { minimumFractionDigits: 2 })} TL</span>
                <button class="btn btn-primary" onclick="addToCart('${prod.id}')" ${!prod.isAvailable ? 'disabled' : ''}>
                    <i class="fa-solid fa-cart-plus"></i> Ekle
                </button>
            </div>
        </div>
    `).join('');
}

// Search restaurant nodes
window.searchNodes = () => {
    const q = document.getElementById('node-search').value.toLowerCase();
    const items = el.nodeList.querySelectorAll('.node-item');
    items.forEach((item, index) => {
        const node = state.nodes[index];
        if (node.name.toLowerCase().includes(q) || node.cuisineType.toLowerCase().includes(q)) {
            item.style.display = 'flex';
        } else {
            item.style.display = 'none';
        }
    });
};

// ==========================================================================
// CART OPERATIONS
// ==========================================================================

window.addToCart = (productId) => {
    const prod = state.products.find(p => p.id === productId);
    if (!prod) return;
    
    // Cross-Node Cart Protection
    if (state.cartNodeId && state.cartNodeId !== state.selectedNode.nodeId) {
        if (confirm("Farklı bir restorandan ürün seçtiniz. Mevcut sepetiniz temizlensin mi?")) {
            state.cart = [];
            state.cartNodeId = state.selectedNode.nodeId;
            localStorage.setItem('directbite_cart_node', state.cartNodeId);
        } else {
            return; // Cancel add
        }
    } else if (!state.cartNodeId) {
        state.cartNodeId = state.selectedNode.nodeId;
        localStorage.setItem('directbite_cart_node', state.cartNodeId);
    }

    const existing = state.cart.find(item => item.productId === productId);
    if (existing) {
        existing.quantity++;
    } else {
        state.cart.push({
            productId: prod.id,
            name: prod.name,
            price: prod.price,
            quantity: 1
        });
    }

    saveCart();
    updateCartUI();
    showToast(`${prod.name} sepete eklendi.`, "fa-shopping-cart");
};

window.cartIncrement = (productId) => {
    const item = state.cart.find(i => i.productId === productId);
    if (item) {
        item.quantity++;
        saveCart();
        updateCartUI();
    }
};

window.cartDecrement = (productId) => {
    const item = state.cart.find(i => i.productId === productId);
    if (item) {
        item.quantity--;
        if (item.quantity <= 0) {
            state.cart = state.cart.filter(i => i.productId !== productId);
        }
        saveCart();
        updateCartUI();
    }
};

function saveCart() {
    localStorage.setItem('directbite_cart', JSON.stringify(state.cart));
    if (state.cart.length === 0) {
        state.cartNodeId = null;
        localStorage.removeItem('directbite_cart_node');
    }
}

function updateCartUI() {
    if (state.cart.length === 0) {
        el.cartItems.innerHTML = `
            <div class="empty-state">
                <i class="fa-solid fa-cart-flatbed"></i>
                <p>Sepetiniz boş.</p>
            </div>`;
        el.cartSubtotal.textContent = "0.00 TL";
        el.cartTotal.textContent = "0.00 TL";
        el.btnCheckout.disabled = true;
        return;
    }

    el.btnCheckout.disabled = false;
    let subtotal = 0;
    
    el.cartItems.innerHTML = state.cart.map(item => {
        const cost = item.price * item.quantity;
        subtotal += cost;
        return `
            <div class="cart-item">
                <div class="cart-item-details">
                    <span class="cart-item-name">${escapeHtml(item.name)}</span>
                    <span class="cart-item-qty">${item.price} TL x ${item.quantity}</span>
                </div>
                <div class="cart-item-actions">
                    <button onclick="cartDecrement('${item.productId}')"><i class="fa-solid fa-square-minus"></i></button>
                    <span class="cart-item-qty" style="font-weight:bold; color:white;">${item.quantity}</span>
                    <button onclick="cartIncrement('${item.productId}')"><i class="fa-solid fa-square-plus"></i></button>
                    <span class="cart-item-price" style="margin-left: 8px;">${cost.toFixed(2)} TL</span>
                </div>
            </div>
        `;
    }).join('');

    el.cartSubtotal.textContent = `${subtotal.toLocaleString('tr-TR', { minimumFractionDigits: 2 })} TL`;
    el.cartTotal.textContent = `${subtotal.toLocaleString('tr-TR', { minimumFractionDigits: 2 })} TL`;
    
    el.checkoutSection.classList.remove('hidden');
    
    // Update badge
    const totalItems = state.cart.reduce((sum, item) => sum + item.quantity, 0);
    if (totalItems > 0) {
        el.cartBadge.textContent = totalItems;
        el.cartBadge.classList.remove('hidden');
    } else {
        el.cartBadge.classList.add('hidden');
    }
}

// ==========================================================================
// CHECKOUT & CUSTOMER ORDER LIVE TRACKING
// ==========================================================================

async function checkoutOrder() {
    const customerName = el.custName.value.trim();
    const customerPhone = el.custPhone.value.trim();
    const customerAddress = el.custAddress.value.trim();
    const paymentMethodVal = parseInt(document.querySelector('input[name="payment-method"]').value);

    if (!customerName || !customerPhone || !customerAddress) {
        showToast("Lütfen tüm alanları doldurun.", "fa-triangle-exclamation");
        return;
    }

    el.btnCheckout.disabled = true;
    el.btnCheckout.innerHTML = `<i class="fa-solid fa-circle-notch fa-spin"></i> Gönderiliyor...`;

    const payload = {
        customerName,
        customerPhone,
        customerAddress,
        paymentMethod: paymentMethodVal,
        items: state.cart.map(i => ({
            productId: i.productId,
            quantity: i.quantity
        }))
    };

    try {
        const nodeApi = getNodeApiBase(state.selectedNode);
        const res = await fetch(`${nodeApi}/api/orders`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
        });

        if (res.ok) {
            const createdOrder = await res.json();
            showToast("Sipariş başarıyla gönderildi!", "fa-circle-check");
            
            // Clear cart
            state.cart = [];
            saveCart();
            updateCartUI();

            // Store full details for history
            createdOrder.restaurantName = state.selectedNode.name;
            createdOrder.dateStr = new Date().toLocaleString();

            // Open Live Tracker
            startOrderTracking(createdOrder.id, true, createdOrder);
        } else {
            const errData = await res.json();
            showToast(errData.message || "Sipariş oluşturulamadı.", "fa-circle-xmark");
        }
    } catch (err) {
        console.error(err);
        showToast("Gateway bağlantı hatası.", "fa-circle-xmark");
    } finally {
        el.btnCheckout.disabled = false;
        el.btnCheckout.innerHTML = `<i class="fa-solid fa-bolt"></i> Siparişi Tamamla`;
    }
}

function startOrderTracking(orderId, isNewOrder = true, orderDetails = null) {
    state.activeTrackingOrderId = orderId;
    el.trackOrderId.textContent = orderId;
    
    if (isNewOrder && state.selectedNode) {
        state.activeOrderDetails = orderDetails;
        state.activeTrackingNodeStr = JSON.stringify(state.selectedNode);
        localStorage.setItem('directbite_active_order', orderId);
        localStorage.setItem('directbite_active_node', state.activeTrackingNodeStr);
        localStorage.setItem('directbite_active_details', JSON.stringify(orderDetails));
    }

    // UI state transition
    el.noActiveOrder.classList.add('hidden');
    el.trackerContainer.classList.remove('hidden');
    switchTab('tracker');

    // Reset stepper
    const steps = el.trackerContainer.querySelectorAll('.step');
    steps.forEach(step => step.className = 'step');

    // Set first step active
    setStepActive('Pending');

    // Connect to WebSocket via API Gateway (handled via path routing)
    if (state.trackingSocket) {
        state.trackingSocket.close();
    }

    // Connect WebSocket directly to the Restaurant Node
    const nodeWs = getNodeWsBase(state.selectedNode);
    const wsUrl = `${nodeWs}/ws/track/${orderId}`;
    state.trackingSocket = new WebSocket(wsUrl);

    state.trackingSocket.onopen = () => {
        el.trackerStatusTitle.textContent = "Bağlantı Kuruldu";
        el.trackerStatusDesc.textContent = "Sipariş onay bekliyor.";
        el.trackerTime.textContent = new Date().toLocaleTimeString();
    };

    state.trackingSocket.onmessage = (event) => {
        const data = JSON.parse(event.data);
        console.log("WebSocket [Customer]:", data);

        if (data.type === "ORDER_STATUS_UPDATE") {
            const payload = data.payload;
            updateTrackerStep(payload.status, payload.message);
        } else if (data.type === "CONNECTED") {
            el.trackerStatusDesc.textContent = data.payload.message;
        }
    };

    state.trackingSocket.onclose = () => {
        console.log("Tracking socket closed");
    };

    state.trackingSocket.onerror = (err) => {
        console.error("Tracking socket error", err);
    };
}

function setStepActive(status) {
    const statusSequence = ['Pending', 'Accepted', 'Preparing', 'OutForDelivery', 'Delivered'];
    const currentIdx = statusSequence.indexOf(status);

    statusSequence.forEach((s, idx) => {
        const stepEl = document.getElementById(`step-${s}`);
        if (!stepEl) return;

        if (idx < currentIdx) {
            stepEl.className = 'step done';
        } else if (idx === currentIdx) {
            stepEl.className = 'step active';
        } else {
            stepEl.className = 'step';
        }
    });
}

function updateTrackerStep(status, message) {
    setStepActive(status);
    
    let statusText = "Onay Bekliyor";
    if (status === "Accepted") statusText = "Sipariş Kabul Edildi";
    if (status === "Preparing") statusText = "Hazırlanıyor";
    if (status === "OutForDelivery") statusText = "Kuryede / Yolda";
    if (status === "Delivered") statusText = "Sipariş Teslim Edildi 🎉";
    if (status === "Cancelled") statusText = "Sipariş İptal Edildi ❌";

    el.trackerStatusTitle.textContent = statusText;
    el.trackerStatusDesc.textContent = message || "Canlı durum güncellendi.";
    el.trackerTime.textContent = new Date().toLocaleTimeString();

    showToast(`Sipariş Durumu: ${statusText}`, "fa-bell");
    
    // Auto archive if done
    if (status === "Delivered" || status === "Cancelled") {
        archiveActiveOrder(statusText);
    }
}

function archiveActiveOrder(finalStatus) {
    if (state.activeOrderDetails) {
        state.activeOrderDetails.finalStatus = finalStatus;
        state.pastOrders.unshift(state.activeOrderDetails);
        localStorage.setItem('directbite_past_orders', JSON.stringify(state.pastOrders));
        renderPastOrders();
    }
}

function renderPastOrders() {
    if (state.pastOrders.length === 0) {
        el.pastOrdersList.innerHTML = `<div class="empty-state"><p>Henüz geçmiş siparişiniz bulunmuyor.</p></div>`;
        return;
    }
    
    el.pastOrdersList.innerHTML = state.pastOrders.map(order => `
        <div class="glass-card" style="margin-bottom: 12px; padding: 12px;">
            <div style="display: flex; justify-content: space-between; align-items: flex-start;">
                <div>
                    <h4 style="margin-bottom: 4px; font-size: 1rem;">${escapeHtml(order.restaurantName || 'Restoran')}</h4>
                    <span class="muted" style="font-size: 0.8rem;">${escapeHtml(order.dateStr)}</span>
                </div>
                <div style="text-align: right;">
                    <div style="font-weight: 700; color: var(--color-primary);">${order.totalAmount} TL</div>
                    <span class="badge badge-success" style="font-size: 0.7rem; padding: 2px 6px;">${order.finalStatus || 'Tamamlandı'}</span>
                </div>
            </div>
        </div>
    `).join('');
}

window.closeTracker = () => {
    // If user manually closes before completion, we still archive it if we have details
    if (state.activeOrderDetails) {
        archiveActiveOrder("Takip Kapatıldı");
    }

    if (state.trackingSocket) {
        state.trackingSocket.close();
        state.trackingSocket = null;
    }
    state.activeTrackingOrderId = null;
    state.activeTrackingNodeStr = null;
    state.activeOrderDetails = null;
    localStorage.removeItem('directbite_active_order');
    localStorage.removeItem('directbite_active_node');
    localStorage.removeItem('directbite_active_details');
    
    el.trackerContainer.classList.add('hidden');
    el.noActiveOrder.classList.remove('hidden');
    switchTab('discover');
};



// ==========================================================================
// TOAST BANNER SYSTEM & UTILS
// ==========================================================================

function showToast(message, iconClass = "fa-bell") {
    const toast = document.createElement('div');
    toast.className = 'toast';
    toast.innerHTML = `
        <i class="fa-solid ${iconClass} toast-icon"></i>
        <span>${escapeHtml(message)}</span>
    `;

    el.toastContainer.appendChild(toast);

    setTimeout(() => {
        toast.style.opacity = '0';
        toast.style.transform = 'translateX(50px)';
        toast.style.transition = 'all 0.5s ease-out';
        setTimeout(() => toast.remove(), 500);
    }, 4000);
}

function escapeHtml(str) {
    if (!str) return '';
    return str.replace(/&/g, "&amp;")
              .replace(/</g, "&lt;")
              .replace(/>/g, "&gt;")
              .replace(/"/g, "&quot;")
              .replace(/'/g, "&#039;");
}
