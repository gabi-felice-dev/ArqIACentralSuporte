using A2A;
using A2A.AspNetCore;
using Api.Operacoes;
using OpenAI.Chat;

var builder = WebApplication.CreateBuilder(args);

const string endereco = "http://localhost:5102";
builder.WebHost.UseUrls(endereco);

var chave = builder.Configuration["OpenAI:ApiKey"]
    ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY")
    ?? (OperatingSystem.IsWindows()
        ? Environment.GetEnvironmentVariable("OpenAI__ApiKey", EnvironmentVariableTarget.User)
        : null);

if (string.IsNullOrWhiteSpace(chave))
    throw new InvalidOperationException("Configure a variável de ambiente OpenAI__ApiKey (ou OPENAI_API_KEY) na Api.Operacoes.");

var modelo = builder.Configuration["OpenAI:Modelo"] ?? "gpt-4o-mini";
builder.Services.AddSingleton(new ChatClient(modelo, chave));

var cartao = new AgentCard
{
    Name = "Especialista de Operações de TI",
    Description = "Orienta sobre falhas em filas, integrações e ERP.",
    Version = "1.0.0",
    SupportedInterfaces =
    [
        new AgentInterface
        {
            Url = $"{endereco}/a2a/operacoes",
            ProtocolBinding = "JSONRPC",
            ProtocolVersion = "1.0"
        }
    ],
    DefaultInputModes = ["text/plain"],
    DefaultOutputModes = ["text/plain"],
    Capabilities = new AgentCapabilities { Streaming = false },
    Skills =
    [
        new AgentSkill
        {
            Id = "orientar-incidente",
            Name = "Orientar sobre incidente operacional",
            Description = "Consulta os procedimentos internos de operações.",
            Tags = ["erp", "mensageria", "integracao"]
        }
    ]
};

builder.Services.AddA2AAgent<AgenteOperacoes>(cartao);

var app = builder.Build();

app.MapGet("/", () => "API de Operações em execução.");
app.MapWellKnownAgentCard(cartao);
app.MapA2A("/a2a/operacoes");

app.Run();