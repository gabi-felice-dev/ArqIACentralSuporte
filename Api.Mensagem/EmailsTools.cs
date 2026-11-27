using System.ComponentModel;
using System.Net.Mail;
using ModelContextProtocol.Server;

namespace Api.Mensagens;

[McpServerToolType]
public sealed class EmailTools
{
    [McpServerTool(Name = "enviar_email")]
    [Description("Envia uma cópia da resposta da central de suporte por e-mail.")]
    public static async Task<string> EnviarEmailAsync(
        [Description("E-mail do solicitante.")] string destinatario,
        [Description("Resposta final da central de suporte.")] string resposta,
        CancellationToken cancellationToken)
    {
        if (!MailAddress.TryCreate(destinatario, out var endereco))
            throw new ArgumentException("Destinatário inválido.");

        if (string.IsNullOrWhiteSpace(resposta))
            throw new ArgumentException("A resposta está vazia.");

        using var mensagem = new MailMessage();
        mensagem.From = new MailAddress("suporte@coti.test", "Central de Suporte");
        mensagem.To.Add(endereco);
        mensagem.Subject = "Resposta da sua solicitação de suporte";
        mensagem.Body = resposta;

        using var smtp = new SmtpClient("localhost", 1025);
        await smtp.SendMailAsync(mensagem, cancellationToken);

        return "EMAIL_ENVIADO";
    }
}