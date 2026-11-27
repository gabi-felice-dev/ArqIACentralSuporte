using Api.Mensagens;

var builder = WebApplication.CreateBuilder(args);

//Registrando a aplicação
builder.WebHost.UseUrls("http://localhost:5214");

//Registrando a ferramenta MCP
builder.Services
    .AddMcpServer()
    .WithHttpTransport()
    .WithTools<EmailTools>();

var app = builder.Build();

//Mensagem padrão
app.MapGet("/", () => "API de mensagens em execução.");

//Expor o endereço MCP
app.MapMcp("/mcp");

app.Run();
