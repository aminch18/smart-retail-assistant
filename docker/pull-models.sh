#!/bin/bash

# Pull models for SmartRetail.Agentic
# This script pulls the required models from Ollama

set -e

OLLAMA_HOST="${OLLAMA_HOST:-http://localhost:11434}"

echo "========================================"
echo "SmartRetail.Agentic - Model Pull Script"
echo "========================================"
echo ""
echo "Ollama Host: $OLLAMA_HOST"
echo ""

# Function to pull a model
pull_model() {
    local model=$1
    echo "Pulling model: $model..."
    curl -X POST "$OLLAMA_HOST/api/pull" \
        -H "Content-Type: application/json" \
        -d "{\"name\": \"$model\"}" \
        --no-buffer
    echo ""
    echo "✓ Model $model pulled successfully"
    echo ""
}

# Check if Ollama is running
echo "Checking Ollama availability..."
if ! curl -s "$OLLAMA_HOST/api/tags" > /dev/null 2>&1; then
    echo "ERROR: Ollama is not running at $OLLAMA_HOST"
    echo "Please ensure Docker is running and execute: docker compose up -d"
    exit 1
fi
echo "✓ Ollama is running"
echo ""

# Pull required models
echo "Pulling required models..."
echo ""

# Chat model
pull_model "llama3"

# Embedding model
pull_model "nomic-embed-text"

echo "========================================"
echo "All models pulled successfully!"
echo "========================================"
echo ""
echo "Available models:"
curl -s "$OLLAMA_HOST/api/tags" | grep -o '"name":"[^"]*"' | cut -d'"' -f4
