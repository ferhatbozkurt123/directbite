// ==========================================================================
// DIRECTBITE FRONTEND ENGINE
// Cohesive client-side controller for Customer portal & Admin panel.
// Uses Fetch API & WebSockets.
// ==========================================================================

const API_BASE = window.location.origin;
const WS_BASE = `ws://${window.location.host}`;

// Global Application State
const state = {
    activeRole: 'customer',
    nodes: [],
    selectedNode: null,
    categories: [],
    products: [],
    cart: [], // { productId, name, price, quantity }
    activeTrackingOrderId: null,
    trackingSocket: null,
    adminSocket: null,
    adminOrders: []
};

// Document Elements
const el = {
    toastContainer: document.getElementById('toast-container'),
    adminView: document.getElementById('admin-view'),

    


    // Admin Dashboard Elements
    metricPending: document.getElementById('metric-pending-count'),
    metricPreparing: document.getElementById('metric-preparing-count'),
    metricActive: document.getElementById('metric-active-count'),
    metricWsConn: document.getElementById('metric-ws-connections'),
    colIncoming: document.getElementById('col-incoming'),
    colPreparing: document.getElementById('col-preparing'),
    colDelivery: document.getElementById('col-delivery'),
    colCompleted: document.getElementById('col-completed'),
    badgeIncoming: document.getElementById('badge-incoming'),
    badgePreparing: document.getElementById('badge-preparing'),
    badgeDelivery: document.getElementById('badge-delivery'),
    badgeCompleted: document.getElementById('badge-completed'),
};

// Start the App
window.addEventListener('DOMContentLoaded', () => {
    init();
});

// Initialization
async function init() {
    showToast("DirectBite Ağ Düğümü (Node) Başlatılıyor...", "fa-network-wired");
    
    // Check if profile exists, if so register node, else show onboarding
    checkRestaurantProfile();
    loadAdminDashboard();
    initAdminWebsocket();
}

// ==========================================================================
// RESTAURANT PROFILE (ONBOARDING & SETTINGS)
// ==========================================================================

function checkRestaurantProfile() {
    const profileJson = localStorage.getItem('directbite_restaurant_profile');
    if (!profileJson) {
        document.getElementById('restOnboardingModal').classList.remove('hidden');
    } else {
        const p = JSON.parse(profileJson);
        document.getElementById('setRestName').value = p.name || '';
        document.getElementById('setRestCuisine').value = p.cuisineType || '';
        document.getElementById('setRestDesc').value = p.description || '';
        
        // Sadece profil varsa node kaydı yap!
        registerDemoNode();
    }
}

window.saveRestaurantProfile = () => {
    const name = document.getElementById('restNameInput').value.trim();
    const cuisineType = document.getElementById('restCuisineInput').value.trim();
    const description = document.getElementById('restDescInput').value.trim();

    if (!name || !cuisineType) {
        alert("Lütfen en azından Restoran Adı ve Mutfak Türünü girin.");
        return;
    }

    const profile = { name, cuisineType, description };
    localStorage.setItem('directbite_restaurant_profile', JSON.stringify(profile));
    
    document.getElementById('setRestName').value = name;
    document.getElementById('setRestCuisine').value = cuisineType;
    document.getElementById('setRestDesc').value = description;

    document.getElementById('restOnboardingModal').classList.add('hidden');
    showToast("Dükkan profili oluşturuldu!", "fa-store");
    
    // Kayıttan hemen sonra node'u ağa duyur
    registerDemoNode();
};

window.updateRestaurantProfile = () => {
    const name = document.getElementById('setRestName').value.trim();
    const cuisineType = document.getElementById('setRestCuisine').value.trim();
    const description = document.getElementById('setRestDesc').value.trim();

    const profile = { name, cuisineType, description };
    localStorage.setItem('directbite_restaurant_profile', JSON.stringify(profile));
    
    showToast("Profil güncellendi. Ağa yeniden anons ediliyor...", "fa-rotate");
    registerDemoNode(true);
};



// ==========================================================================
// DATA RETRIEVAL (REST CLIENTS)
// ==========================================================================



let heartbeatInterval = null;

