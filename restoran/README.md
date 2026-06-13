# 🍔 DirectBite: Decentralized P2P Food Delivery Protocol

> **Commission-Free, Peer-to-Peer Food Delivery Microservice Architecture**
>
> Developed by: Ferhat Bozkurt (201180050) & Hüseyin Çınar (201180005)

## 🏗 Architecture Overview

DirectBite eliminates centralized food delivery intermediaries by enabling each restaurant to operate as an **independent node** hosting its own microservice cluster. This ensures **0% commission fees** and **full data sovereignty**.

```
┌─────────────────────────────────────────────────────────┐
│                  Customer Application                    │
│              (REST / gRPC / WebSocket)                   │
└──────────────────────┬──────────────────────────────────┘
                       │
┌──────────────────────▼──────────────────────────────────┐
│              API Gateway (Ocelot :5000)                   │
├─────────────────────────────────────────────────────────┤
│                                                          │
│  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌────────┐  │
│  │Discovery │  │ Catalog  │  │  Order   │  │Notific.│  │
│  │ :5001    │  │ :5002    │  │  :5003   │  │ :5004  │  │
│  └────┬─────┘  └────┬─────┘  └────┬─────┘  └───┬────┘  │
│       │              │              │             │       │
│  ┌────▼────┐   ┌────▼────┐   ┌────▼────┐   ┌───▼────┐  │
│  │  Redis  │   │PostgreSQL│  │PostgreSQL│   │RabbitMQ│  │
│  └─────────┘   └─────────┘   └─────────┘   └────────┘  │
└─────────────────────────────────────────────────────────┘
```

## 🚀 Quick Start

### Prerequisites
- [Docker](https://www.docker.com/) & Docker Compose
- [.NET 8 SDK](https://dotnet.microsoft.com/) (for development)

### Run with Docker Compose
```bash
# Clone and navigate
cd directbite

# Build and start all services
docker-compose up --build -d

# Check service status
docker-compose ps

# View logs
docker-compose logs -f
```

### Service Endpoints
| Service | Port | URL |
|---------|------|-----|
| API Gateway | 5000 | http://localhost:5000 |
| Discovery Service | 5001 | http://localhost:5001/swagger |
| Catalog Service | 5002 | http://localhost:5002/swagger |
| Order Service | 5003 | http://localhost:5003/swagger |
| Notification Service | 5004 | http://localhost:5004 |
| RabbitMQ Management | 15672 | http://localhost:15672 |

## 📡 API Usage Examples

### 1. Register Restaurant Node
```bash
curl -X POST http://localhost:5001/api/discovery/register \
  -H "Content-Type: application/json" \
  -d '{
    "name": "Ferhat'\''s Kitchen",
    "host": "192.168.1.100",
    "port": 5000,
    "latitude": 41.0082,
    "longitude": 28.9784,
    "cuisineType": "Turkish",
    "description": "Authentic Turkish cuisine"
  }'
```

### 2. Browse Menu
```bash
curl http://localhost:5002/api/categories
curl http://localhost:5002/api/products
```

### 3. Place Order
```bash
curl -X POST http://localhost:5003/api/orders \
  -H "Content-Type: application/json" \
  -d '{
    "customerName": "Ali Yılmaz",
    "customerPhone": "+905551234567",
    "customerAddress": "Kadıköy, İstanbul",
    "paymentMethod": "CashAtDoor",
    "items": [
      {"productId": "22222222-2222-2222-2222-222222222201", "quantity": 2},
      {"productId": "44444444-4444-4444-4444-444444444401", "quantity": 2}
    ]
  }'
```

### 4. Track Order (WebSocket)
```javascript
const ws = new WebSocket('ws://localhost:5004/ws/track/{orderId}');
ws.onmessage = (event) => console.log(JSON.parse(event.data));
```

### 5. Update Order Status
```bash
curl -X PUT http://localhost:5003/api/orders/{orderId}/status \
  -H "Content-Type: application/json" \
  -d '{"newStatus": "Accepted"}'
```

## 🛠 Technology Stack

| Component | Technology |
|-----------|-----------|
| Backend | .NET 8 (C#) |
| API Gateway | Ocelot |
| Database | PostgreSQL 16 |
| Cache | Redis 7 |
| Message Broker | RabbitMQ 3 |
| ORM | Entity Framework Core 8 |
| gRPC | Grpc.AspNetCore |
| Containerization | Docker |

## 📂 Project Structure

```
directbite/
├── src/
│   ├── Shared/
│   │   ├── DirectBite.Shared.Contracts/    # Events, DTOs, Enums
│   │   └── DirectBite.Shared.Protos/       # gRPC .proto files
│   ├── Gateway/
│   │   └── DirectBite.ApiGateway/          # Ocelot Gateway
│   ├── Services/
│   │   ├── DirectBite.Discovery/           # P2P Node Registry (Redis)
│   │   ├── DirectBite.Catalog/             # Menu Management (PostgreSQL)
│   │   ├── DirectBite.Order/               # Order Orchestrator (PostgreSQL)
│   │   └── DirectBite.Notification/        # Real-time Notifications (WebSocket)
│   └── DirectBite.sln
├── docker-compose.yml
└── README.md
```
