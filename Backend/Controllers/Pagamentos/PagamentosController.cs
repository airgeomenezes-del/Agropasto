
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Backend.Pagamentos.DTOs;
using Backend.Pagamentos.Models;
using Backend.Pagamentos.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;

namespace Backend.Pagamentos.Controllers
{
    [ApiController]
    [Route("api/pagamentos")]
    public class PagamentosController : ControllerBase
    {
        private readonly AsaasService _asaasService;
        private readonly PagamentosSupabaseService _supabaseService;
        private readonly IConfiguration _configuration;

        public PagamentosController(
            AsaasService asaasService,
            PagamentosSupabaseService supabaseService,
            IConfiguration configuration)
        {
            _asaasService = asaasService;
            _supabaseService = supabaseService;
            _configuration = configuration;
        }

        [HttpGet("plano")]
        public IActionResult ObterPlano()
        {
            return Ok(new
            {
                plano = "Agropasto",
                valorMensal = PlanoAgropasto.ValorMensal
            });
        }

        [HttpGet("testar-conexao")]
        public async Task<IActionResult> TestarConexao(
            CancellationToken cancellationToken)
        {
            try
            {
                var resultado =
                    await _asaasService.TestarConexaoAsync(
                        cancellationToken);

                if (resultado.Sucesso)
                {
                    return Ok(new
                    {
                        sucesso = true,
                        mensagem = "Conexão com o Asaas estabelecida.",
                        ambiente = "Sandbox"
                    });
                }

                if (resultado.StatusCode == 401)
                    return Unauthorized(new
                    {
                        sucesso = false,
                        mensagem = "Chave inválida ou incompatível com o ambiente."
                    });

                return StatusCode(502, new
                {
                    sucesso = false,
                    mensagem = "O Asaas não aceitou a requisição.",
                    codigo = resultado.StatusCode
                });
            }
            catch (HttpRequestException)
            {
                return StatusCode(502, new
                {
                    sucesso = false,
                    mensagem = "Não foi possível comunicar com o Asaas."
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);

                return StatusCode(500, new
                {
                    sucesso = false,
                    mensagem = "Erro ao testar conexão com o Asaas."
                });
            }
        }


        [HttpPost("pix")]
        public async Task<IActionResult> CriarPagamentoPix(
            [FromBody] CriarPagamentoPixRequest request,
            CancellationToken cancellationToken)
        {
            try
            {
                var usuarioClaim =
                    User.FindFirst("sub")?.Value ??
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (!Guid.TryParse(usuarioClaim, out Guid usuarioId))
                {
                    return Unauthorized(new
                    {
                        sucesso = false,
                        mensagem = "Usuário não identificado."
                    });
                }

                // Impede duas solicitações simultâneas para o mesmo usuário.
                await using var bloqueio =
                    await _supabaseService.AdquirirBloqueioPixAsync(
                        usuarioId,
                        cancellationToken);

                // Verificar se a assinatura já está ativa.
                var situacao =
                    await _supabaseService.ConsultarSituacaoAssinaturaAsync(
                        usuarioId,
                        cancellationToken);

                if (situacao != null &&
                (situacao.AssinaturaPermanente ||
                 (situacao.AssinaturaExiste &&
                situacao.Status == "ATIVA" &&
                 situacao.AcessoLiberado)))
                {
                    return Conflict(new
                    {
                        sucesso = false,
                        assinaturaAtiva = true,
                        assinaturaPermanente = situacao.AssinaturaPermanente,
                        acessoLiberado = true,
                        mensagem = situacao.AssinaturaPermanente
                            ? "Sua conta possui acesso permanente ao Agropasto."
                            : "Sua assinatura já está ativa."
                    });
                }

                var agora = DateTimeOffset.UtcNow;

                // =====================================================
                // 1. PROCURAR PIX ANTERIOR
                // =====================================================

                var pendente =
                    await _supabaseService.BuscarPixPendenteAsync(
                        usuarioId,
                        cancellationToken);

                if (pendente != null)
                {
                    // Consultar o estado real da cobrança no Asaas.
                    var cobrancaAnterior =
                        await _asaasService.ConsultarCobrancaAsync(
                            pendente.AsaasPaymentId,
                            cancellationToken);

                    string statusAsaas =
                        (cobrancaAnterior.Status ?? "")
                        .Trim()
                        .ToUpperInvariant();

                    // Pagamento confirmado: aguardar processamento do webhook.
                    if (statusAsaas == "CONFIRMED" ||
                        statusAsaas == "RECEIVED")
                    {
                        return Conflict(new
                        {
                            sucesso = false,
                            pagamentoConfirmado = true,
                            mensagem =
                                "Seu pagamento já foi identificado. " +
                                "Aguarde a confirmação da assinatura."
                        });
                    }

                    // Pagamento já encerrado no Asaas.
                    if (statusAsaas == "OVERDUE" ||
                        statusAsaas == "DELETED")
                    {
                        await _supabaseService.AtualizarStatusPagamentoAsync(
                            pendente.AsaasPaymentId,
                            "VENCIDO",
                            statusAsaas,
                            null,
                            cancellationToken);

                        pendente = null;
                    }
                    else if (statusAsaas != "PENDING")
                    {
                        // Não criar outra cobrança diante de um estado desconhecido,
                        // estorno ou outra situação que exija análise.
                        return Conflict(new
                        {
                            sucesso = false,
                            mensagem =
                                "A cobrança anterior está em uma situação que " +
                                "precisa ser verificada. Não foi gerado outro PIX.",
                            status = statusAsaas
                        });
                    }
                }

                // =====================================================
                // 2. RECUPERAR PIX PENDENTE
                // =====================================================

                if (pendente != null)
                {
                    // Se já temos uma expiração registrada e ela passou,
                    // não precisamos consultar novamente o QR Code.
                    if (pendente.DataExpiracaoPix.HasValue &&
                        pendente.DataExpiracaoPix.Value <= agora)
                    {
                        await _supabaseService.AtualizarStatusPagamentoAsync(
                            pendente.AsaasPaymentId,
                            "VENCIDO",
                            "EXPIRED",
                            null,
                            cancellationToken);

                        pendente = null;
                    }
                    else
                    {
                        // Recuperar o QR Code da cobrança original.
                        var pixAnterior =
                            await _asaasService.ObterQrCodePixAsync(
                                pendente.AsaasPaymentId,
                                cancellationToken);

                        DateTimeOffset? expiracaoPix = null;

                        if (!string.IsNullOrWhiteSpace(
                            pixAnterior.DataExpiracao) &&
                            DateTimeOffset.TryParse(
                                pixAnterior.DataExpiracao,
                                CultureInfo.InvariantCulture,
                                DateTimeStyles.AssumeUniversal |
                                DateTimeStyles.AdjustToUniversal,
                                out var dataConvertida))
                        {
                            expiracaoPix = dataConvertida;
                        }
                        else
                        {
                            expiracaoPix = pendente.DataExpiracaoPix;
                        }

                        // Sem data de expiração confiável, não criar outra cobrança.
                        if (!expiracaoPix.HasValue)
                        {
                            return StatusCode(502, new
                            {
                                sucesso = false,
                                mensagem =
                                    "Não foi possível confirmar a validade do PIX anterior. " +
                                    "Tente recuperar novamente."
                            });
                        }

                        // QR Code expirado.
                        if (expiracaoPix.Value <= agora)
                        {
                            await _supabaseService.AtualizarStatusPagamentoAsync(
                                pendente.AsaasPaymentId,
                                "VENCIDO",
                                "EXPIRED",
                                null,
                                cancellationToken);

                            pendente = null;
                        }
                        else
                        {
                            // Atualizar a expiração no banco.
                            await _supabaseService.AtualizarExpiracaoPixAsync(
                                usuarioId,
                                pendente.PagamentoId,
                                expiracaoPix.Value,
                                cancellationToken);

                            // Retornar exatamente a cobrança anterior.
                            return Ok(new PagamentoPixResponse
                            {
                                AssinaturaId = pendente.AssinaturaId,
                                PagamentoId = pendente.PagamentoId,
                                Plano = PlanoAgropasto.Nome,
                                Valor = pendente.Valor,
                                Status = "PENDENTE",
                                CodigoCopiaECola =
                                    pixAnterior.CodigoCopiaECola,
                                ImagemBase64 =
                                    pixAnterior.ImagemBase64,
                                DataExpiracao =
                                    expiracaoPix.Value.ToString("O"),
                                DataVencimento =
                                    pendente.DataVencimento
                            });
                        }
                    }
                }

                // =====================================================
                // 3. CRIAR NOVO PIX
                // =====================================================

                var email =
                    User.FindFirst("email")?.Value ??
                    User.FindFirst(ClaimTypes.Email)?.Value;

                if (string.IsNullOrWhiteSpace(email))
                {
                    return BadRequest(new
                    {
                        sucesso = false,
                        mensagem =
                            "Não foi possível identificar o email da conta."
                    });
                }

                var cliente =
                    await _supabaseService.BuscarClienteAsync(
                        usuarioId,
                        cancellationToken);

                string clienteAsaasId;

                if (cliente == null ||
                    string.IsNullOrWhiteSpace(cliente.AsaasCustomerId))
                {
                    if (string.IsNullOrWhiteSpace(request.Nome) ||
                        string.IsNullOrWhiteSpace(request.CpfCnpj))
                    {
                        return BadRequest(new
                        {
                            sucesso = false,
                            solicitarDados = true,
                            mensagem =
                                "Informe seu nome e CPF/CNPJ para continuar."
                        });
                    }

                    var novoCliente =
                        await _asaasService.CriarClienteAsync(
                            usuarioId,
                            request.Nome.Trim(),
                            request.CpfCnpj,
                            email,
                            cancellationToken);

                    clienteAsaasId = novoCliente.Id;

                    await _supabaseService.SalvarClienteAsync(
                        usuarioId,
                        clienteAsaasId,
                        request.Nome.Trim(),
                        email,
                        cancellationToken);
                }
                else
                {
                    clienteAsaasId = cliente.AsaasCustomerId;
                }

                var agoraBrasilia =
                    DateTimeOffset.UtcNow.ToOffset(
                        TimeSpan.FromHours(-3));

                var dataVencimento =
                    DateOnly.FromDateTime(
                        agoraBrasilia.DateTime.AddDays(1));

                var cobranca =
                    await _asaasService.CriarCobrancaPixAsync(
                        usuarioId,
                        clienteAsaasId,
                        dataVencimento,
                        cancellationToken);

                // Registrar antes de consultar o QR Code.
                // Se a consulta falhar, a próxima tentativa recuperará
                // essa mesma cobrança, sem criar outra.
                var registro =
                    await _supabaseService.RegistrarAssinaturaEPagamentoAsync(
                        usuarioId,
                        PlanoAgropasto.Nome,
                        PlanoAgropasto.ValorMensal,
                        cobranca.Id,
                        "Assinatura mensal AGROPASTO",
                        dataVencimento,
                        "PENDENTE",
                        cobranca.Status,
                        cancellationToken);

                var pix =
                    await _asaasService.ObterQrCodePixAsync(
                        cobranca.Id,
                        cancellationToken);

                DateTimeOffset? novaExpiracao = null;

                if (!string.IsNullOrWhiteSpace(pix.DataExpiracao) &&
                    DateTimeOffset.TryParse(
                        pix.DataExpiracao,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal |
                        DateTimeStyles.AdjustToUniversal,
                        out var expiracaoConvertida))
                {
                    novaExpiracao = expiracaoConvertida;
                }

                if (!novaExpiracao.HasValue)
                {
                    return StatusCode(502, new
                    {
                        sucesso = false,
                        mensagem =
                            "A cobrança foi criada, mas não foi possível " +
                            "confirmar a validade do QR Code. Tente recuperar o PIX."
                    });
                }

                await _supabaseService.AtualizarExpiracaoPixAsync(
                    usuarioId,
                    registro.PagamentoId,
                    novaExpiracao.Value,
                    cancellationToken);

                return Ok(new PagamentoPixResponse
                {
                    AssinaturaId = registro.AssinaturaId,
                    PagamentoId = registro.PagamentoId,
                    Plano = PlanoAgropasto.Nome,
                    Valor = PlanoAgropasto.ValorMensal,
                    Status = "PENDENTE",
                    CodigoCopiaECola = pix.CodigoCopiaECola,
                    ImagemBase64 = pix.ImagemBase64,
                    DataExpiracao = novaExpiracao.Value.ToString("O"),
                    DataVencimento = dataVencimento
                });
            }
            catch (AsaasApiException ex)
            {
                Console.WriteLine(
                    $"Erro Asaas HTTP {ex.StatusCode}: {ex.Message}");

                return StatusCode(502, new
                {
                    sucesso = false,
                    mensagem =
                        "Não foi possível consultar ou gerar o pagamento. " +
                        "Tente novamente."
                });
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);

                return StatusCode(500, new
                {
                    sucesso = false,
                    mensagem =
                        "Ocorreu um erro ao processar o pagamento."
                });
            }
        }


