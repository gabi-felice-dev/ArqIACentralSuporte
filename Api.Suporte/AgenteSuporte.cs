using System.Text.Json;
using OpenAI.Chat;

namespace Api.Suporte;

public sealed class AgenteSuporte(ChatClient chat)
{
    private static readonly JsonSerializerOptions Json =
        new(JsonSerializerDefaults.Web);

    public async Task<DecisaoSuporte> AvaliarAsync(
        string pergunta,
        CancellationToken ct)
    {
        var formato = ChatResponseFormat.CreateJsonSchemaFormat(
            jsonSchemaFormatName: "decisao_suporte",
            jsonSchema: BinaryData.FromString("""
                {
                  "type": "object",
                  "properties": {
                    "destino": {
                      "type": "string",
                      "enum": ["SUPORTE", "OPERACOES"]
                    },
                    "resposta": {
                      "type": "string"
                    }
                  },
                  "required": ["destino", "resposta"],
                  "additionalProperties": false
                }
                """),
            jsonSchemaIsStrict: true);

        ChatMessage[] mensagens =
        [
            new SystemChatMessage("""
                Você atende a Central de Suporte de TI.

                Informações oficiais do suporte geral:
                - Horário: segunda a sexta, das 8h às 18h.
                - Canal para abrir chamados: Portal do Colaborador, menu Suporte.
                - Para acompanhar um chamado: Portal do Colaborador, menu Meus Chamados.

                Se a pergunta puder ser respondida com essas informações,
                defina destino SUPORTE e escreva a resposta em português.

                Se envolver diagnóstico de falha, ERP, filas, integrações, workers
                ou procedimentos técnicos internos, defina destino OPERACOES
                e devolva resposta vazia. O especialista receberá a pergunta original.

                Para uma saudação ou pergunta vaga, use SUPORTE e peça que a pessoa
                descreva a dúvida. Para assuntos alheios ao suporte de TI, explique
                brevemente o escopo do atendimento. Não invente políticas da empresa.
                """),
            new UserChatMessage(pergunta)
        ];

        ChatCompletion conclusao = await chat.CompleteChatAsync(
            mensagens,
            new ChatCompletionOptions { ResponseFormat = formato },
            ct);

        if (conclusao.FinishReason != ChatFinishReason.Stop ||
            conclusao.Content.Count == 0 ||
            string.IsNullOrWhiteSpace(conclusao.Content[0].Text))
        {
            throw new InvalidOperationException("A avaliação da solicitação falhou.");
        }

        var decisao = JsonSerializer.Deserialize<DecisaoSuporte>(
            conclusao.Content[0].Text, Json);

        if (decisao is null ||
            decisao.Destino is not ("SUPORTE" or "OPERACOES") ||
            (decisao.Destino == "SUPORTE" &&
             string.IsNullOrWhiteSpace(decisao.Resposta)))
        {
            throw new InvalidOperationException("A IA devolveu uma decisão inválida.");
        }

        return decisao;
    }
}