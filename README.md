# SmartRetail.Agentic

A generic agentic backend for retail/loyalty/customer intelligence use cases, demonstrating agent-based reasoning, tool calling, and memory (RAG) using **self-hosted LLMs**. Built with .NET 8, Microsoft Semantic Kernel, Ollama (OpenAI-compatible endpoint), and ChromaDB.
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- ~8GB RAM recommended for running Ollama with llama3

## 🏗️ Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                        API Layer                                 │
│  ┌─────────────┐ ┌─────────────────┐ ┌─────────────────────┐    │
│  │ POST /chat  │ │ POST /memory/   │ │ POST /memory/query  │    │
│  │             │ │     ingest      │ │                     │    │
│  └──────┬──────┘ └────────┬────────┘ └──────────┬──────────┘    │
└─────────┼─────────────────┼─────────────────────┼───────────────┘
          │                 │                     │
┌─────────▼─────────────────▼─────────────────────▼───────────────┐
│                    Application Layer                             │
│  ┌─────────────────────────────────────────────────────────┐    │
│  │                   SmartRetailAgent                      │    │
│  │  ┌─────────────┐ ┌─────────────┐ ┌─────────────────┐    │    │
│  │  │ UserProfile │ │  Rewards    │ │    Activity     │    │    │
│  │  │   Plugin    │ │  Plugin     │ │    Plugin       │    │    │
│  │  └─────────────┘ └─────────────┘ └─────────────────┘    │    │
│  └─────────────────────────────────────────────────────────┘    │
└─────────────────────────────────────────────────────────────────┘
          │                 │                     │
┌─────────▼─────────────────▼─────────────────────▼───────────────┐
│                   Infrastructure Layer                           │
│  ┌─────────────────────┐     ┌──────────────────────────────┐   │
│  │   Semantic Kernel   │     │      ChromaMemoryService     │   │
│  │   + Ollama Chat     │     │ + SemanticKernelEmbeddingSvc │   │
│  └──────────┬──────────┘     └──────────────┬───────────────┘   │
└─────────────┼──────────────────────────────┼────────────────────┘
              │                              │
┌─────────────▼─────────────┐  ┌─────────────▼────────────────────┐
│         Ollama            │  │           ChromaDB               │
│  ┌─────────────────────┐  │  │    ┌─────────────────────────┐   │
│  │ llama3 (chat)       │  │  │    │  User Memory Vectors    │   │
│  │ nomic-embed-text    │  │  │    │  (per-user collections) │   │
│  └─────────────────────┘  │  │    └─────────────────────────┘   │
│    localhost:11434        │  │       localhost:8000             │
└───────────────────────────┘  └──────────────────────────────────┘
```

## 🚀 Quick Start

### 1. Start Docker Services

```bash
docker compose up -d
```

This starts:
- **Ollama** on port 11434 (LLM inference)
- **ChromaDB** on port 8000 (vector store)

### 2. Pull Required Models

**Windows (PowerShell):**
```powershell
.\docker\pull-models.ps1
```

**Linux/macOS:**
```bash
chmod +x docker/pull-models.sh
./docker/pull-models.sh
```

> ⏳ Note: Downloading models may take 10-20 minutes depending on your internet speed. The llama3 model is ~4.7GB.

### 3. Verify Services (Optional)

**Windows (PowerShell):**
```powershell
# Check Ollama
Invoke-RestMethod -Uri "http://localhost:11434/api/tags"

# Check ChromaDB
Invoke-RestMethod -Uri "http://localhost:8000/api/v1/heartbeat"
```

**Linux/macOS:**
```bash
# Check Ollama
curl http://localhost:11434/api/tags

# Check ChromaDB
curl http://localhost:8000/api/v1/heartbeat
```

### 4. Run the API

```bash
dotnet run --project src/SmartRetail.Agentic.Api
```

The API will start on `http://localhost:5080` (or check console output for actual port).

Swagger UI available at: `http://localhost:5080/swagger`

## 📡 API Endpoints

### POST /chat

Send a message to the AI agent. The agent autonomously decides which tools to use.

**Request:**
```json
{
  "message": "What are my rewards points and recent purchases?",
  "userId": "user123"
}
```

**Response:**
```json
{
  "answer": "Based on your account, you have 3,542 reward points worth $35.42. You're currently a Gold member! Your recent purchases include...",
  "toolsUsed": ["GetRewardsBalance", "GetRecentActivity"],
  "confidence": "high"
}
```

### POST /memory/ingest

Store text in the user's memory for RAG retrieval.

**Request:**
```json
{
  "userId": "user123",
  "text": "User prefers organic and eco-friendly products. Shops mainly on weekends. Interested in fitness equipment and healthy snacks."
}
```

**Response:**
```json
{
  "success": true,
  "message": "Text ingested successfully"
}
```

### POST /memory/query

Query the user's stored memory for relevant context.

**Request:**
```json
{
  "userId": "user123",
  "query": "What are my product preferences?"
}
```

**Response:**
```json
{
  "chunks": [
    {
      "text": "User prefers organic and eco-friendly products...",
      "score": 0.85,
      "metadata": { "userId": "user123", "timestamp": "2024-01-15T10:30:00Z" }
    }
  ],
  "isMemoryAvailable": true
}
```

## 🧪 Sample curl Commands

### Chat with the Agent