// Register default demo node
async function registerDemoNode(silent = false) {
    let hostIp = window.location.hostname;

    const profileJson = localStorage.getItem('directbite_restaurant_profile');
    let profile = { name: "Yeni Restoran", cuisineType: "Genel", description: "" };
    if (profileJson) profile = JSON.parse(profileJson);

    try {
        const payload = {
            name: profile.name,
            host: hostIp,
            port: 5050,
            latitude: 41.0082,
            longitude: 28.9784,
            cuisineType: profile.cuisineType,
            description: profile.description
        };

        const res = await fetch(`${API_BASE}/api/discovery/register`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(payload)
        });

        if (res.ok) {
            const data = await res.json();
            if (!silent) showToast("Düğüm ağa başarıyla kaydedildi!", "fa-circle-check");
            
            // Start heartbeat
            if (heartbeatInterval) clearInterval(heartbeatInterval);
            if (data.nodeId) {
                heartbeatInterval = setInterval(async () => {
                    try {
                        await fetch(`${API_BASE}/api/discovery/heartbeat/${data.nodeId}`, { method: 'POST' });
                    } catch (e) { console.warn("Heartbeat failed"); }
                }, (data.heartbeatIntervalSeconds || 10) * 1000);
            }
        }
    } catch (err) {
        console.error("Node registration failed", err);
        if (!silent) showToast("Düğüm kaydedilemedi.", "fa-circle-xmark");
    }
}



// ==========================================================================
// RESTAURANT ADMIN DASHBOARD LOGIC
// ==========================================================================

async function loadAdminDashboard() {
    try {
        const res = await fetch(`${API_BASE}/api/orders`);
        if (res.ok) {
            state.adminOrders = await res.json();
            renderAdminDashboard();
        }
    } catch (err) {
        console.error("Failed to load admin orders", err);
        showToast("Siparişler yüklenemedi.", "fa-triangle-exclamation");
    }
}

function renderAdminDashboard() {
    // Reset columns
    el.colIncoming.innerHTML = "";
    el.colPreparing.innerHTML = "";
    el.colDelivery.innerHTML = "";
    el.colCompleted.innerHTML = "";

    let counts = { Pending: 0, Accepted: 0, Preparing: 0, OutForDelivery: 0, Delivered: 0, Cancelled: 0 };

    state.adminOrders.forEach(order => {
        counts[order.status]++;
        
        const card = createOrderCard(order);

        // Map status to column
        if (order.status === 'Pending' || order.status === 'Accepted') {
            el.colIncoming.appendChild(card);
        } else if (order.status === 'Preparing') {
            el.colPreparing.appendChild(card);
        } else if (order.status === 'OutForDelivery') {
            el.colDelivery.appendChild(card);
        } else if (order.status === 'Delivered' || order.status === 'Cancelled') {
            el.colCompleted.appendChild(card);
        }
    });

    // Update Badges
    el.badgeIncoming.textContent = counts.Pending + counts.Accepted;
    el.badgePreparing.textContent = counts.Preparing;
    el.badgeDelivery.textContent = counts.OutForDelivery;
    el.badgeCompleted.textContent = counts.Delivered + counts.Cancelled;

    // Update Metrics
    el.metricPending.textContent = counts.Pending;
    el.metricPreparing.textContent = counts.Preparing;
    el.metricActive.textContent = counts.OutForDelivery;
}

