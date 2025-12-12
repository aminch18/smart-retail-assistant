# Pull models for SmartRetail.Agentic (Windows PowerShell)
$ErrorActionPreference = "Stop"
$OllamaHost = "http://localhost:11434"

Write-Host "Pulling llama3 model..."
docker exec smartretail-ollama ollama pull llama3

Write-Host "Pulling nomic-embed-text model..."
docker exec smartretail-ollama ollama pull nomic-embed-text

Write-Host "Done! Available models:"
docker exec smartretail-ollama ollama list