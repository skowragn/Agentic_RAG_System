# Architectural Evolution: From Event-Driven Document Discovery & Management System to Agentic RAG & MCP

This document illustrates the iterative evolution of the **Cloud-Native Document Discovery & Management System**. Rather than introducing autonomous AI agents and distributed protocols in a single high-risk deployment, the architecture scales across four distinct maturity phases—preserving **Microsoft Entra ID**, **RBAC**, and **network isolation** boundaries at every step.

---

## 1. Evolution Overview Matrix

| Dimension | Phase 0: Event-Driven Document Discovery & Management System (Baseline) | Phase 1: Classic RAG (Linear Content Search) | Phase 2: Agentic RAG (Semantic Kernel Orchestration) | Phase 3: Agentic RAG + MCP (Target State) |
| :--- | :--- | :--- | :--- | :--- |
| **Core AI Component** | None (Deterministic UI, SQL & Blob retrieval) | **RAG App** (Azure Function) + Linear LLM Chain | **AI Agent App** with **Semantic Kernel** | **Agent Orchestrator** + **MCP Client** (Azure AI Foundry) |
| **Search & Retrieval Mechanism** | Metadata queries in **Azure SQL** (and lexical index) + Full file download/preview from **Azure Blob Storage** | **Hybrid Search** (BM25 + Semantic Vector Search) + Blob file download via Web API | Multi-step iterative search & query decomposition + Blob file retrieval | Two-phase retrieval: Semantic Index + Agent-driven raw file extraction from **Azure Blob Storage** |
| **Data & Legacy Access** | Async sync via Durable Functions & Service Bus | Read-only queries to Azure AI Search, SQL & Blob | Direct SDK/API calls from the Agent App | Decoupled **MCP Servers** (`AI Search/Blob` & `ECM/CRM`) |
| **Security Enforcement** | Entra ID RBAC + SignalR scoped groups | **Document-Level Security Trimming** in AI Search | Entra ID JWT propagation across agent reasoning steps | Zero-trust **Private Endpoints**, MCP subnets & per-tool JWT validation |
| **Primary Limitation** | Cannot search inside document contents without opening files | Struggles with complex multi-document reasoning | Tightly coupled tool integrations inside agent code | *Target Enterprise Architecture (Full Autonomy & Auditability)* |

---

## 2. Step-by-Step Architectural Progression

### Phase 0: Baseline — Event-Driven Metadata Document Discovery & Management System
* **Architecture:** Existing foundation built on **Azure Front Door (WAF)**, **Blazor UI**, **API Management**, and **ASP.NET Core 10 Web API**. **Azure Durable Functions** copy files from **ECM/CRM** to **Azure Blob Storage**, while **Azure Service Bus** and **Azure SignalR** synchronize metadata updates to **Azure SQL Database** and the UI in real time.
* **Search & Document Access:**
  * **Metadata Discovery:** Users search and filter documents by structured metadata (Title, Author, Version, Tags) directly against **Azure SQL Database** (supported by lexical indexing in **Azure AI Search**).
  * **Full File Retrieval:** Once a document is located via metadata, the **ASP.NET Core Web API** fetches the complete binary file from **Azure Blob Storage** so the user can preview or download it in the Blazor UI.
* **Why Evolve:** External partners cannot ask natural language questions about the technical content hidden inside engineering schemas or PDFs without manually downloading and reading every matching file.

---

### Phase 1: Classic RAG — Linear Semantic Content Search

<img width="2236" height="1014" alt="image" src="https://github.com/user-attachments/assets/1289f012-c6a8-4cf1-8769-73fe54f883e3" />