function createOrderCard(order) {
    const card = document.createElement('div');
    card.className = `order-card ${order.status === 'Pending' ? 'border-primary' : ''}`;
    
    const itemsHtml = order.items.map(item => `
        <div style="display:flex; justify-content:space-between;">
            <span>${item.quantity}x ${escapeHtml(item.productName)}</span>
            <span>${(item.unitPrice * item.quantity).toFixed(2)} TL</span>
        </div>
    `).join('');

    let actionButtons = "";
    if (order.status === 'Pending') {
        actionButtons = `
            <button class="btn btn-primary" onclick="setOrderStatus('${order.id}', 'Accepted')"><i class="fa-solid fa-check"></i> Kabul Et</button>
            <button class="btn btn-secondary" onclick="cancelOrder('${order.id}')"><i class="fa-solid fa-xmark"></i> Reddet</button>
        `;
    } else if (order.status === 'Accepted') {
        actionButtons = `
            <button class="btn btn-primary" onclick="setOrderStatus('${order.id}', 'Preparing')"><i class="fa-solid fa-fire-burner"></i> Hazırla</button>
        `;
    } else if (order.status === 'Preparing') {
        actionButtons = `
            <button class="btn btn-primary" onclick="setOrderStatus('${order.id}', 'OutForDelivery')"><i class="fa-solid fa-motorcycle"></i> Kuryeye Ver</button>
        `;
    } else if (order.status === 'OutForDelivery') {
        actionButtons = `
            <button class="btn btn-primary" onclick="setOrderStatus('${order.id}', 'Delivered')"><i class="fa-solid fa-circle-check"></i> Teslim Edildi</button>
        `;
    } else {
        // Cancelled or Delivered
        actionButtons = `<span class="muted" style="text-align:center; font-size:0.75rem; width:100%; display:block;">Sipariş Sonlandı</span>`;
    }

    card.innerHTML = `
        <div class="order-card-header">
            <span class="monospace">#${order.id.substring(0, 8)}</span>
            <span class="badge ${getStatusBadgeClass(order.status)}">${order.status}</span>
        </div>
        <div class="order-card-customer">
            <i class="fa-solid fa-user"></i> ${escapeHtml(order.customerName)}
        </div>
        <div class="order-card-address">
            <i class="fa-solid fa-location-dot"></i> ${escapeHtml(order.customerAddress)}
        </div>
        <div class="order-card-items">
            ${itemsHtml}
        </div>
        <div class="order-card-totals">
            <span>Toplam:</span>
            <span class="text-primary">${order.totalAmount.toLocaleString('tr-TR', { minimumFractionDigits: 2 })} TL</span>
        </div>
        <div class="order-card-actions">
            ${actionButtons}
        </div>
    `;

    return card;
}

window.setOrderStatus = async (orderId, newStatus) => {
    try {
        const res = await fetch(`${API_BASE}/api/orders/${orderId}/status`, {
            method: 'PUT',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ newStatus })
        });

        if (res.ok) {
            showToast("Sipariş durumu güncellendi.", "fa-circle-check");
            loadAdminDashboard();
        } else {
            const err = await res.json();
            showToast(err.message || "Durum güncellenemedi.", "fa-circle-xmark");
        }
    } catch (err) {
        console.error(err);
        showToast("Gateway bağlantı hatası.", "fa-circle-xmark");
    }
};

window.cancelOrder = async (orderId) => {
    if (!confirm("Bu siparişi iptal etmek istediğinize emin misiniz?")) return;
    try {
        const res = await fetch(`${API_BASE}/api/orders/${orderId}/cancel`, {
            method: 'PUT'
        });

        if (res.ok) {
            showToast("Sipariş iptal edildi.", "fa-circle-check");
            loadAdminDashboard();
        }
    } catch (err) {
        console.error(err);
        showToast("Gateway bağlantı hatası.", "fa-circle-xmark");
    }
};

function getStatusBadgeClass(status) {
    switch (status) {
        case 'Pending': return 'badge-success'; // waiting status
        case 'Accepted': return 'bg-info';
        case 'Preparing': return 'bg-warning';
        case 'OutForDelivery': return 'bg-primary';
        case 'Delivered': return 'badge-success';
        case 'Cancelled': return 'bg-danger';
        default: return 'bg-secondary';
    }
}

// ==========================================================================
// REAL-TIME NOTIFICATIONS (ADMIN WS CLIENT)
// ==========================================================================

