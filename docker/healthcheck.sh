#!/bin/bash

# Health check script for SmartRetail.Agentic services

set -e

OLLAMA_HOST="${OLLAMA_HOST:-http://localhost:11434}"
CHROMA_HOST="${CHROMA_HOST:-http://localhost:8000}"

echo "========================================"
echo "SmartRetail.Agentic - Health Check"
echo "========================================"
echo ""

# Check Ollama
echo "Checking Ollama at $OLLAMA_HOST..."
if curl -s "$OLLAMA_HOST/api/tags" > /dev/null 2>&1; then
    echo "✓ Ollama is healthy"
    
    # Check for required models
    echo "  Checking for required models..."
    MODELS=$(curl -s "$OLLAMA_HOST/api/tags")
    
    if echo "$MODELS" | grep -q "llama3"; then
        echo "  ✓ llama3 model is available"
    else
        echo "  ✗ llama3 model is NOT available - run pull-models.sh"
    fi
    
    if echo "$MODELS" | grep -q "nomic-embed-text"; then
        echo "  ✓ nomic-embed-text model is available"
    else
        echo "  ✗ nomic-embed-text model is NOT available - run pull-models.sh"
    fi
else
    echo "✗ Ollama is NOT running"
fi
echo ""

# Check ChromaDB
echo "Checking ChromaDB at $CHROMA_HOST..."
if curl -s "$CHROMA_HOST/api/v1/heartbeat" > /dev/null 2>&1; then
    echo "✓ ChromaDB is healthy"
else
    echo "✗ ChromaDB is NOT running"
fi
echo ""

echo "========================================"
echo "Health check complete"
echo "========================================"
