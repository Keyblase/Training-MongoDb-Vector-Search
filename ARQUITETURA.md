# Arquitetura da Solução - Sistema de Recomendação com MongoDB Vector Search

## Visão Geral

Este projeto é um sistema de recomendação de artigos que utiliza **MongoDB Vector Search** para encontrar conteúdos similares através de embeddings gerados por IA. A solução foi desenvolvida utilizando **.NET Aspire** como plataforma de orquestração de aplicações distribuídas.

---

## Estrutura da Solução

A solução está organizada em **três projetos principais**:

### 1. **Recommendations.Api**
**Tipo:** Web API (ASP.NET Core Minimal API)  
**Responsabilidade:** Camada de aplicação principal

Este é o coração da aplicação, responsável por:

- **Geração de Embeddings:** Processa artigos de blog, extrai conteúdo e gera vetores de embeddings usando IA
- **Busca Vetorial:** Implementa endpoints para realizar buscas por similaridade no MongoDB
- **Integração com MongoDB:** Gerencia a persistência e consulta de artigos com seus embeddings
- **Integração com IA:** Utiliza modelos de linguagem (Ollama) para geração de embeddings

#### Componentes Principais:

##### **Program.cs**
- Configura os serviços da aplicação
- Registra o cliente MongoDB
- Configura o gerador de embeddings (Ollama/Voyage-4-nano)
- Define dois endpoints principais:
  - `POST /embeddings/generate` - Gera embeddings para todos os artigos
  - `GET /article/{slug}/recommendations` - Retorna recomendações de artigos similares

##### **Articles/Article.cs**
Modelo de dados que representa um artigo no MongoDB:
- `Id`: Identificador único (ObjectId do MongoDB)
- `Url`: URL do artigo original
- `Title`: Título do artigo
- `Content`: Conteúdo textual extraído
- `Embedding`: Vetor de embeddings (float[]) para busca vetorial

##### **Articles/BlogService.cs**
Serviço responsável por:
- Fazer requisições HTTP para URLs de artigos
- Extrair título e conteúdo usando HtmlAgilityPack
- Remover conteúdo publicitário/patrocinado
- Parsear HTML para obter texto limpo

---

### 2. **Recommendations.AppHost**
**Tipo:** Aspire AppHost (.NET Aspire Orchestration)  
**Responsabilidade:** Orquestração e configuração da infraestrutura

Este projeto define toda a infraestrutura necessária para executar a aplicação:

#### **AppHost.cs**
Configura os seguintes recursos:

1. **Ollama (Servidor de IA):**
   - Container Docker com suporte a GPU
   - Volume de dados persistente
   - Hospeda o modelo de embeddings

2. **Modelo Voyage-4-nano:**
   - Modelo HuggingFace para geração de embeddings
   - Executado dentro do container Ollama

3. **MongoDB:**
   - String de conexão para o banco de dados
   - Armazena artigos e seus embeddings vetoriais

4. **API de Recomendações:**
   - Referencia o projeto Recommendations.Api
   - Aguarda inicialização do Ollama e MongoDB antes de iniciar
   - Configura dependências entre serviços

---

### 3. **Recommendations.ServiceDefaults**
**Tipo:** Class Library (Biblioteca compartilhada)  
**Responsabilidade:** Configurações padrão e observabilidade

Fornece configurações reutilizáveis para todos os serviços Aspire:

#### **Extensions.cs**
Extensões que adicionam:

- **OpenTelemetry:** 
  - Rastreamento distribuído (Traces)
  - Métricas de aplicação
  - Logs estruturados

- **Health Checks:**
  - Endpoint `/health` para verificação de saúde
  - Endpoint `/alive` para liveness probe

- **Service Discovery:**
  - Descoberta automática de serviços
  - Configuração de resiliência para HttpClients

- **Configuração Padrão de HttpClient:**
  - Retry policies
  - Circuit breakers
  - Timeouts configurados

---

## Fluxo de Dados

### 1. Geração de Embeddings
```
sitemap_urls.txt → BlogService → Extração HTML → 
→ Geração de Embedding (Ollama/Voyage-4) → MongoDB
```

1. Sistema lê URLs do arquivo `sitemap_urls.txt`
2. Para cada URL:
   - BlogService baixa o HTML
   - Extrai título e conteúdo limpo
   - Envia texto para o modelo de IA
   - Recebe vetor de embedding (float array)
   - Salva artigo completo no MongoDB (collection: articles)

### 2. Busca de Recomendações
```
URL do Artigo → Extração de Conteúdo → Geração de Embedding →
→ Vector Search no MongoDB → Top 3 Artigos Similares
```

1. Cliente fornece slug do artigo
2. Sistema busca URL correspondente
3. Gera embedding do conteúdo
4. Executa busca vetorial no MongoDB usando índice `vector_index`
5. Retorna os 3 artigos mais similares (excluindo o próprio artigo)

---