        [HttpPost("webhook")]
        [AllowAnonymous]
        public async Task<IActionResult> ReceberWebhook(
            CancellationToken cancellationToken)
        {
            try
            {
                var tokenRecebido =
                    Request.Headers["asaas-access-token"].ToString();

                var tokenConfigurado =
                    _configuration["Asaas:WebhookToken"];

                if (string.IsNullOrWhiteSpace(tokenConfigurado) ||
                    string.IsNullOrWhiteSpace(tokenRecebido))
                {
                    return Unauthorized(new
                    {
                        sucesso = false,
                        mensagem = "Token do webhook ausente."
                    });
                }

                var recebidoBytes =
                    Encoding.UTF8.GetBytes(tokenRecebido);

                var configuradoBytes =
                    Encoding.UTF8.GetBytes(tokenConfigurado);

                bool tokenValido =
                    recebidoBytes.Length == configuradoBytes.Length &&
                    CryptographicOperations.FixedTimeEquals(
                        recebidoBytes,
                        configuradoBytes);

                if (!tokenValido)
                {
                    return Unauthorized(new
                    {
                        sucesso = false,
                        mensagem = "Token do webhook inválido."
                    });
                }

                using var reader =
                    new StreamReader(Request.Body);

                var payloadJson =
                    await reader.ReadToEndAsync(cancellationToken);

                if (string.IsNullOrWhiteSpace(payloadJson))
                {
                    return BadRequest(new
                    {
                        sucesso = false,
                        mensagem = "Conteúdo do webhook vazio."
                    });
                }

                using var documento =
                    JsonDocument.Parse(payloadJson);

                var raiz = documento.RootElement;

                string eventoId =
                    raiz.TryGetProperty("id", out var idElemento)
                        ? idElemento.GetString() ?? ""
                        : "";

                string tipoEvento =
                    raiz.TryGetProperty("event", out var eventoElemento)
                        ? eventoElemento.GetString() ?? ""
                        : "";

                if (string.IsNullOrWhiteSpace(eventoId) ||
                    string.IsNullOrWhiteSpace(tipoEvento))
                {
                    return BadRequest(new
                    {
                        sucesso = false,
                        mensagem = "Identificação do evento inválida."
                    });
                }

                tipoEvento = tipoEvento.Trim().ToUpperInvariant();

                var eventosPermitidos = new[]
                {
                    "PAYMENT_CONFIRMED",
                    "PAYMENT_RECEIVED",
                    "PAYMENT_OVERDUE",
                    "PAYMENT_REFUNDED"
                };

                if (!eventosPermitidos.Contains(tipoEvento))
                {
                    return Ok(new
                    {
                        sucesso = true,
                        mensagem = "Evento ignorado."
                    });
                }

                if (!raiz.TryGetProperty(
                    "payment",
                    out var pagamento) ||
                    pagamento.ValueKind != JsonValueKind.Object)
                {
                    return BadRequest(new
                    {
                        sucesso = false,
                        mensagem = "Dados do pagamento não encontrados."
                    });
                }

                string pagamentoAsaasId =
                    pagamento.TryGetProperty(
                        "id",
                        out var pagamentoIdElemento)
                            ? pagamentoIdElemento.GetString() ?? ""
                            : "";

                string statusAsaas =
                    pagamento.TryGetProperty(
                        "status",
                        out var statusElemento)
                            ? statusElemento.GetString() ?? ""
                            : "";

                if (string.IsNullOrWhiteSpace(pagamentoAsaasId))
                {
                    return BadRequest(new
                    {
                        sucesso = false,
                        mensagem = "Identificação do pagamento inválida."
                    });
                }

                DateTimeOffset? dataPagamento = null;

                string[] camposData =
                {
                    "confirmedDate",
                    "paymentDate",
                    "clientPaymentDate"
                };

                foreach (var campo in camposData)
                {
                    if (pagamento.TryGetProperty(
                        campo,
                        out var dataElemento) &&
                        dataElemento.ValueKind == JsonValueKind.String &&
                        DateTimeOffset.TryParse(
                            dataElemento.GetString(),
                            CultureInfo.InvariantCulture,
                            DateTimeStyles.AssumeUniversal |
                            DateTimeStyles.AdjustToUniversal,
                            out var dataConvertida))
                    {
                        dataPagamento = dataConvertida;
                        break;
                    }
                }

                bool processado =
                    await _supabaseService.ProcessarEventoWebhookAsync(
                        eventoId,
                        tipoEvento,
                        pagamentoAsaasId,
                        statusAsaas,
                        payloadJson,
                        dataPagamento,
                        cancellationToken);

                return Ok(new
                {
                    sucesso = true,
                    processado,
                    mensagem = processado
                        ? "Webhook processado com sucesso."
                        : "Evento já processado ou pagamento não localizado."
                });
            }
            catch (JsonException)
            {
                return BadRequest(new
                {
                    sucesso = false,
                    mensagem = "JSON do webhook inválido."
                });
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erro no webhook: {ex}");

                return StatusCode(500, new
                {
                    sucesso = false,
                    mensagem = "Erro ao processar o webhook."
                });
            }
        }


