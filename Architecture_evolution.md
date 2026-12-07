# Architectural Evolution: From Event-Driven Document Discovery & Management System to Agentic RAG & MCP

This document illustrates the iterative evolution of the **Cloud-Native Document Discovery & Management System**. Rather than introducing autonomous AI agents and distributed protocols in a single high-risk deployment, the architecture scales across four distinct maturity phases—preserving **Microsoft Entra ID**, **RBAC**, and **network isolation** boundaries at every step.

---
## 1. Evolution Overview Matrix

| Dimension | Phase 0: Scheduled Polling & Lexical Discovery (Baseline) | Phase 1: Event-Driven & Classic RAG | Phase 2: Agentic RAG (Semantic Kernel Orchestration) | Phase 3: Agentic RAG + MCP (Target State) |
| :--- | :--- | :--- | :--- | :--- |
| **Core AI Component** | None (Deterministic UI, SQL metadata & Lexical Search) | **RAG App** (Azure Function) + Linear LLM Chain + Document Intelligence | **AI Agent App** with **Semantic Kernel** | **Agent Orchestrator** + **MCP Client** (Azure AI Foundry) |
| **Search & Retrieval Mechanism** | Metadata queries in **Azure SQL** + **Lexical (BM25) Search** + Full file download/preview from **Azure Blob Storage** | **Hybrid Search** (BM25 + Semantic Vector Search) + Blob file download via Web API | Multi-step iterative search & query decomposition + Blob file retrieval | Two-phase retrieval: Hybrid Index + Agent-driven **Parent Document Retrieval** from **Azure Blob Storage** |
| **Ingestion & Legacy Access** | Periodic **Timer-Triggered Durable Functions** polling ECM/CRM (`LastModified`) + on-demand HTTP trigger | **Event-Driven Claim-Check** via **Azure Service Bus** (Peek-Lock/DLQ) + **Azure SignalR** real-time UI sync | Event-driven ingestion + Direct SDK/API calls from the Agent App | Event-driven ingestion + Decoupled **Isolated MCP Servers** (`Knowledge Base` & `Legacy Read-Only`) |
| **Security Enforcement** | Entra ID RBAC + VNet Private Endpoints + User Managed Identity | **Document-Level Security Trimming** in AI Search + SignalR scoped groups | Entra ID JWT propagation across agent reasoning steps | Zero-trust **Private Endpoints**, isolated MCP subnets & per-tool JWT validation |
| **Primary Limitation** | Polling latency/overhead; cannot ask natural language questions across complex schemas or tables | Struggles with complex multi-document reasoning and dynamic tool selection | Tightly coupled tool integrations inside agent code | *Target Enterprise Architecture (Full Autonomy, Reuse & Auditability)* |

---

## 2. Step-by-Step Architectural Progression

### Phase 0: Baseline — Scheduled Polling & Lexical Document Discovery
* **Architecture:** Existing foundation built on Azure Front Door (WAF), Application Gateway, Blazor UI, API Management, and ASP.NET Core Web API. Background **Timer-Triggered Azure Durable Functions** periodically poll the legacy ECM/CRM system for modified documents, copy raw files to **Azure Blob Storage**, persist structured metadata in **Azure SQL Database**, and maintain basic keyword/lexical indexes in **Azure AI Search**.
* **Search & Document Access:**
  * *Metadata & Lexical Discovery:* Users filter documents by structured metadata (Title, Author, Version, Tags) against **Azure SQL Database** or perform basic keyword/BM25 searches against **Azure AI Search** (enforced by Entra ID permissions).
  * *Full File Retrieval:* Once a document is located, the ASP.NET Core Web API fetches the complete binary file from **Azure Blob Storage** via Private Endpoints so the user can preview or download it in the Blazor UI.
* **Why Evolve:** Scheduled polling creates unnecessary load on the legacy ECM/CRM and introduces synchronization delays. Furthermore, external partners cannot ask natural language questions about complex engineering schemas, tables, or PDFs without manually downloading and reading every matching file.

<img width="1074" height="521" alt="image" src="https://github.com/user-attachments/assets/954d9f21-8ec9-423a-81f4-241db056c828" />

_Fig 1. Phase 0 - Baseline Physical Architecture_

<img width="905" height="564" alt="image" src="https://github.com/user-attachments/assets/b33b4c83-2644-4a83-806e-6817b597bae2" />

_Fig 2. Phase 0 - Baseline Logical Architecture_

---

### Phase 1: Classic RAG — Linear Semantic Content Search

<img width="1212" height="557" alt="image" src="https://github.com/user-attachments/assets/c895538e-3a11-468d-939d-4f69e3a9233d" />

