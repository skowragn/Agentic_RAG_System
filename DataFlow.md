# Agentic RAG Data Flow: Content Discovery & Deep Contextual Search

This section describes the end-to-end data flow when an external user queries the system using natural language to discover or analyze document contents. 
The process leverages an **Agentic Retrieval-Augmented Generation (RAG)** pattern orchestrated via the open-source **Model Context Protocol (MCP)** standard.

```mermaid
sequenceDiagram
    autonumber
    actor User as External User
    participant UI as Blazor UI App
    participant Client as Azure AI Foundry<br>(MCP Client / LLM Host)
    participant Server1 as MCP Server #1<br>(Azure Function / Web API)
    participant AISearch as Azure AI Search<br>(Semantic & Lexical)
    participant Blob as Azure Blob Storage<br>(Documents)

    User->>UI: Input natural language query<br>"What are the technical specs for X?"
    UI->>Client: Forward user prompt & Entra ID JWT Token
    
    Note over Client: LLM analyzes intent & plans<br>retrieval strategy (Query Decomposition)
    
    Note over Client, Server1: MCP Protocol over HTTP (SSE + POST)
    Client->>Server1: Establish SSE Connection (GET /mcp/sse)<br>[Authorization: Bearer EntraID_Token]
    Server1-->>Client: Connection Ack & SSE Stream Open

    loop Agentic Reasoning & Self-Correction Loop (Max N iterations)
        Client->>Server1: HTTP POST /mcp/query (JSON-RPC: tools/call)<br>[EntraID User Context + Sub-query]
        
        Note over Server1: Extract Entra ID claims for<br>Identity-Based Security Trimming
        Server1->>AISearch: Execute Hybrid Search API (BM25 + Vector)<br>with Security Filter via Private Endpoint
        AISearch-->>Server1: Return Top-K authorized fragments & DocumentIDs

        opt Deep Context Required (Parent Document Retrieval)
            Note over Server1: Identify DocumentIDs needing<br>wider surrounding context
            Server1->>Blob: Fetch extended chunks / source files (VNet)
            Blob-->>Server1: Return raw text content
        end

        Note over Server1: Sanitize, format & attach<br>source citations for LLM
        Server1-->>Client: Push structured context via SSE Stream (JSON-RPC)

        Note over Client: LLM evaluates context sufficiency<br>(Are facts complete? Any contradictions?)
    end

    Note over Client: Synthesize final grounded answer<br>from verified context chunks
    Client-->>UI: Stream generated answer + Inline Citations
    UI-->>User: Display real-time streaming response (SignalR/WebSockets)
```
 _Fig 1. Agentic RAG and Query Ingestion - Data Flow - User Path_
 
### Detailed Data Flow Steps:

1. **Query Ingestion & Contextual Enrichment:**
The **Blazor UI** captures a user's natural language question (e.g., *"What are the specific technical requirements for X?"*) through the browser and forwards it to **Azure AI Foundry**, passing the **Microsoft Entra ID JWT token** for identity preservation.

2. **Cognitive Intent Analysis & Tool Discovery (Reasoning):**
Acting as the **MCP Host**, **Azure AI Foundry** evaluates intent, performs **Query Decomposition**, and invokes the **MCP Client** over an SSE/HTTP connection using a **JSON-RPC** `tools/call` payload with the user's identity via an `Authorization: Bearer` header.

3. **Hybrid Search Execution with Security Trimming (Retrieval - Phase 1):** 
    **MCP Server #1 (AI Search Tool)** applies security trimming using user claims from the token and executes a **Hybrid Search** combining BM25 and semantic vector search in **Azure AI Search**.

4. **Conditional Deep Context Extraction (Retrieval - Phase 2):**
   **Azure AI Search** processes the filtered query and returns only the top-K relevant document fragments, metadata, and unique identifiers (`DocumentIDs`) that the user is explicitly authorized to see. If the AI Agent's cognitive logic requires deeper textual analysis, cross-referencing, or full-file validation, **MCP Server #1** securely connects to **Azure Blob Storage** via internal virtual networking to pull the raw source text files or extended chunks matching those verified IDs.