```bash
# Ask about rewards
curl -X POST http://localhost:5080/chat \
  -H "Content-Type: application/json" \
  -d '{"message": "What are my rewards points?", "userId": "user123"}'

# Ask about profile
curl -X POST http://localhost:5080/chat \
  -H "Content-Type: application/json" \
  -d '{"message": "Tell me about my membership and preferences", "userId": "user456"}'

# Ask about recent activity
curl -X POST http://localhost:5080/chat \
  -H "Content-Type: application/json" \
  -d '{"message": "Show me my recent purchases", "userId": "user123"}'

# Complex query (agent will use multiple tools)
curl -X POST http://localhost:5080/chat \
  -H "Content-Type: application/json" \
  -d '{"message": "Give me a summary of my account status, rewards, and what I have been buying lately", "userId": "user123"}'
```

### Windows PowerShell Examples

```powershell
# Chat request
$body = @{
    message = "What are my rewards points?"
    userId = "user123"
} | ConvertTo-Json

Invoke-RestMethod -Method Post -Uri "http://localhost:5080/chat" `
    -ContentType "application/json" -Body $body

# Memory ingest
$ingestBody = @{
    userId = "user123"
    text = "Customer prefers premium brands and shops frequently on mobile app."
} | ConvertTo-Json

Invoke-RestMethod -Method Post -Uri "http://localhost:5080/memory/ingest" `
    -ContentType "application/json" -Body $ingestBody

# Memory query
$queryBody = @{
    userId = "user123"
    query = "shopping preferences"
} | ConvertTo-Json

Invoke-RestMethod -Method Post -Uri "http://localhost:5080/memory/query" `
    -ContentType "application/json" -Body $queryBody
```

## ⚙️ Configuration

Configuration is managed via `appsettings.json`:

```json
{
  "Ollama": {
    "Endpoint": "http://localhost:11434/v1",
    "ChatModel": "llama3",
    "EmbeddingModel": "nomic-embed-text",
    "ApiKey": "ollama"
  },
  "Chroma": {
    "Endpoint": "http://localhost:8000",
    "CollectionPrefix": "user_memory_"
  },
  "Memory": {
    "TopK": 3,
    "ChunkSize": 500,
    "ChunkOverlap": 50,
    "MinRelevanceScore": 0.5
  }
}
```

## 🔌 Available Plugins (Tools)

| Plugin | Function | Description |
|--------|----------|-------------|
| UserProfilePlugin | `GetUserProfile(userId)` | Returns user preferences, segments, and membership tier |
| RewardsPlugin | `GetRewardsBalance(userId)` | Returns points balance, tier status, and expiring points |
| ActivityPlugin | `GetRecentActivity(userId)` | Returns recent purchase history and transactions |

> Note: Current implementation uses fake/mock data for demonstration. Replace with real data sources for production.

## 📁 Project Structure

```
SmartRetail.Agentic/
├── src/
│   ├── SmartRetail.Agentic.Api/           # Minimal API endpoints
│   │   ├── Program.cs                      # API configuration & endpoints
│   │   └── appsettings.json               # Configuration
│   │
│   ├── SmartRetail.Agentic.Application/   # Business logic
│   │   ├── Plugins/                        # Semantic Kernel plugins
│   │   │   ├── UserProfilePlugin.cs
│   │   │   ├── RewardsPlugin.cs
│   │   │   └── ActivityPlugin.cs
│   │   └── Agents/
│   │       └── SmartRetailAgent.cs        # Main agent orchestration
│   │
│   ├── SmartRetail.Agentic.Domain/        # Domain models & interfaces
│   │   ├── Models/
│   │   │   ├── ChatRequest.cs
│   │   │   ├── ChatResponse.cs
│   │   │   └── ...
│   │   └── Interfaces/
│   │       ├── IAgentService.cs
│   │       ├── IMemoryService.cs
│   │       └── IEmbeddingService.cs
│   │
│   └── SmartRetail.Agentic.Infrastructure/ # External integrations
│       ├── Configuration/
│       │   ├── OllamaSettings.cs
│       │   ├── ChromaSettings.cs
│       │   └── MemorySettings.cs
│       ├── Services/
│       │   ├── SemanticKernelEmbeddingService.cs
│       │   └── ChromaMemoryService.cs
│       └── DependencyInjection.cs
│
├── docker/
│   ├── pull-models.sh                     # Linux/macOS model pull script
│   ├── pull-models.ps1                    # Windows model pull script
│   └── healthcheck.sh                     # Service health check
│
├── docker-compose.yml                      # Ollama + ChromaDB services
├── SmartRetail.Agentic.sln                # Solution file
└── README.md                              # This file
```

## 🛠️ Development

### Building the Solution

```bash
dotnet build SmartRetail.Agentic.sln
```

### Running Tests

```bash
dotnet test SmartRetail.Agentic.sln
```

### Stopping Docker Services

```bash
docker compose down
```

To remove volumes (clears all data):
```bash
docker compose down -v
```

## 🔍 Troubleshooting

### Ollama Connection Issues

1. Ensure Docker is running
2. Check if Ollama container is healthy: `docker ps`
3. Verify models are pulled: `curl http://localhost:11434/api/tags`

### ChromaDB Connection Issues

1. Check ChromaDB container: `docker logs smartretail-chroma`
2. Verify heartbeat: `curl http://localhost:8000/api/v1/heartbeat`

### Slow First Response

The first request may take longer as Ollama loads the model into memory. Subsequent requests will be faster.

### GPU Support

The docker-compose.yml includes GPU configuration for NVIDIA GPUs. If you don't have an NVIDIA GPU, remove the `deploy` section from the ollama service - it will fall back to CPU (slower but functional).

## 📄 License

MIT License - feel free to use this as a starting point for your own projects.

## 🤝 Contributing

Contributions welcome! Please open an issue or PR.
