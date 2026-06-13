#!/bin/bash

# ==========================================================================
# DIRECTBITE STANDALONE LOCAL RUNNER
# Starts all microservices in local mock mode without Docker dependencies.
# Uses SQLite for DBs, In-Memory Registry/Bus, and HTTP push notification fallback.
# ==========================================================================

export PATH="$HOME/.dotnet:$PATH"

# Color constants for premium logging
RED='\033[0;31m'
GREEN='\033[0;32m'
BLUE='\033[0;34m'
CYAN='\033[0;36m'
YELLOW='\033[1;33m'
BOLD='\033[1m'
NC='\033[0m' # No Color

echo -e "${BOLD}${CYAN}"
echo "    ____  _                __    ____  _ __     "
echo "   / __ \(_)_______  _____/ /_  / __ \(_) /____ "
echo "  / / / / / ___/ _ \/ ___/ __/ / /_/ / / __/ _ \\"
echo " / /_/ / / /  /  __/ /__/ /_  / /_/ / / /_/  __/"
echo "/_____/_/_/   \___/\___/\__/ /_____/_/\__/\___/ "
echo -e "         Decentralized P2P Delivery Network${NC}\n"

echo -e "${YELLOW}[!] Standalone Mod Aktif (Docker/Redis/Postgres/RabbitMQ gerekmez)${NC}"
echo -e "${BLUE}[*] Eski dotnet servisleri temizleniyor...${NC}"

# Kill any previous dotnet runs of DirectBite
pkill -f "DirectBite.Discovery"
pkill -f "DirectBite.Catalog"
pkill -f "DirectBite.Order"
pkill -f "DirectBite.Notification"
pkill -f "DirectBite.ApiGateway"

# Array to store background process PIDs
PIDS=()

cleanup() {
    echo -e "\n${RED}[-] Servisler durduruluyor...${NC}"
    for pid in "${PIDS[@]}"; do
        kill "$pid" 2>/dev/null
    done
    pkill -f "DirectBite.Discovery"
    pkill -f "DirectBite.Catalog"
    pkill -f "DirectBite.Order"
    pkill -f "DirectBite.Notification"
    pkill -f "DirectBite.ApiGateway"
    echo -e "${GREEN}[+] Tüm servisler kapatıldı. İyi günler!${NC}"
    exit 0
}

# Trap Ctrl+C (SIGINT) and SIGTERM to kill all child processes
trap cleanup SIGINT SIGTERM

echo -e "${BLUE}[*] Mikroservisler başlatılıyor...${NC}"

# 1. Discovery Service (Port 5001)
echo -e "${CYAN}[1/5] Discovery Service başlatılıyor...${NC}"
dotnet run --project src/Services/DirectBite.Discovery/DirectBite.Discovery.csproj --urls "http://localhost:5001" > /tmp/db-discovery.log 2>&1 &
PIDS+=($!)
sleep 1

# 2. Catalog Service (Port 5002 / 5012 gRPC)
echo -e "${CYAN}[2/5] Catalog Service başlatılıyor...${NC}"
dotnet run --project src/Services/DirectBite.Catalog/DirectBite.Catalog.csproj > /tmp/db-catalog.log 2>&1 &
PIDS+=($!)
sleep 1.5

# 3. Order Service (Port 5003 / 5013 gRPC)
echo -e "${CYAN}[3/5] Order Service başlatılıyor...${NC}"
dotnet run --project src/Services/DirectBite.Order/DirectBite.Order.csproj > /tmp/db-order.log 2>&1 &
PIDS+=($!)
sleep 1.5

# 4. Notification Service (Port 5004)
echo -e "${CYAN}[4/5] Notification Service başlatılıyor...${NC}"
dotnet run --project src/Services/DirectBite.Notification/DirectBite.Notification.csproj --urls "http://localhost:5004" > /tmp/db-notification.log 2>&1 &
PIDS+=($!)
sleep 1

# 5. API Gateway (Port 5000)
echo -e "${CYAN}[5/5] API Gateway & Frontend sunucusu başlatılıyor...${NC}"
dotnet run --project src/Gateway/DirectBite.ApiGateway/DirectBite.ApiGateway.csproj --urls "http://localhost:5000" > /tmp/db-gateway.log 2>&1 &
PIDS+=($!)
sleep 2

echo -e "\n${BOLD}${GREEN}[+] TÜM SERVİSLER BAŞARIYLA BAŞLATILDI!${NC}"
echo -e "--------------------------------------------------------"
echo -e "${BOLD}Tarayıcınızdan şu adrese gidin:${NC} ${CYAN}http://localhost:5000${NC}"
echo -e "--------------------------------------------------------"
echo -e "Logları takip etmek için: ${BLUE}tail -f /tmp/db-*.log${NC}"
echo -e "Kapatmak için: ${RED}Ctrl + C${NC} tuşlarına basın.\n"

# Keep script running and show aggregated tail
tail -f /tmp/db-gateway.log &
TAIL_PID=$!
PIDS+=($TAIL_PID)

wait
