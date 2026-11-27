using A2A;
using OpenAI.Chat;

namespace Api.Operacoes;

public sealed class AgenteOperacoes(ChatClient chat) : IAgentHandler
{
    private const string Instrucoes = """
        Você é o especialista de operações de TI da empresa.
        Oriente o solicitante em português usando os procedimentos abaixo.

        PROCEDIMENTO OP-17 — Fila de faturamento acumulando
        1. Consultar no painel de mensageria a quantidade de mensagens prontas.
        2. Verificar se o consumidor Faturamento.Worker aparece conectado.
        3. Consultar o último erro registrado pelo worker.
        4. Se o consumidor estiver desconectado, acionar a equipe de integração.
        A orientação de primeiro atendimento é preservar as mensagens da fila.

        PROCEDIMENTO OP-24 — ERP indisponível para um setor
        1. Identificar o setor, o horário inicial e a quantidade de pessoas afetadas.
        2. Consultar o painel interno de disponibilidade do ERP.
        3. Se o painel apontar falha geral, acionar o plantão de aplicações.
        4. Se o painel estiver normal, encaminhar os dados à equipe de rede local.

        Quando houver procedimento aplicável, informe seu código e as primeiras
        verificações. Você orienta o usuário, sem afirmar que executou verificações.
        Quando faltar informação para escolher um procedimento, peça o dado necessário.
        Quando o assunto estiver fora da base, informe que requer análise humana.
        """;

    public async Task ExecuteAsync(
        RequestContext context,
        AgentEventQueue eventQueue,
        CancellationToken cancellationToken)
    {
        ChatMessage[] mensagens =
        [
            new SystemChatMessage(Instrucoes),
            new UserChatMessage(context.UserText ?? "")
        ];

        ChatCompletion conclusao = await chat.CompleteChatAsync(
            mensagens,
            cancellationToken: cancellationToken);

        if (conclusao.FinishReason != ChatFinishReason.Stop ||
            conclusao.Content.Count == 0 ||
            string.IsNullOrWhiteSpace(conclusao.Content[0].Text))
        {
            throw new InvalidOperationException(
                "O especialista não conseguiu concluir a orientação.");
        }

        var resposta = new MessageResponder(eventQueue, context.ContextId);

        await resposta.ReplyAsync(
            conclusao.Content[0].Text);
    }
}