5. **Context Aggregation & Response Generation (Anti-Hallucination Guardrails):** 
   **MCP Server #1** sanitizes and structures the retrieved text fragments and metadata, converting them into a clean, text-rich payload specifically optimized for LLM prompting, complete with auto-generated source file citations. This structured context is transmitted back to the **MCP Client** over the open SSE stream. The LLM synthesizes the user's original query with these newly fetched, verified facts, generating a highly accurate, context-aware, and hallucination-free response. By strictly bounding the model's generation to this verified payload, the architecture enforces **deterministic grounding** and guarantees full auditability required for mission-critical enterprise engineering documentation.

6. **Real-Time Streaming Delivery (Operations):** 
   The generated natural language response, along with its precise inline citations (e.g., `[Source: Schema_Krakow_2026.pdf]`), is streamed back incrementally to minimize perceived latency. The backend immediately pushes this data stream to the **Blazor UI** in real time via **Azure SignalR Service** over WebSockets, rendering the text smoothly on the user's screen as it is being synthesized.

--------------

# Event-Driven Ingestion, Chunking & Vector Indexing Pipeline

This section details the end-to-end data ingestion and AI enrichment pipeline responsible for synchronizing documents and Access Control Lists (ACLs) from legacy ECM/CRM platforms into **Azure Blob Storage** and indexing them into **Azure AI Search** for hybrid retrieval.

---

