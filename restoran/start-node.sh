#!/bin/bash

# ==============================================================================
# DIRECTBITE - P2P RESTAURANT NODE LAUNCHER
# This script starts the Docker containers and sets up an Ngrok tunnel automatically.
# ==============================================================================

echo "=========================================="
echo "🍕 DirectBite Restaurant Node Launcher"
echo "=========================================="

# Check if Docker is installed
if ! command -v docker &> /dev/null
then
    echo "❌ Hata: Docker yüklü değil. Lütfen Docker Desktop'u kurun."
    exit 1
fi

# 1. Start Docker Containers
echo "[1/3] Docker container'ları başlatılıyor..."
docker compose up -d --build

echo "[2/3] Servislerin hazır olması bekleniyor..."
sleep 5

# 2. Check if Ngrok is installed
if ! command -v ngrok &> /dev/null
then
    echo "⚠️ Uyarı: Ngrok yüklü değil. Uygulamaya yerel ağdan (LAN IP) erişebilirsiniz:"
    LOCAL_IP=$(ipconfig getifaddr en0 2>/dev/null || hostname -I | awk '{print $1}')
    echo "👉 Yerel Ağ Adresi: http://$LOCAL_IP:5050"
    echo "=========================================="
    exit 0
fi

# 3. Start Ngrok Tunnel
echo "[3/3] Ngrok Tüneli Açılıyor (Port 5050)..."
# Kill existing ngrok sessions
pkill ngrok

# Start ngrok in the background
ngrok http 5050 > /dev/null 2>&1 &
sleep 3

# Fetch the public URL from ngrok API
NGROK_URL=$(curl -s http://localhost:4040/api/tunnels | grep -o "https://[a-zA-Z0-9.-]*\.ngrok-free\.app")

echo ""
echo "✅ Sistem Başarıyla Başlatıldı!"
echo "=========================================="
echo "🏠 Yönetim Paneli (Lokal): http://localhost:5050"
if [ ! -z "$NGROK_URL" ]; then
    echo "🌍 İnternete Açık Adres: $NGROK_URL"
    echo "📱 PWA QR Kodu için bu adresi PWA kurulumunda Tracker IP olarak kullanabilirsiniz."
else
    echo "⚠️ Ngrok başlatılamadı veya tünel açılamadı. Ngrok limitlerinizi kontrol edin."
fi
echo "=========================================="