* **What Changes:**
  * **Ingestion Upgrade:** Azure AI Search indexers parse document contents from **Azure Blob Storage**, generate vector embeddings, and enable **Semantic Search** alongside existing SQL metadata queries.
  * **Linear RAG App:** Traffic from **API Management** is routed to a dedicated **RAG App** (Azure Function). It executes a single-shot semantic query against **Azure AI Search** and sends the top-K chunks via REST to **Azure AI Foundry (LLMs)**.
  * **Full File Access Maintained:** Standard metadata searches in **Azure SQL** and full-document previews/downloads from **Azure Blob Storage** remain unchanged via the **App Service Web API**.
  * **Security Trimming:** User and group claims from **Microsoft Entra ID** are enforced directly within Azure AI Search filters, ensuring users only retrieve chunks from documents they are authorized to view.
* **Architectural Bottleneck:** A single-pass retrieval pipeline fails when users ask complex, multi-part engineering questions (e.g., cross-referencing multiple schemas) or when retrieved chunks lack sufficient surrounding context.

---

### Phase 2: Agentic RAG — Cognitive Reasoning with Semantic Kernel
<img width="2248" height="1130" alt="image" src="https://github.com/user-attachments/assets/e280950c-d344-4178-9b67-e6c5240e4d51" />

* **What Changes:**
  * **Agentic Orchestration:** The linear RAG function evolves into an **AI Agent App powered by Semantic Kernel**, interacting with autonomous **AI Agents** and LLMs inside **Azure AI Foundry**.
  * **Query Decomposition & Self-Reflection:** Instead of running one static search, the agent breaks complex user prompts into targeted sub-queries, evaluates the relevance of retrieved results, and iteratively refines its search strategy before synthesizing an answer.
  * **Dual-Path Routing:** Deterministic metadata queries (**Azure SQL**) and direct file downloads/previews (**Azure Blob Storage**) stay on the fast **App Service Web API** path, while conceptual content questions route to the AI Agent layer.
* **Architectural Bottleneck:** Tool connectors (AI Search, Blob Storage, and potential ECM/CRM checks) are tightly coupled to the agent's application code. Exposing direct connection strings or broad API credentials to the orchestration layer increases security and maintenance overhead.

---

### Phase 3: Agentic RAG + MCP Servers — Standardized & Decoupled Ecosystem (Target State)
<img width="2199" height="1227" alt="image" src="https://github.com/user-attachments/assets/7587afa8-19f6-4547-8cbf-668d2beb3982" />


* **What Changes:**
  * **Model Context Protocol (MCP) Adoption:** The orchestration layer embeds an **MCP Client** (running inside Azure AI Foundry / Semantic Kernel Orchestrator) that communicates with isolated **MCP Servers** over SSE/HTTP using **JSON-RPC**.
  * **MCP Server #1 (Knowledge Base & Deep Context):** Connects to **Azure AI Search** for Security-Trimmed Hybrid Search and conditionally pulls raw source files directly from **Azure Blob Storage** via Private Endpoints when the agent requires deep, full-document validation beyond indexed chunks.
  * **MCP Server #2 (Live Legacy Connector):** Exposes strictly scoped, read-only tools (e.g., `get_latest_document_status`) over **ECM/CRM SOAP & REST endpoints**, enabling the agent to verify document recency without waiting for batch sync cycles.
  * **Real-Time Streaming:** Grounded responses with inline source citations are streamed incrementally back to the **Blazor UI** via **Azure SignalR Service**.

---

## 3. Summary of Key Architectural Gains

1. **Zero-Trust Security Progression:** Evolved from perimeter RBAC (Phase 0) to index-level Security Trimming (Phase 1), culminating in isolated **MCP subnets** where the LLM never holds direct database or legacy credentials (Phase 3).
2. **Deterministic vs. Cognitive Split:** Preserved high-speed, low-cost REST/SQL paths for metadata filtering and direct **Azure Blob Storage** file downloads, while reserving multi-step LLM reasoning exclusively for complex content discovery.
3. **Plug & Play Extensibility:** Adding future enterprise data sources (e.g., ERP or ticketing systems) only requires deploying a new **MCP Server**, without modifying the core Blazor UI, Web API, or Foundry orchestration logic.
Używaj kodu z rozwagą.

