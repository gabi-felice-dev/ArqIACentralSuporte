namespace Api.Suporte;

public sealed record SolicitarSuporteRequest(
    string Pergunta,
    string? EmailParaCopia);

public sealed record DecisaoSuporte(
    string Destino,
    string Resposta);

public sealed record SolicitarSuporteResponse(
    string RespondidoPor,
    string Resposta,
    bool UsouA2A,
    bool UsouMcp,
    string StatusEmail);