_Fig 3. Phase 1 - Event Driven Architecture, Semantic Search and Agents (TO-BE)_

### Phase 1: Event-Driven Modernization — Real-Time Ingestion & UI Sync
* **Architecture:** Replaces frequent timer polling with an **Event-Driven Claim-Check pattern** powered by **Azure Service Bus** (with Peek-Lock and Dead-Letter Queue resilience) and **Azure SignalR Service**. When a document is created or updated in ECM/CRM, a lightweight metadata event (`DocumentID`, `Version`) triggers **Azure Durable Functions** to fetch the binary file and Entra ID ACLs, store them in **Azure Blob Storage**, update **Azure SQL**, and push real-time notifications to the Blazor UI via **SignalR** (retaining a lightweight nightly reconciliation job as a fallback).
* **Why Evolve:** Eliminates polling overhead and delivers near real-time document availability, laying a reliable event-driven foundation for asynchronous AI enrichment and indexing.

<img width="1196" height="531" alt="image" src="https://github.com/user-attachments/assets/72fcfd37-e39a-4078-b0d3-a0d5fc360a22" />

_Fig 4. Phase 1a - Real-Time Ingestion & UI Sync & RAG/Semantic Search/LLMs_

* **What Changes:**
  * **Ingestion Upgrade:** Azure AI Search indexers parse document contents from **Azure Blob Storage**, generate vector embeddings, and enable **Semantic Search** alongside existing SQL metadata queries.
  * **Linear RAG App:** Traffic from **API Management** is routed to a dedicated **RAG App** (Azure Function). It executes a single-shot semantic query against **Azure AI Search** and sends the top-K chunks via REST to **Azure AI Foundry (LLMs)**.
  * **Full File Access Maintained:** Standard metadata searches in **Azure SQL** and full-document previews/downloads from **Azure Blob Storage** remain unchanged via the **App Service Web API**.
  * **Security Trimming:** User and group claims from **Microsoft Entra ID** are enforced directly within Azure AI Search filters, ensuring users only retrieve chunks from documents they are authorized to view.
* **Architectural Bottleneck:** A single-pass retrieval pipeline fails when users ask complex, multi-part engineering questions (e.g., cross-referencing multiple schemas) or when retrieved chunks lack sufficient surrounding context.

---

### Phase 1b: Agentic RAG — Cognitive Reasoning with Semantic Kernel

<img width="1185" height="553" alt="image" src="https://github.com/user-attachments/assets/63e61f8c-f91b-4228-a9f8-542e0a837634" />

_Fig 5. Phase 1b - Agentic RAG with Agents Orchestator with Semantic Kernel_

* **What Changes:**
  * **Agentic Orchestration:** The linear RAG function evolves into an **AI Agent App powered by Semantic Kernel**, interacting with autonomous **AI Agents** and LLMs inside **Azure AI Foundry**.
  * **Query Decomposition & Self-Reflection:** Instead of running one static search, the agent breaks complex user prompts into targeted sub-queries, evaluates the relevance of retrieved results, and iteratively refines its search strategy before synthesizing an answer.
  * **Dual-Path Routing:** Deterministic metadata queries (**Azure SQL**) and direct file downloads/previews (**Azure Blob Storage**) stay on the fast **App Service Web API** path, while conceptual content questions route to the AI Agent layer.
* **Architectural Bottleneck:** Tool connectors (AI Search, Blob Storage, and potential ECM/CRM checks) are tightly coupled to the agent's application code. Exposing direct connection strings or broad API credentials to the orchestration layer increases security and maintenance overhead.

---

### Phase 2: Agentic RAG & MCP Servers — Standardized & Decoupled Ecosystem (Target Architecture TO-BE)

<img width="1085" height="569" alt="image" src="https://github.com/user-attachments/assets/9cb02ed6-fbbf-4161-b751-060d50b24d51" />
 
  _Fig 6. Phase 2 - Target Physical Archietcture - Agentic RAG & MCP Servers_

 <img width="1037" height="512" alt="image" src="https://github.com/user-attachments/assets/76dd316c-ccc6-4d75-a282-38f4c7a2d69a" />
  
  _Fig 7. Phase 2 - Target Physical Archietcture - Agentic RAG & MCP Servers_

<img width="1008" height="545" alt="image" src="https://github.com/user-attachments/assets/3f62399b-0579-400c-9c97-c6d98ca36b3e" />

 _Fig 8. Phase 2 - Target Logical Archietcture - Agentic RAG & MCP Servers (Event-Driven, Hybrid RAG and Zero-Trust MCP_
 
 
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
