# Agentic AI Lessons Learned

A summary of key concepts, challenges, and architectural patterns discovered while building the SmartRetail Assistant with .NET 8, Ollama, and Semantic Kernel.

---

## 1. The Core Challenge: Local Tool Calling
**Problem:** Connecting a local LLM (like `llama3.1` running in Ollama) to C# code ("Tools") is not automatic. The Semantic Kernel connector for Ollama is currently experimental and often fails to map the model's intent to code execution.

**Solution:** We implemented a **Manual Agent Loop** in `AgentService.cs` that bypasses the experimental connector.

### The "Brain" vs. "Hands" Separation
It is critical to understand that the LLM (Brain) and your Code (Hands) are **completely disconnected**.

1.  **Input (The Menu):** You must send a text/JSON description of your tools to the LLM.
    *   *LLM sees:* `"Name": "GetUserProfile", "Description": "Get user details..."`
    *   *LLM DOES NOT see:* Your C# class, database, or logic.
2.  **Output (The Decision):** The LLM returns a text instruction.
    *   *LLM says:* `{"tool": "GetUserProfile", "args": {"id": "123"}}`
3.  **Execution (The Work):** Your code (the `AgentService`) MUST intercept this JSON, find the matching C# method, execute it, and feed the result back.

**Key Takeaway:** The "Agent" is just a **loop** that serializes C# methods into JSON (for the LLM) and deserializes JSON into C# calls (for execution).

---

## 2. Architectures: From Simple to Advanced

### Level 1: The "God Agent" (Current Implementation)
One single Agent knows every tool in the system.
*   **Pros:** Simple to implement.
*   **Cons:** As tools grow (50+), the LLM gets confused/hallucinates.
*   **Flow:** `User -> Agent -> [Tool A, Tool B, Tool C...]`

### Level 2: The Router Pattern (Recommended Next Step)
A simplified "Triage" agent decides which expert to call.
*   **Router:** "Is this about Shopping or Support?"
*   **Profile Agent:** Knows `GetUserProfile`, `GetRewards`.
*   **Shopping Agent:** Knows `SearchProducts`, `PlaceOrder`.
*   **Benefit:** The *Shopping Agent* literally cannot delete a user account because it doesn't have that tool. This guarantees safety.

### Level 3: Semantic Kernel Multi-Agent
Using the `Microsoft.SemanticKernel.Agents` package to define a "Group Chat".
*   **Mechanism:** You define a `SelectionStrategy` (the Router logic).
*   **Magic:** The Kernel automatically picks the next speaker based on conversation history.

---

## 3. Implementation Patterns

### The "Manual" Pattern (Robust for Local LLMs)
What we built today. robust because we control the exact byte-for-byte JSON format sent to Ollama.
```csharp
// 1. Manually define tool spec
var tools = new List<Tool> { new Tool("Name", "Desc") };
// 2. Call API directly
var response = await httpClient.PostAsync(ollamaUrl, request);
// 3. Manually switch/execute
if (response.Tool == "X")ExecuteX();
```

### The "Semantic Kernel" Pattern (Goal State)
How code looks when connectors are stable.
```csharp
// 1. Register Plugins
kernel.Plugins.AddFromType<MyPlugin>();
// 2. Auto-Execute
var settings = new settings { ToolCallBehavior = ToolCallBehavior.AutoInvokeKernelFunctions };
var result = await kernel.InvokePromptAsync(input, settings);
```

---

## 4. Debugging & Verification
**How to prove the LLM is using tools?**
*   **The "Secret Codename" Test:** Modify a tool to return a unique value (e.g., "Agent 007") that the LLM *cannot* guess. If the LLM generates that value in the final answer, it **must** have executed the C# code.
*   **Logs:** Always log the `ToolsUsed` array.
*   **JSON Format:** `llama3.1` is strict. If the tool definition JSON is slightly wrong, it ignores it and hallucinates. Direct API control fixes this.
