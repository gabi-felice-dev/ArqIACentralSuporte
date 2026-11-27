using A2A;

namespace Api.Suporte;

public sealed class OperacoesA2AClient
{
    public async Task<string> ConsultarAsync(string pergunta, CancellationToken ct)
    {
        var descoberta = new A2ACardResolver(
            new Uri("http://localhost:5102/"));

        var cartao = await descoberta.GetAgentCardAsync();

        var interfaceA2A = cartao.SupportedInterfaces.First(i =>
            i.ProtocolBinding == "JSONRPC" && i.ProtocolVersion == "1.0");

        var cliente = new A2AClient(new Uri(interfaceA2A.Url));

        var pedido = new SendMessageRequest
        {
            Message = new Message
            {
                MessageId = Guid.NewGuid().ToString("N"),
                Role = Role.User,
                Parts = [Part.FromText(pergunta)]
            }
        };

        var retorno = await cliente.SendMessageAsync(pedido, cancellationToken: ct);

        if (retorno.PayloadCase != SendMessageResponseCase.Message)
            throw new InvalidOperationException("O especialista não devolveu uma mensagem.");

        var texto = string.Join("\n", retorno.Message!.Parts
            .Select(parte => parte.Text)
            .Where(valor => !string.IsNullOrWhiteSpace(valor)));

        if (string.IsNullOrWhiteSpace(texto))
            throw new InvalidOperationException("O especialista devolveu uma mensagem vazia.");

        return texto;
    }
}