        [HttpGet("situacao")]
        [Authorize]
        public async Task<IActionResult> ConsultarSituacao(
            CancellationToken cancellationToken)
        {
            var usuarioClaim =
                User.FindFirst("sub")?.Value ??
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!Guid.TryParse(usuarioClaim, out Guid usuarioId))
            {
                return Unauthorized(new
                {
                    sucesso = false,
                    mensagem = "Usuário não identificado."
                });
            }

            try
            {
                var situacao =
                    await _supabaseService.ConsultarSituacaoAssinaturaAsync(
                        usuarioId,
                        cancellationToken);

                if (situacao == null)
                {
                    return Ok(new
                    {
                        possuiAssinatura = false,
                        possuiPeriodoTeste = false,
                        acessoLiberado = false,

                        status = "SEM_ASSINATURA",

                        testeCadastrado = false,
                        testeAtivo = false,
                        diasTeste = 0,
                        diasRestantes = 0,

                        dataInicioTeste = (DateTimeOffset?)null,
                        dataFimTeste = (DateTimeOffset?)null,

                        assinaturaId = Guid.Empty,
                        plano = "Agropasto",

                        dataInicio = (DateTimeOffset?)null,
                        dataVencimento = (DateTimeOffset?)null,
                        carenciaAte = (DateTimeOffset?)null,
                        assinaturaPermanente = false,
                    });
                }

                return Ok(new
                {
                    sucesso = true,

                    possuiAssinatura = situacao.AssinaturaExiste,

                    possuiPeriodoTeste = situacao.TesteCadastrado,

                    acessoLiberado = situacao.AcessoLiberado,

                    status = situacao.Status,

                    testeCadastrado = situacao.TesteCadastrado,

                    testeAtivo = situacao.TesteAtivo,

                    diasTeste = situacao.DiasTeste,

                    diasRestantes = situacao.DiasRestantes,

                    dataInicioTeste = situacao.DataInicioTeste,

                    dataFimTeste = situacao.DataFimTeste,

                    assinaturaId = situacao.AssinaturaId,

                    plano = situacao.Plano,

                    dataInicio = situacao.DataInicio,

                    dataVencimento = situacao.DataVencimento,

                    carenciaAte = situacao.CarenciaAte,

                    assinaturaPermanente = situacao.AssinaturaPermanente,
                });
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex);

                return StatusCode(500, new
                {
                    sucesso = false,
                    mensagem = "Não foi possível consultar a situação da conta."
                });
            }
        }

    }
}