<img width="2397" height="1237" alt="image" src="https://github.com/user-attachments/assets/c414b7b6-782a-465f-8d35-5340225f66e0" />

 
 _Fig 2. Target Logical Archietcture - Agentic RAG & MCP Servers (Event-Driven, Hybrid RAG and Zero-Trust MCP_


## End-to-End Ingestion & Indexing Sequence

```mermaid
sequenceDiagram
    autonumber
    participant ECM as Legacy ECM / CRM
    participant SB as Azure Service Bus
    participant DF as Durable Functions<br>(Orchestrator)
    participant Blob as Azure Blob Storage<br>(Raw + Metadata)
    participant SQL as Azure SQL<br>(State & Audit)
    participant DocIntel as Azure AI Document<br>Intelligence
    participant Foundry as Azure AI Foundry<br>(Embedding Model)
    participant Search as Azure AI Search<br>(Hybrid Index)

    Note over ECM, SQL: Stage 1: Deterministic File & ACL Ingestion
    ECM->>SB: Publish Event (DocID, Version, Action)
    SB->>DF: Trigger Orchestrator (Peek-Lock + Idempotency)
    DF->>ECM: Fetch Binary Stream + Entra ID ACLs (Private VNet)
    DF->>Blob: Upload File + Set Index Tags (DocID, Version, AllowedGroups)
    DF->>SQL: Upsert Document State ("Ingested" + SHA-256)

    Note over DF, Search: Stage 2: Document Cracking, Chunking & Vector Indexing
    DF->>DocIntel: Extract Layout, Tables & Headings (Markdown)
    DocIntel-->>DF: Structured Markdown + Page Numbers
    DF->>DF: Semantic Chunking (512–1024 tokens, 15% overlap)<br>+ Attach ParentDocID & AllowedGroups
    DF->>Foundry: Generate Embeddings (text-embedding-3-large)
    Foundry-->>DF: Dense Vector Embeddings [1536/3072 dims]
    DF->>Search: Purge Stale Chunks (by ParentDocID) & Upsert New Chunks<br>(BM25 Text + HNSW Vector + Security Filter)
    DF->>SQL: Update State ("Indexed") & Broadcast via SignalR
```

 _Fig 3. Event-Driven Ingestion, Chunking & Vector Indexing Pipeline Data Flow_

---

<img width="1224" height="462" alt="image" src="https://github.com/user-attachments/assets/4cc33c38-aced-400e-99ee-a4b364e9e821" />


## Stage 1: Deterministic File & ACL Synchronization (ECM to Blob Storage)

To prevent data drift and ensure strict multi-tenant security, documents are never ingested without their corresponding **Microsoft Entra ID** security group mappings.

1. **Event Capture (`Azure Service Bus`):**
   * When a document is created, updated, or deleted in the legacy ECM/CRM, a lightweight event (`DocumentID`, `Version`, `EventType`) is published to **Azure Service Bus**.
   * Duplicate events are filtered using Service Bus message de-duplication (`DocumentID + Version`).
2. **Stateful Orchestration (`Azure Durable Functions`):**
   * A Service Bus-triggered function (using the **Peek-Lock** pattern) starts a **Durable Orchestrator** to coordinate reliable execution across isolated Activity Functions.
3. **Binary & ACL Extraction (Private VNet):**
   * The extraction activity connects to the legacy ECM via a private network boundary (VNet / Private Endpoint), streaming the raw binary file (PDF, DOCX, technical schemas) alongside its current Access Control List (`allowed_groups`).
4. **Immutable Storage & Metadata Tagging (`Azure Blob Storage`):**
   * The raw document is persisted in Azure Blob Storage using a deterministic hierarchy: `{tenantId}/{sourceSystem}/{documentId}/v{version}/{filename}`.
   * **Blob Index Tags** and metadata (`doc_id`, `version`, `allowed_groups`, `sha256_hash`) are attached to support hash-based change detection and **Parent Document Retrieval**.
5. **State Tracking (`Azure SQL Database`):**
   * Document metadata, SHA-256 checksums, and ingestion status (`Ingested`) are recorded in Azure SQL for full auditability.

---

## Stage 2: Layout-Aware Chunking, Embedding & Hybrid Indexing

Once persisted in Blob Storage, the orchestrator triggers the AI enrichment workflow to prepare the document for semantic and keyword discovery.

1. **Layout-Aware Document Cracking (`Azure AI Document Intelligence`):**
   * Standard plain-text parsers break complex tables, multi-column layouts, and technical diagrams.
   * Documents are parsed using **Azure AI Document Intelligence (`prebuilt-layout`)**, converting content into clean **Markdown** while preserving table structures, section headers, and exact page numbers.
2. **Structure-Aware Semantic Chunking:**
   * Instead of fixed-size character splitting (which cuts sentences and tables in half), the Markdown output is split recursively along logical section boundaries into chunks of **512–1024 tokens** with a **15% sliding overlap** to preserve cross-paragraph context.
   * Each chunk inherits critical parent metadata (`parent_document_id`, `blob_uri`, `page_number`, `section_title`, and `allowed_groups`).
3. **Vector Embedding Generation (`Azure AI Foundry`):**
   * Chunks are batched and sent to an embedding model deployed in **Azure AI Foundry** (e.g., `text-embedding-3-large`), generating dense vector representations that capture domain semantics.
4. **Atomic Index Upsert & Stale Chunk Purge (`Azure AI Search`):**
   * **Zero Stale Data:** Before indexing a new document version, all existing chunks matching `parent_document_id` are deleted from the index to eliminate conflicting answers from outdated revisions.
   * **Hybrid Index Schema:** New chunks are upserted into **Azure AI Search** with both lexical (**BM25**) and vector (**HNSW**) fields, alongside a filterable `allowed_groups` collection (`Collection(Edm.String)`) to enforce **Identity-Based Security Trimming** at query time.
5. **Real-Time Notification (`Azure SignalR`):**
   * Azure SQL updates the document status to `Indexed`, and an event is pushed via **Azure SignalR** (scoped to the document's ACL groups) so the Blazor UI reflects the searchable document immediately.

---

## Key Architectural Guarantees

* **Zero Security Drift:** ACLs are synchronized atomically with document versions, ensuring permissions in Azure AI Search always mirror the source ECM.
* **No Outdated Revisions:** Purging previous chunks by `parent_document_id` prior to upserting guarantees the LLM never retrieves superseded specifications.
* **High Precision on Technical Docs:** Combining Markdown layout extraction with **Parent Document Retrieval** allows the AI Agent to locate relevant sections via chunk similarity and fetch full source context from Blob Storage when deeper reasoning is required.