function initAdminWebsocket() {
    if (state.adminSocket) {
        state.adminSocket.close();
    }

    // Connect to a general route on the websocket channel
    const wsUrl = `${WS_BASE}/ws/track/admin-dashboard`;
    state.adminSocket = new WebSocket(wsUrl);

    state.adminSocket.onopen = () => {
        el.metricWsConn.textContent = "1";
    };

    state.adminSocket.onmessage = (event) => {
        const data = JSON.parse(event.data);
        console.log("WebSocket [Admin]:", data);

        if (data.type === "NEW_ORDER_ALERT" || data.type === "ORDER_PLACED") {
            const payload = data.payload;
            showToast(`Yeni Sipariş Geldi! Gönderen: ${payload.customerName}`, "fa-bell");
            // Play notification chime sound if desired
            playNotificationSound();
            loadAdminDashboard();
        }
    };

    state.adminSocket.onclose = () => {
        el.metricWsConn.textContent = "0";
    };

    state.adminSocket.onerror = (err) => {
        console.error("Admin WebSocket Error:", err);
    };
}

function playNotificationSound() {
    try {
        const context = new (window.AudioContext || window.webkitAudioContext)();
        const osc = context.createOscillator();
        const gain = context.createGain();
        
        osc.type = 'sine';
        osc.frequency.setValueAtTime(587.33, context.currentTime); // D5
        osc.frequency.setValueAtTime(880, context.currentTime + 0.15); // A5
        
        gain.gain.setValueAtTime(0.1, context.currentTime);
        gain.gain.exponentialRampToValueAtTime(0.01, context.currentTime + 0.4);
        
        osc.connect(gain);
        gain.connect(context.destination);
        
        osc.start();
        osc.stop(context.currentTime + 0.4);
    } catch (e) {
        // AudioContext browser security blocks this until first user gesture.
    }
}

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

// ==========================================================================
// NAVIGATION & ROLE SWITCHING
// ==========================================================================

window.switchRole = (roleId) => {
    // Hide all views
    document.querySelectorAll('.role-view').forEach(el => el.classList.add('hidden'));
    document.querySelectorAll('.role-view').forEach(el => el.classList.remove('active'));
    
    // Deactivate all nav buttons
    document.querySelectorAll('.nav-btn').forEach(el => el.classList.remove('active'));
    
    // Show selected view
    document.getElementById(roleId + '-view').classList.remove('hidden');
    document.getElementById(roleId + '-view').classList.add('active');
    
    // Activate nav button
    const navBtn = document.getElementById('nav-' + roleId);
    if (navBtn) navBtn.classList.add('active');
    
    // Activate nav button
    const btn = Array.from(document.querySelectorAll('.nav-btn')).find(b => b.getAttribute('onclick').includes(roleId));
    if (btn) btn.classList.add('active');
};

// ==========================================================================
// ADD NEW PRODUCT (CATALOG)
// ==========================================================================

window.addNewProduct = async () => {
    const name = document.getElementById('newProdName').value.trim();
    const desc = document.getElementById('newProdDesc').value.trim();
    const priceStr = document.getElementById('newProdPrice').value.trim();
    
    if (!name || !priceStr) {
        alert("Lütfen Ürün Adı ve Fiyatı girin.");
        return;
    }
    
    const price = parseFloat(priceStr);
    
    try {
        // Find a generic category ID first. The default seed data has some categories.
        // For simplicity, we just fetch categories and use the first one, or use a hardcoded fallback if none exist.
        let categoryId = "00000000-0000-0000-0000-000000000000"; 
        
        const catRes = await fetch(`${API_BASE}/api/categories`);
        if (catRes.ok) {
            const categories = await catRes.json();
            if (categories && categories.length > 0) {
                categoryId = categories[0].id;
            }
        }
        
        const product = {
            id: crypto.randomUUID ? crypto.randomUUID() : '11111111-1111-1111-1111-111111111111',
            name: name,
            description: desc,
            price: price,
            imageUrl: "https://via.placeholder.com/150",
            categoryId: categoryId,
            stockQuantity: 999
        };
        
        const res = await fetch(`${API_BASE}/api/products`, {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify(product)
        });
        
        if (res.ok) {
            showToast("Ürün menüye eklendi!", "fa-check");
            document.getElementById('newProdName').value = '';
            document.getElementById('newProdDesc').value = '';
            document.getElementById('newProdPrice').value = '';
        } else {
            showToast("Ürün eklenirken hata oluştu.", "fa-xmark");
        }
    } catch (err) {
        console.error(err);
        showToast("Sunucuya bağlanılamadı.", "fa-network-wired");
    }
};
