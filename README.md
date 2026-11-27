# ArqIACentralSuporte

Central de Suporte de TI baseada em arquitetura multiagente com **.NET 10**, integrando **OpenAI**, comunicação entre agentes via **A2A (Agent-to-Agent)** e execução de ferramentas via **MCP (Model Context Protocol)**.

## Visão Geral

O projeto demonstra uma arquitetura desacoplada de agentes de IA dividida em três APIs ASP.NET Core e um servidor SMTP local para testes:

1. **Triagem e Atendimento Geral (`Api.Suporte`)**: recebe a solicitação do usuário e usa um agente com saída estruturada (JSON Schema) para decidir se responde diretamente (dúvidas gerais de suporte) ou delega para um especialista técnico.
2. **Especialista de Operações (`Api.Operacoes`)**: expõe um agente compatível com o protocolo **A2A** (Agent Card + JSON-RPC 1.0) para orientar incidentes técnicos internos (ex.: procedimentos `OP-17` de fila de faturamento e `OP-24` de indisponibilidade do ERP).
3. **Envio de E-mails (`Api.Mensagem`)**: expõe um servidor **MCP** com a ferramenta `enviar_email`, acionada pela `Api.Suporte` quando o solicitante pede uma cópia da resposta por e-mail.
4. **Mailpit (`docker-compose.yml`)**: captura localmente os e-mails enviados via SMTP para visualização em interface web.

## Arquitetura

```mermaid
flowchart LR
    Cliente["Cliente / Swagger"] -->|POST /api/suporte/solicitacoes| Suporte["Api.Suporte (:5073)"]
    Suporte -->|Classificação / Resposta| OpenAI1["OpenAI API"]
    Suporte -->|A2A JSON-RPC (:5102/a2a/operacoes)| Operacoes["Api.Operacoes (:5102)"]
    Operacoes -->|Orientação técnica| OpenAI2["OpenAI API"]
    Suporte -->|MCP HTTP (:5214/mcp) - enviar_email| Mensagem["Api.Mensagem (:5214)"]
    Mensagem -->|SMTP :1025| Mailpit["Mailpit (Web :8025)"]
```

## Serviços e Portas

| Serviço | Projeto / Container | Endereço | Protocolo / Papel |
| :--- | :--- | :--- | :--- |
| **Api.Suporte** | `Api.Suporte/Api.Suporte.csproj` | `http://localhost:5073` | REST + Swagger (`/swagger`) — Orquestrador e agente de triagem |
| **Api.Operacoes** | `Api.Operacoes/Api.Operacoes.csproj` | `http://localhost:5102` | A2A (`/a2a/operacoes` e Agent Card well-known) — Agente especialista |
| **Api.Mensagem** | `Api.Mensagem/Api.Mensagens.csproj` | `http://localhost:5214` | MCP (`/mcp`) — Ferramenta `enviar_email` |
| **Mailpit** | `docker-compose.yml` | SMTP `localhost:1025` / UI `http://localhost:8025` | Servidor SMTP local para inspeção de e-mails |

## Tecnologias Utilizadas

- **.NET 10** / ASP.NET Core Minimal APIs
- **OpenAI .NET SDK** (`OpenAI`)
- **A2A Protocol** (`A2A`, `A2A.AspNetCore`)
- **Model Context Protocol** (`ModelContextProtocol.Core`, `ModelContextProtocol.AspNetCore`)
- **Swagger / OpenAPI** (`Swashbuckle.AspNetCore`, `Microsoft.AspNetCore.OpenApi`)
- **Docker Compose** + **Mailpit**

## Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/)
- [Docker](https://www.docker.com/) (para subir o Mailpit)
- Chave de API da OpenAI

## Configuração

O modelo da OpenAI é definido em `OpenAI:Modelo` nos arquivos `appsettings.json` de `Api.Suporte` e `Api.Operacoes`.

A chave da API (`OpenAI:ApiKey`) deve ser fornecida via **variável de ambiente** `OpenAI__ApiKey` (o ASP.NET Core mapeia `__` para `:` automaticamente), evitando versionar segredos no Git:

**PowerShell (Windows):**

```powershell
# Persistente para o usuário atual (reabra o terminal/IDE após executar)
[Environment]::SetEnvironmentVariable("OpenAI__ApiKey", "SUA_CHAVE_OPENAI", "User")

# Ou apenas na sessão atual
$env:OpenAI__ApiKey = "SUA_CHAVE_OPENAI"
```

**Linux / macOS:**

```bash
export OpenAI__ApiKey="SUA_CHAVE_OPENAI"
```

Alternativamente, você pode usar `dotnet user-secrets`:

```bash
dotnet user-secrets init --project Api.Suporte
dotnet user-secrets set "OpenAI:ApiKey" "SUA_CHAVE_OPENAI" --project Api.Suporte

dotnet user-secrets init --project Api.Operacoes
dotnet user-secrets set "OpenAI:ApiKey" "SUA_CHAVE_OPENAI" --project Api.Operacoes
```

## Como Executar

### 1. Subir o Mailpit

```bash
docker compose up -d
```

Interface web do Mailpit disponível em: `http://localhost:8025`

### 2. Iniciar as APIs

Em três terminais separados (ou configurando inicialização múltipla pela solução `ArqIACentralSuporte.slnx` no Visual Studio):

```bash
dotnet run --project Api.Mensagem/Api.Mensagens.csproj
```

```bash
dotnet run --project Api.Operacoes/Api.Operacoes.csproj
```

```bash
dotnet run --project Api.Suporte/Api.Suporte.csproj
```

### 3. Testar via Swagger ou HTTP

Acesse o Swagger da `Api.Suporte` em `http://localhost:5073/swagger` ou envie requisições para `POST http://localhost:5073/api/suporte/solicitacoes`.

## Exemplos de Uso

### Dúvida geral (atendida diretamente pela `Api.Suporte`)

```bash
curl -X POST http://localhost:5073/api/suporte/solicitacoes \
  -H "Content-Type: application/json" \
  -d '{
    "pergunta": "Qual o horário de atendimento do suporte e onde abro chamado?",
    "emailParaCopia": null
  }'
```

### Incidente técnico (delegado via A2A para `Api.Operacoes` + cópia via MCP)

```bash
curl -X POST http://localhost:5073/api/suporte/solicitacoes \
  -H "Content-Type: application/json" \
  -d '{
    "pergunta": "A fila de faturamento está acumulando mensagens desde cedo, o que devo verificar?",
    "emailParaCopia": "colaborador@empresa.test"
  }'
```

### Exemplo de Resposta

```json
{
  "respondidoPor": "Api.Operacoes",
  "resposta": "Para esse cenário, siga o procedimento OP-17...",
  "usouA2A": true,
  "usouMcp": true,
  "statusEmail": "ENVIADO"
}
```

Valores possíveis para `statusEmail`: `NAO_SOLICITADO`, `ENVIADO` ou `ENVIO_NAO_CONFIRMADO`.

## Estrutura do Projeto

```text
ArqIACentralSuporte/
├── Api.Mensagem/                # Servidor MCP para envio de e-mails
│   ├── EmailsTools.cs
│   └── Program.cs
├── Api.Operacoes/               # Agente especialista exposto via A2A
│   ├── AgenteOperacaoes.cs
│   └── Program.cs
├── Api.Suporte/                 # API principal, agente de triagem e clientes A2A/MCP
│   ├── AgenteSuporte.cs
│   ├── Contratos.cs
│   ├── MensagensMcpClient.cs
│   ├── OperacoesA2AClient.cs
│   └── Program.cs
├── ArqIACentralSuporte.slnx     # Solução .NET
└── docker-compose.yml           # Container do Mailpit (SMTP local)
```
