# Specialized Multi-Agent Architecture

This document describes how to refactor the SmartRetail assistant into a modular, multi-agent system. This improves accuracy by limiting the number of tools each agent needs to "know" about.

## 1. High-Level Design

```mermaid
graph TD
    UserInput["User Input"] --> RouterAgent
    
    subgraph "Routing Layer"
        RouterAgent["Router Agent (Triage)"]
    end
    
    RouterAgent -- "Category: Profile" --> ProfileAgent
    RouterAgent -- "Category: Shopping" --> ShoppingAgent
    RouterAgent -- "Category: Support" --> SupportAgent
    
    subgraph "Specialized Agents"
        ProfileAgent["Profile Agent"]
        ShoppingAgent["Shopping Agent"]
        SupportAgent["Support Agent"]
    end
    
    subgraph "Tools"
        T1["GetUserProfile"]
        T2["GetRewardsBalance"]
        T3["GetRecentActivity"]
        T4["SearchProducts"]
    end
    
    ProfileAgent --> T1
    ProfileAgent --> T2
    ShoppingAgent --> T3
    ShoppingAgent --> T4
```

---

## 2. Implementation Pattern

### Step A: Define the Agent Interface

```csharp
public interface ISpecializedAgent
{
    string Name { get; }
    Task<string> HandleRequestAsync(string userId, string message);
}
```

### Step B: The Router Agent (No Tools, Just Logic)

The router is a "Classifier". It doesn't solve the problem; it just routes it.

```csharp
public class RouterAgent
{
    // Simple prompt: "Classify the user input into one of these buckets: [PROFILE, SHOPPING, SUPPORT]"
    public async Task<ISpecializedAgent> RouteAsync(string message, IEnumerable<ISpecializedAgent> agents)
    {
        // ... Call LLM with routing prompt ...
        // Returns "PROFILE"
        return agents.First(a => a.Name == "ProfileAgent");
    }
}
```

### Step C: Specialized Agents (Focused Tools)

**1. Profile Agent**
*   **Goal**: Handle account questions.
*   **Tools**: `GetUserProfile`, `GetRewardsBalance`.
*   **Prompt**: "You are a profile assistant. Only answer questions about the user's account."

```csharp
public class ProfileAgent : ISpecializedAgent 
{
    public string Name => "ProfileAgent";
    
    public async Task<string> HandleRequestAsync(string userId, string message)
    {
         // Load ONLY Profile/Rewards plugins
         // Call LLM
         // Return answer
    }
}
```

**2. Shopping Agent**
*   **Goal**: Handle product search and orders.
*   **Tools**: `GetRecentActivity`, `SearchProducts`.
*   **Prompt**: "You are a personal shopper. Help the user find products."

### Step D: Main Orchestrator

This replaces your current `AgentService`.

```csharp
public class MainOrchestrator
{
    private readonly RouterAgent _router;
    private readonly IEnumerable<ISpecializedAgent> _agents;

    public async Task<ChatResponse> ChatAsync(string message) 
    {
        // 1. Route
        var agent = await _router.RouteAsync(message, _agents);
        
        // 2. Delegate
        var response = await agent.HandleRequestAsync(userId, message);
        
        return new ChatResponse { Answer = response, Agent = agent.Name };
    }
}
```

## 3. Benefits

1.  **Higher Accuracy**: `ProfileAgent` will never accidentally call `DeleteOrder` because it doesn't even know that tool exists.
2.  **Smaller Prompts**: You don't need to describe 50 generic tools to the LLM. You only describe 5 relevant ones.
3.  **Modular Development**: Developer A can work on `ShoppingAgent` while Developer B works on `SupportAgent` without conflicts.
