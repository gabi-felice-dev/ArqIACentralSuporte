using System.Net.Mail;
using Api.Suporte;
using OpenAI.Chat;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://localhost:5073");

var chave = builder.Configuration["OpenAI:ApiKey"]
    ?? Environment.GetEnvironmentVariable("OPENAI_API_KEY")
    ?? (OperatingSystem.IsWindows()
        ? Environment.GetEnvironmentVariable("OpenAI__ApiKey", EnvironmentVariableTarget.User)
        : null);

if (string.IsNullOrWhiteSpace(chave))
    throw new InvalidOperationException("Configure a variável de ambiente OpenAI__ApiKey (ou OPENAI_API_KEY) na Api.Suporte.");

var modelo = builder.Configuration["OpenAI:Modelo"]!;

builder.Services.AddSingleton(new ChatClient(modelo, chave));
builder.Services.AddScoped<AgenteSuporte>();
builder.Services.AddScoped<OperacoesA2AClient>();
builder.Services.AddScoped<MensagensMcpClient>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.MapGet("/", () => "Central de Suporte de TI em execução.");

app.MapPost("/api/suporte/solicitacoes", AtenderAsync);

app.Run();

static async Task<IResult> AtenderAsync(
    SolicitarSuporteRequest request,
    AgenteSuporte suporte,
    OperacoesA2AClient operacoes,
    MensagensMcpClient mensagens,
    ILogger<AgenteSuporte> logger,
    CancellationToken ct)
{
    if (string.IsNullOrWhiteSpace(request.Pergunta))
        return Results.BadRequest(new { mensagem = "Informe a pergunta." });

    var email = request.EmailParaCopia?.Trim();
    var pediuEmail = !string.IsNullOrWhiteSpace(email);

    if (pediuEmail && !MailAddress.TryCreate(email, out _))
        return Results.BadRequest(new { mensagem = "Informe um e-mail válido." });

    // 1. O agente de suporte decide quem pode responder.
    var decisao = await suporte.AvaliarAsync(request.Pergunta, ct);

    // 2. Se necessário, a pergunta é delegada via A2A.
    var usouA2A = decisao.Destino == "OPERACOES";
    var resposta = decisao.Resposta;

    if (usouA2A)
        resposta = await operacoes.ConsultarAsync(request.Pergunta, ct);

    // 3. A cópia por e-mail pode ser solicitada em qualquer um dos caminhos.
    var statusEmail = "NAO_SOLICITADO";

    if (pediuEmail)
    {
        try
        {
            await mensagens.EnviarEmailAsync(email!, resposta, ct);
            statusEmail = "ENVIADO";
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            logger.LogWarning(ex, "Não foi possível confirmar o envio da cópia.");
            statusEmail = "ENVIO_NAO_CONFIRMADO";
        }
    }

    return Results.Ok(new SolicitarSuporteResponse(
        RespondidoPor: usouA2A ? "Api.Operacoes" : "Api.Suporte",
        Resposta: resposta,
        UsouA2A: usouA2A,
        UsouMcp: pediuEmail,
        StatusEmail: statusEmail));
}