## Tecnologias Utilizadas

### Backend & Framework
- **.NET 10** - Framework principal
- **ASP.NET Core Minimal APIs** - Endpoints da API
- **.NET Aspire** - Orquestração de aplicações cloud-native

### Banco de Dados
- **MongoDB** - Banco de dados NoSQL
- **MongoDB Vector Search** - Busca por similaridade vetorial

### Inteligência Artificial
- **Ollama** - Servidor de modelos de IA local
- **Voyage-4-nano** - Modelo de embeddings (HuggingFace)
- **Microsoft.Extensions.AI** - Abstração para geradores de embeddings

### Observabilidade
- **OpenTelemetry** - Traces, métricas e logs
- **Health Checks** - Monitoramento de saúde dos serviços

### Utilitários
- **HtmlAgilityPack** - Parsing de HTML

---

## Estrutura de Pastas

```
VectorSearchMongoDb/
├── before/                          # Versão anterior (comparação)
│   └── Recommendations.Api/
│       ├── Recommendations.Api/
│       ├── Recommendations.AppHost/
│       └── Recommendations.ServiceDefaults/
│
├── after/                           # Versão atual
│   └── Recommendations.Api/
│       ├── Recommendations.Api/     # Web API principal
│       │   ├── Articles/
│       │   │   ├── Article.cs       # Modelo de dados
│       │   │   └── BlogService.cs   # Serviço de extração
│       │   ├── Program.cs           # Configuração e endpoints
│       │   └── sitemap_urls.txt     # Lista de URLs
│       │
│       ├── Recommendations.AppHost/ # Orquestrador Aspire
│       │   ├── AppHost.cs           # Definição de recursos
│       │   └── appsettings.json
│       │
│       └── Recommendations.ServiceDefaults/  # Configurações comuns
│           └── Extensions.cs        # Service defaults
│
└── README.md
```

---

## Configuração e Dependências

### Conexões Necessárias
- **MongoDB:** String de conexão configurada via Aspire (chave: "mongo")
- **Ollama:** Modelo voyage-4-nano acessível via service discovery

### Variáveis de Configuração
- `GetConnectionString("mongo")` - String de conexão do MongoDB
- Modelo de IA: "voyage-4-nano" (configurado no AppHost)

---

## Padrões Arquiteturais

### 1. **Microservices com Aspire**
- Cada serviço é independente
- Orquestração centralizada no AppHost
- Service discovery automático

### 2. **Dependency Injection**
- Todos os serviços registrados via DI
- Configuração centralizada no Program.cs

### 3. **Clean Architecture (simplificado)**
- Separação entre modelo de dados (Article)
- Serviços de negócio (BlogService)
- Endpoints de API (Program.cs)

### 4. **Vector Database Pattern**
- Embeddings armazenados junto com dados
- Índice vetorial para busca eficiente
- Busca por similaridade semântica

---

## Índice Vetorial no MongoDB

Para que a busca vetorial funcione, é necessário criar um índice no MongoDB:

```javascript
{
  "name": "vector_index",
  "type": "vectorSearch",
  "field": "embedding",
  "dimensions": <número de dimensões do modelo>,
  "similarity": "cosine" // ou "euclidean"
}
```

---

## Endpoints da API

### `POST /embeddings/generate`
**Descrição:** Processa todos os artigos do sitemap e gera embeddings  
**Entrada:** Nenhuma (lê de sitemap_urls.txt)  
**Saída:** HTTP 200 OK após processar todos os artigos

### `GET /article/{slug}/recommendations`
**Descrição:** Retorna artigos similares ao especificado  
**Entrada:** `slug` - Slug do artigo na URL  
**Saída:**
```json
{
  "articleUrl": "https://...",
  "title": "Título do artigo",
  "recommendations": [
    { "title": "Artigo similar 1", "url": "https://..." },
    { "title": "Artigo similar 2", "url": "https://..." },
    { "title": "Artigo similar 3", "url": "https://..." }
  ]
}
```

---

## Vantagens da Arquitetura

1. **Escalabilidade:** Serviços independentes podem escalar separadamente
2. **Observabilidade:** OpenTelemetry integrado desde o início
3. **Resiliência:** Service defaults incluem retry e circuit breaker
4. **Desenvolvimento Local:** Aspire facilita execução de todos os componentes
5. **Busca Inteligente:** Vector search permite recomendações semânticas precisas
6. **Manutenibilidade:** Código organizado e separação de responsabilidades

---

## Possíveis Melhorias Futuras

- [ ] Adicionar cache para embeddings já processados
- [ ] Implementar batch processing para grande volume de artigos
- [ ] Adicionar autenticação e autorização
- [ ] Criar interface web para visualizar recomendações
- [ ] Implementar versionamento de embeddings
- [ ] Adicionar testes unitários e de integração
- [ ] Configurar CI/CD pipeline
- [ ] Adicionar rate limiting nos endpoints
