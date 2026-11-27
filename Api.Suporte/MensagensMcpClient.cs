using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace Api.Suporte;

public sealed class MensagensMcpClient
{
    public async Task EnviarEmailAsync(
        string destinatario,
        string resposta,
        CancellationToken ct)
    {
        var transporte = new HttpClientTransport(new HttpClientTransportOptions
        {
            Endpoint = new Uri("http://localhost:5214/mcp")
        });

        await using var cliente = await McpClient.CreateAsync(
            transporte,
            cancellationToken: ct);

        var argumentos = new Dictionary<string, object?>
        {
            ["destinatario"] = destinatario,
            ["resposta"] = resposta
        };

        var resultado = await cliente.CallToolAsync(
            "enviar_email",
            argumentos,
            cancellationToken: ct);

        var confirmou = resultado.Content
            .OfType<TextContentBlock>()
            .Any(bloco => bloco.Text.Trim() == "EMAIL_ENVIADO");

        if (resultado.IsError == true || !confirmou)
            throw new InvalidOperationException("A ferramenta não confirmou o envio.");
    }
}