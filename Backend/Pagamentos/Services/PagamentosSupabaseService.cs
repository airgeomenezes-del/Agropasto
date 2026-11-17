
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Npgsql;
using NpgsqlTypes;

namespace Backend.Pagamentos.Services
{
    public class PagamentosSupabaseService
    {
        private readonly string _connectionString;

        public PagamentosSupabaseService(
            IConfiguration configuration)
        {
            _connectionString =
                configuration.GetConnectionString("Supabase")
                ?? throw new InvalidOperationException(
                    "ConnectionString 'Supabase' não encontrada.");
        }

        // =====================================================
        // BUSCAR CLIENTE CADASTRADO
        // =====================================================

        public async Task<ClientePagamento?> BuscarClienteAsync(
            Guid usuarioId,
            CancellationToken cancellationToken = default)
        {
            const string sql = @"
                SELECT
                    asaas_customer_id,
                    nome,
                    email
                FROM public.clientes_pagamento
                WHERE usuario_id = @usuario_id
                LIMIT 1;
            ";

            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync(cancellationToken);

            await using var comando =
                new NpgsqlCommand(sql, conexao);

            comando.Parameters.AddWithValue(
                "usuario_id",
                NpgsqlDbType.Uuid,
                usuarioId);

            await using var leitor =
                await comando.ExecuteReaderAsync(cancellationToken);

            if (!await leitor.ReadAsync(cancellationToken))
                return null;

            return new ClientePagamento
            {
                AsaasCustomerId = leitor.IsDBNull(0)
                    ? null
                    : leitor.GetString(0),

                Nome = leitor.GetString(1),
                Email = leitor.GetString(2)
            };
        }

        // =====================================================
        // SALVAR CLIENTE
        // =====================================================

        public async Task SalvarClienteAsync(
            Guid usuarioId,
            string asaasCustomerId,
            string nome,
            string email,
            CancellationToken cancellationToken = default)
        {
            const string sql = @"
                INSERT INTO public.clientes_pagamento
                (
                    usuario_id,
                    asaas_customer_id,
                    nome,
                    cpf_cnpj,
                    email
                )
                VALUES
                (
                    @usuario_id,
                    @asaas_customer_id,
                    @nome,
                    NULL,
                    @email
                )
                ON CONFLICT (usuario_id)
                DO UPDATE SET
                    asaas_customer_id = EXCLUDED.asaas_customer_id,
                    nome = EXCLUDED.nome,
                    email = EXCLUDED.email,
                    atualizado_em = NOW();
            ";

            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync(cancellationToken);

            await using var comando =
                new NpgsqlCommand(sql, conexao);

            comando.Parameters.AddWithValue(
                "usuario_id",
                NpgsqlDbType.Uuid,
                usuarioId);

            comando.Parameters.AddWithValue(
                "asaas_customer_id",
                NpgsqlDbType.Text,
                asaasCustomerId);

            comando.Parameters.AddWithValue(
                "nome",
                NpgsqlDbType.Text,
                nome);

            comando.Parameters.AddWithValue(
                "email",
                NpgsqlDbType.Text,
                email);

            await comando.ExecuteNonQueryAsync(cancellationToken);
        }

        // =====================================================
        // REGISTRAR ASSINATURA E PAGAMENTO
        // =====================================================

        public async Task<(Guid AssinaturaId, Guid PagamentoId)>
            RegistrarAssinaturaEPagamentoAsync(
                Guid usuarioId,
                string plano,
                decimal valor,
                string asaasPaymentId,
                string descricao,
                DateOnly dataVencimento,
                string status,
                string? statusAsaas,
                CancellationToken cancellationToken = default)
        {
            const string sqlBloquearUsuario = @"
                SELECT pg_advisory_xact_lock(
                    hashtextextended(@chave, 0)
                );
            ";

            const string sqlBuscarAssinatura = @"
                SELECT id, status
                FROM public.assinaturas
                WHERE usuario_id = @usuario_id
                  AND plano = @plano
                ORDER BY criado_em DESC
                LIMIT 1
                FOR UPDATE;
            ";

            const string sqlCriarAssinatura = @"
                INSERT INTO public.assinaturas
                (
                    usuario_id,
                    plano,
                    valor,
                    periodicidade,
                    status,
                    assinatura_ativa
                )
                VALUES
                (
                    @usuario_id,
                    @plano,
                    @valor,
                    'MENSAL',
                    'PENDENTE',
                    FALSE
                )
                RETURNING id;
            ";

            const string sqlAtualizarAssinatura = @"
                UPDATE public.assinaturas
                SET
                    valor = @valor,
                    periodicidade = 'MENSAL',
                    atualizado_em = NOW()
                WHERE id = @assinatura_id;
            ";

            const string sqlCriarPagamento = @"
                INSERT INTO public.pagamentos
                (
                    usuario_id,
                    assinatura_id,
                    asaas_payment_id,
                    valor,
                    forma_pagamento,
                    status,
                    descricao,
                    data_vencimento,
                    asaas_status
                )
                VALUES
                (
                    @usuario_id,
                    @assinatura_id,
                    @asaas_payment_id,
                    @valor,
                    'PIX',
                    @status,
                    @descricao,
                    @data_vencimento,
                    @asaas_status
                )
                RETURNING id;
            ";

            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync(cancellationToken);

            await using var transacao =
                await conexao.BeginTransactionAsync(cancellationToken);

            try
            {
                // 1. Bloquear operações simultâneas do usuário.

                await using (var comando =
                    new NpgsqlCommand(
                        sqlBloquearUsuario,
                        conexao,
                        transacao))
                {
                    comando.Parameters.AddWithValue(
                        "chave",
                        NpgsqlDbType.Text,
                        usuarioId.ToString("N") + ":" + plano);

                    await comando.ExecuteNonQueryAsync(cancellationToken);
                }

                // 2. Buscar a última assinatura.

                Guid? assinaturaExistenteId = null;
                string? statusAssinatura = null;

                await using (var comando =
                    new NpgsqlCommand(
                        sqlBuscarAssinatura,
                        conexao,
                        transacao))
                {
                    comando.Parameters.AddWithValue(
                        "usuario_id",
                        NpgsqlDbType.Uuid,
                        usuarioId);

                    comando.Parameters.AddWithValue(
                        "plano",
                        NpgsqlDbType.Text,
                        plano);

                    await using var leitor =
                        await comando.ExecuteReaderAsync(cancellationToken);

                    if (await leitor.ReadAsync(cancellationToken))
                    {
                        assinaturaExistenteId = leitor.GetGuid(0);
                        statusAssinatura = leitor.GetString(1);
                    }
                }

                // 3. Reutilizar ou criar assinatura.

                Guid assinaturaId;

                if (assinaturaExistenteId.HasValue &&
                    !string.Equals(
                        statusAssinatura,
                        "CANCELADA",
                        StringComparison.OrdinalIgnoreCase))
                {
                    assinaturaId = assinaturaExistenteId.Value;

                    await using var comando =
                        new NpgsqlCommand(
                            sqlAtualizarAssinatura,
                            conexao,
                            transacao);

                    comando.Parameters.AddWithValue(
                        "valor",
                        NpgsqlDbType.Numeric,
                        valor);

                    comando.Parameters.AddWithValue(
                        "assinatura_id",
                        NpgsqlDbType.Uuid,
                        assinaturaId);

                    await comando.ExecuteNonQueryAsync(cancellationToken);
                }
                else
                {
                    await using var comando =
                        new NpgsqlCommand(
                            sqlCriarAssinatura,
                            conexao,
                            transacao);

                    comando.Parameters.AddWithValue(
                        "usuario_id",
                        NpgsqlDbType.Uuid,
                        usuarioId);

                    comando.Parameters.AddWithValue(
                        "plano",
                        NpgsqlDbType.Text,
                        plano);

                    comando.Parameters.AddWithValue(
                        "valor",
                        NpgsqlDbType.Numeric,
                        valor);

                    var resultado =
                        await comando.ExecuteScalarAsync(cancellationToken);

                    assinaturaId = (Guid)resultado!;
                }

                // 4. Criar pagamento.

                Guid pagamentoId;

                await using (var comando =
                    new NpgsqlCommand(
                        sqlCriarPagamento,
                        conexao,
                        transacao))
                {
                    comando.Parameters.AddWithValue(
                        "usuario_id",
                        NpgsqlDbType.Uuid,
                        usuarioId);

                    comando.Parameters.AddWithValue(
                        "assinatura_id",
                        NpgsqlDbType.Uuid,
                        assinaturaId);

                    comando.Parameters.AddWithValue(
                        "asaas_payment_id",
                        NpgsqlDbType.Text,
                        asaasPaymentId);

                    comando.Parameters.AddWithValue(
                        "valor",
                        NpgsqlDbType.Numeric,
                        valor);

                    comando.Parameters.AddWithValue(
                        "status",
                        NpgsqlDbType.Text,
                        status);

                    comando.Parameters.AddWithValue(
                        "descricao",
                        NpgsqlDbType.Text,
                        descricao);

                    comando.Parameters.AddWithValue(
                        "data_vencimento",
                        NpgsqlDbType.Date,
                        dataVencimento);

                    comando.Parameters.AddWithValue(
                        "asaas_status",
                        NpgsqlDbType.Text,
                        (object?)statusAsaas ?? DBNull.Value);

                    var resultado =
                        await comando.ExecuteScalarAsync(cancellationToken);

                    pagamentoId = (Guid)resultado!;
                }

                await transacao.CommitAsync(cancellationToken);

                return (assinaturaId, pagamentoId);
            }
            catch
            {
                await transacao.RollbackAsync(cancellationToken);
                throw;
            }
        }

        // =====================================================
        // ATUALIZAR STATUS DO PAGAMENTO
        // =====================================================

        public async Task<bool> AtualizarStatusPagamentoAsync(
            string asaasPaymentId,
            string status,
            string? statusAsaas,
            DateTimeOffset? dataPagamento = null,
            CancellationToken cancellationToken = default)
        {
            const string sql = @"
                UPDATE public.pagamentos
                SET
                    status = @status,
                    asaas_status = @asaas_status,
                    data_pagamento = CASE
                        WHEN @status = 'PAGO'
                        THEN COALESCE(@data_pagamento, NOW())
                        ELSE data_pagamento
                    END,
                    atualizado_em = NOW()
                WHERE asaas_payment_id = @asaas_payment_id;
            ";

            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync(cancellationToken);

            await using var comando =
                new NpgsqlCommand(sql, conexao);

            comando.Parameters.AddWithValue(
                "status",
                NpgsqlDbType.Text,
                status);

            comando.Parameters.AddWithValue(
                "asaas_status",
                NpgsqlDbType.Text,
                (object?)statusAsaas ?? DBNull.Value);

            comando.Parameters.AddWithValue(
                "data_pagamento",
                NpgsqlDbType.TimestampTz,
                (object?)dataPagamento?.ToUniversalTime()
                    ?? DBNull.Value);

            comando.Parameters.AddWithValue(
                "asaas_payment_id",
                NpgsqlDbType.Text,
                asaasPaymentId);

            int linhasAfetadas =
                await comando.ExecuteNonQueryAsync(cancellationToken);

            return linhasAfetadas > 0;
        }

        // =====================================================
        // PROCESSAR EVENTO DO WEBHOOK
        // =====================================================


        public async Task<bool> ProcessarEventoWebhookAsync(
            string eventoId,
            string tipoEvento,
            string pagamentoAsaasId,
            string? statusAsaas,
            string payloadJson,
            DateTimeOffset? dataPagamento = null,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(eventoId) ||
                string.IsNullOrWhiteSpace(pagamentoAsaasId))
            {
                throw new ArgumentException(
                    "Identificação do evento ou pagamento inválida.");
            }

            tipoEvento = tipoEvento.Trim().ToUpperInvariant();

            string statusPagamento;

            switch (tipoEvento)
            {
                case "PAYMENT_CONFIRMED":
                case "PAYMENT_RECEIVED":
                    statusPagamento = "PAGO";
                    break;

                case "PAYMENT_OVERDUE":
                    statusPagamento = "VENCIDO";
                    break;

                case "PAYMENT_REFUNDED":
                    statusPagamento = "ESTORNADO";
                    break;

                default:
                    throw new ArgumentException(
                        "Tipo de evento não suportado: " + tipoEvento);
            }

            DateTimeOffset pagamentoUtc =
                (dataPagamento ?? DateTimeOffset.UtcNow).ToUniversalTime();

            const string sqlRegistrarEvento = @"
        INSERT INTO public.asaas_webhook_eventos
        (
            id,
            evento,
            pagamento_asaas_id,
            payload
        )
        VALUES
        (
            @id,
            @evento,
            @pagamento_asaas_id,
            @payload
        )
        ON CONFLICT (id) DO NOTHING
        RETURNING id;
    ";

            const string sqlVerificarEvento = @"
        SELECT processado_em IS NOT NULL
        FROM public.asaas_webhook_eventos
        WHERE id = @id
        FOR UPDATE;
    ";

            const string sqlBuscarPagamento = @"
        SELECT
            id,
            assinatura_id,
            status
        FROM public.pagamentos
        WHERE asaas_payment_id = @pagamento_asaas_id
        FOR UPDATE;
    ";

            const string sqlAtualizarPagamento = @"
        UPDATE public.pagamentos
        SET
            status = @status,
            asaas_status = @asaas_status,
            data_pagamento = CASE
                WHEN @status = 'PAGO'
                THEN COALESCE(data_pagamento, @data_pagamento)
                ELSE data_pagamento
            END,
            atualizado_em = NOW()
        WHERE id = @pagamento_id;
    ";

            const string sqlAtivarAssinatura = @"
        UPDATE public.assinaturas
        SET
            status = 'ATIVA',
            assinatura_ativa = TRUE,

            data_inicio = COALESCE(
                data_inicio,
                @data_pagamento
            ),

            data_vencimento =
                GREATEST(
                    COALESCE(
                        data_vencimento,
                        @data_pagamento
                    ),
                    @data_pagamento
                ) + INTERVAL '30 days',

            carencia_ate =
                GREATEST(
                    COALESCE(
                        data_vencimento,
                        @data_pagamento
                    ),
                    @data_pagamento
                ) + INTERVAL '33 days',

            data_fim = NULL,
            atualizado_em = NOW()

        WHERE id = @assinatura_id;
    ";

            const string sqlCancelarAssinatura = @"
        UPDATE public.assinaturas
        SET
            status = 'CANCELADA',
            assinatura_ativa = FALSE,
            data_fim = NOW(),
            atualizado_em = NOW()
        WHERE id = @assinatura_id;
    ";

            const string sqlFinalizarEvento = @"
        UPDATE public.asaas_webhook_eventos
        SET
            processado_em = NOW(),
            erro = NULL
        WHERE id = @id;
    ";

            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync(cancellationToken);

            await using var transacao =
                await conexao.BeginTransactionAsync(cancellationToken);

            try
            {
                // 1. Registrar evento.

                object? eventoInserido;

                await using (var comando = new NpgsqlCommand(
                    sqlRegistrarEvento,
                    conexao,
                    transacao))
                {
                    comando.Parameters.AddWithValue(
                        "id",
                        NpgsqlDbType.Text,
                        eventoId);

                    comando.Parameters.AddWithValue(
                        "evento",
                        NpgsqlDbType.Text,
                        tipoEvento);

                    comando.Parameters.AddWithValue(
                        "pagamento_asaas_id",
                        NpgsqlDbType.Text,
                        pagamentoAsaasId);

                    comando.Parameters.AddWithValue(
                        "payload",
                        NpgsqlDbType.Jsonb,
                        payloadJson);

                    eventoInserido =
                        await comando.ExecuteScalarAsync(cancellationToken);
                }

                // 2. Verificar se o evento já foi processado.

                if (eventoInserido == null)
                {
                    await using var comando = new NpgsqlCommand(
                        sqlVerificarEvento,
                        conexao,
                        transacao);

                    comando.Parameters.AddWithValue(
                        "id",
                        NpgsqlDbType.Text,
                        eventoId);

                    var resultado =
                        await comando.ExecuteScalarAsync(cancellationToken);

                    if (resultado == null || resultado == DBNull.Value)
                    {
                        throw new InvalidOperationException(
                            "Não foi possível localizar o evento registrado.");
                    }

                    bool eventoJaProcessado = (bool)resultado;

                    if (eventoJaProcessado)
                    {
                        await transacao.CommitAsync(cancellationToken);

                        Console.WriteLine(
                            "Webhook duplicado ignorado: " + eventoId);

                        return false;
                    }

                    // Evento existente, mas ainda não processado.
                    // Continua para tentar processá-lo novamente.
                }

                // 3. Localizar pagamento.

                Guid pagamentoId = Guid.Empty;
                Guid? assinaturaId = null;
                string statusAnterior = "";
                bool pagamentoEncontrado = false;

                await using (var comando = new NpgsqlCommand(
                    sqlBuscarPagamento,
                    conexao,
                    transacao))
                {
                    comando.Parameters.AddWithValue(
                        "pagamento_asaas_id",
                        NpgsqlDbType.Text,
                        pagamentoAsaasId);

                    await using var leitor =
                        await comando.ExecuteReaderAsync(cancellationToken);

                    if (await leitor.ReadAsync(cancellationToken))
                    {
                        pagamentoEncontrado = true;

                        pagamentoId = leitor.GetGuid(0);

                        assinaturaId = leitor.IsDBNull(1)
                            ? null
                            : leitor.GetGuid(1);

                        statusAnterior = leitor.IsDBNull(2)
                            ? ""
                            : leitor.GetString(2);
                    }
                }

                // 4. Pagamento não localizado.

                if (!pagamentoEncontrado)
                {
                    string erro =
                        "Pagamento não encontrado no Agropasto. " +
                        "ID recebido do Asaas: " + pagamentoAsaasId;

                    const string sqlRegistrarErro = @"
                UPDATE public.asaas_webhook_eventos
                SET
                    erro = @erro,
                    processado_em = NOW()
                WHERE id = @id;
            ";

                    await using var comandoErro = new NpgsqlCommand(
                        sqlRegistrarErro,
                        conexao,
                        transacao);

                    comandoErro.Parameters.AddWithValue(
                        "erro",
                        NpgsqlDbType.Text,
                        erro);

                    comandoErro.Parameters.AddWithValue(
                        "id",
                        NpgsqlDbType.Text,
                        eventoId);

                    await comandoErro.ExecuteNonQueryAsync(cancellationToken);

                    await transacao.CommitAsync(cancellationToken);

                    Console.WriteLine(
                        "Webhook recebido, mas pagamento não localizado. " +
                        "Evento: " + eventoId +
                        " | Pagamento: " + pagamentoAsaasId);

                    return false;
                }

                // 5. Proteger contra alterações indevidas de status.

                bool pagamentoJaPago =
                    string.Equals(
                        statusAnterior,
                        "PAGO",
                        StringComparison.OrdinalIgnoreCase);

                bool pagamentoEstornado =
                    string.Equals(
                        statusAnterior,
                        "ESTORNADO",
                        StringComparison.OrdinalIgnoreCase);

                bool ativarAssinatura = false;
                bool cancelarAssinatura = false;

                if (tipoEvento == "PAYMENT_CONFIRMED" ||
                    tipoEvento == "PAYMENT_RECEIVED")
                {
                    if (pagamentoJaPago || pagamentoEstornado)
                    {
                        statusPagamento = statusAnterior;
                    }
                    else
                    {
                        statusPagamento = "PAGO";
                        ativarAssinatura = true;
                    }
                }
                else if (tipoEvento == "PAYMENT_OVERDUE")
                {
                    if (pagamentoJaPago || pagamentoEstornado)
                    {
                        statusPagamento = statusAnterior;
                    }
                    else
                    {
                        statusPagamento = "VENCIDO";
                    }
                }
                else if (tipoEvento == "PAYMENT_REFUNDED")
                {
                    statusPagamento = "ESTORNADO";
                    cancelarAssinatura = true;
                }

                // 6. Atualizar pagamento.

                await using (var comando = new NpgsqlCommand(
                    sqlAtualizarPagamento,
                    conexao,
                    transacao))
                {
                    comando.Parameters.AddWithValue(
                        "status",
                        NpgsqlDbType.Text,
                        statusPagamento);

                    comando.Parameters.AddWithValue(
                        "asaas_status",
                        NpgsqlDbType.Text,
                        (object?)statusAsaas ?? DBNull.Value);

                    comando.Parameters.AddWithValue(
                        "data_pagamento",
                        NpgsqlDbType.TimestampTz,
                        pagamentoUtc);

                    comando.Parameters.AddWithValue(
                        "pagamento_id",
                        NpgsqlDbType.Uuid,
                        pagamentoId);

                    int linhasAfetadas =
                        await comando.ExecuteNonQueryAsync(cancellationToken);

                    if (linhasAfetadas == 0)
                    {
                        throw new InvalidOperationException(
                            "Não foi possível atualizar o pagamento.");
                    }
                }

                // 7. Ativar assinatura.

                if (assinaturaId.HasValue && ativarAssinatura)
                {
                    await using var comando = new NpgsqlCommand(
                        sqlAtivarAssinatura,
                        conexao,
                        transacao);

                    comando.Parameters.AddWithValue(
                        "data_pagamento",
                        NpgsqlDbType.TimestampTz,
                        pagamentoUtc);

                    comando.Parameters.AddWithValue(
                        "assinatura_id",
                        NpgsqlDbType.Uuid,
                        assinaturaId.Value);

                    int linhasAfetadas =
                        await comando.ExecuteNonQueryAsync(cancellationToken);

                    if (linhasAfetadas == 0)
                    {
                        throw new InvalidOperationException(
                            "Pagamento confirmado, mas a assinatura vinculada " +
                            "não foi encontrada.");
                    }
                }

                // 8. Cancelar assinatura em caso de estorno.

                if (assinaturaId.HasValue && cancelarAssinatura)
                {
                    await using var comando = new NpgsqlCommand(
                        sqlCancelarAssinatura,
                        conexao,
                        transacao);

                    comando.Parameters.AddWithValue(
                        "assinatura_id",
                        NpgsqlDbType.Uuid,
                        assinaturaId.Value);

                    await comando.ExecuteNonQueryAsync(cancellationToken);
                }

                // 9. Finalizar evento.

                await using (var comando = new NpgsqlCommand(
                    sqlFinalizarEvento,
                    conexao,
                    transacao))
                {
                    comando.Parameters.AddWithValue(
                        "id",
                        NpgsqlDbType.Text,
                        eventoId);

                    await comando.ExecuteNonQueryAsync(cancellationToken);
                }

                await transacao.CommitAsync(cancellationToken);

                Console.WriteLine(
                    "Webhook processado. Evento: " + eventoId +
                    " | Pagamento: " + pagamentoAsaasId +
                    " | Status: " + statusPagamento);

                return true;
            }
            catch
            {
                await transacao.RollbackAsync(cancellationToken);
                throw;
            }
        }

        // =====================================================
        // BUSCAR PIX PENDENTE DO USUÁRIO
        // =====================================================


        public async Task<PagamentoPixPendente?> BuscarPixPendenteAsync(
            Guid usuarioId,
            CancellationToken cancellationToken = default)
        {
            const string sql = @"
            SELECT
                id,
                assinatura_id,
                asaas_payment_id,
                valor,
                data_expiracao_pix,
            data_vencimento
            FROM public.pagamentos
            WHERE usuario_id = @usuario_id
              AND UPPER(status) = 'PENDENTE'
            ORDER BY criado_em DESC
            LIMIT 1;
                ";

            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync(cancellationToken);

            await using var comando =
                new NpgsqlCommand(sql, conexao);

            comando.Parameters.AddWithValue(
                "usuario_id",
                NpgsqlDbType.Uuid,
                usuarioId);

            await using var leitor =
                await comando.ExecuteReaderAsync(cancellationToken);

            if (!await leitor.ReadAsync(cancellationToken))
                return null;

            return new PagamentoPixPendente
            {
                PagamentoId = leitor.GetGuid(0),
                AssinaturaId = leitor.GetGuid(1),
                AsaasPaymentId = leitor.GetString(2),
                Valor = leitor.GetDecimal(3),
                DataVencimento = leitor.GetFieldValue<DateOnly>(5),

                DataExpiracaoPix = leitor.IsDBNull(4)
                    ? null
                    : leitor.GetFieldValue<DateTimeOffset>(4)
            };
        }


        // =====================================================
        // ATUALIZAR EXPIRAÇÃO DO PIX
        // =====================================================

        public async Task<bool> AtualizarExpiracaoPixAsync(
            Guid usuarioId,
            Guid pagamentoId,
            DateTimeOffset dataExpiracao,
            CancellationToken cancellationToken = default)
        {
            const string sql = @"
        UPDATE public.pagamentos
        SET
            data_expiracao_pix = @data_expiracao_pix,
            atualizado_em = NOW()
        WHERE id = @pagamento_id
          AND usuario_id = @usuario_id
          AND UPPER(status) = 'PENDENTE';
    ";

            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync(cancellationToken);

            await using var comando =
                new NpgsqlCommand(sql, conexao);

            comando.Parameters.AddWithValue(
                "data_expiracao_pix",
                NpgsqlDbType.TimestampTz,
                dataExpiracao.ToUniversalTime());

            comando.Parameters.AddWithValue(
                "pagamento_id",
                NpgsqlDbType.Uuid,
                pagamentoId);

            comando.Parameters.AddWithValue(
                "usuario_id",
                NpgsqlDbType.Uuid,
                usuarioId);

            int linhasAfetadas =
                await comando.ExecuteNonQueryAsync(cancellationToken);

            return linhasAfetadas > 0;
        }


        // =====================================================
        // CONSULTAR SITUAÇÃO DA ASSINATURA E PERÍODO DE TESTE
        // =====================================================

        public async Task<SituacaoAssinatura?> ConsultarSituacaoAssinaturaAsync(
            Guid usuarioId,
            CancellationToken cancellationToken = default)
        {
            const string sql = @"
        WITH assinatura AS
        (
            SELECT
                id,
                plano,
                status,
                assinatura_ativa,
                data_inicio,
                data_vencimento,
                carencia_ate
            FROM public.assinaturas
            WHERE usuario_id = @usuario_id
            ORDER BY criado_em DESC
            LIMIT 1
        ),
        teste AS
        (
            SELECT
                usuario_id,
                dias_teste,
                data_inicio,
                data_fim
            FROM public.periodos_teste
            WHERE usuario_id = @usuario_id
            LIMIT 1
        )

        SELECT
            COALESCE(
                a.id,
                '00000000-0000-0000-0000-000000000000'::UUID
            ) AS assinatura_id,

            COALESCE(a.plano, 'Agropasto') AS plano,

            COALESCE(
                a.status,
                CASE
                    WHEN t.usuario_id IS NOT NULL
                         AND NOW() < t.data_fim
                    THEN 'TESTE'

                    WHEN t.usuario_id IS NOT NULL
                    THEN 'TESTE_EXPIRADO'

                    ELSE 'SEM_ASSINATURA'
                END
            ) AS status,

            a.data_inicio,
            a.data_vencimento,
            a.carencia_ate,

            (
                COALESCE(a.assinatura_ativa, FALSE) = TRUE
                AND a.status = 'ATIVA'
                AND a.carencia_ate IS NOT NULL
                AND NOW() <= a.carencia_ate
            ) AS acesso_assinatura,

            (t.usuario_id IS NOT NULL) AS teste_cadastrado,

            (
                t.usuario_id IS NOT NULL
                AND NOW() >= t.data_inicio
                AND NOW() < t.data_fim
            ) AS teste_ativo,

            COALESCE(t.dias_teste, 0) AS dias_teste,

            CASE
                WHEN t.usuario_id IS NOT NULL
                     AND NOW() < t.data_fim
                THEN GREATEST(
                    CEIL(
                        EXTRACT(EPOCH FROM (t.data_fim - NOW()))
                        / 86400.0
                    )::INTEGER,
                    0
                )
                ELSE 0
            END AS dias_restantes,

            t.data_inicio AS data_inicio_teste,
            t.data_fim AS data_fim_teste,

            (a.id IS NOT NULL) AS assinatura_existe,

            (
                (
                    COALESCE(a.assinatura_ativa, FALSE) = TRUE
                    AND a.status = 'ATIVA'
                    AND a.carencia_ate IS NOT NULL
                    AND NOW() <= a.carencia_ate
                )
                OR EXISTS (
                    SELECT 1
                    FROM public.assinaturas ap
                    WHERE ap.usuario_id = @usuario_id
                      AND ap.assinatura_permanente = TRUE
                )
                OR (
                    t.usuario_id IS NOT NULL
                    AND NOW() >= t.data_inicio
                    AND NOW() < t.data_fim
                )
            ) AS acesso_liberado,

            EXISTS (
                SELECT 1
                FROM public.assinaturas ap
                WHERE ap.usuario_id = @usuario_id
                  AND ap.assinatura_permanente = TRUE
            ) AS assinatura_permanente

        FROM (SELECT 1) AS base

        LEFT JOIN assinatura a ON TRUE
        LEFT JOIN teste t ON TRUE

        WHERE a.id IS NOT NULL
           OR t.usuario_id IS NOT NULL
           OR EXISTS (
               SELECT 1
               FROM public.assinaturas ap
               WHERE ap.usuario_id = @usuario_id
                 AND ap.assinatura_permanente = TRUE
           );
            ";

            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync(cancellationToken);

            await using var comando =
                new NpgsqlCommand(sql, conexao);

            comando.Parameters.AddWithValue(
                "usuario_id",
                NpgsqlDbType.Uuid,
                usuarioId);

            await using var leitor =
                await comando.ExecuteReaderAsync(cancellationToken);

            if (!await leitor.ReadAsync(cancellationToken))
                return null;

            return new SituacaoAssinatura
            {
                AssinaturaId = leitor.GetGuid(0),

                Plano = leitor.GetString(1),

                Status = leitor.GetString(2),

                DataInicio = leitor.IsDBNull(3)
                    ? null
                    : leitor.GetFieldValue<DateTimeOffset>(3),

                DataVencimento = leitor.IsDBNull(4)
                    ? null
                    : leitor.GetFieldValue<DateTimeOffset>(4),

                CarenciaAte = leitor.IsDBNull(5)
                    ? null
                    : leitor.GetFieldValue<DateTimeOffset>(5),

                TesteCadastrado = leitor.GetBoolean(7),

                TesteAtivo = leitor.GetBoolean(8),

                DiasTeste = leitor.GetInt32(9),

                DiasRestantes = leitor.GetInt32(10),

                DataInicioTeste = leitor.IsDBNull(11)
                    ? null
                    : leitor.GetFieldValue<DateTimeOffset>(11),

                DataFimTeste = leitor.IsDBNull(12)
                    ? null
                    : leitor.GetFieldValue<DateTimeOffset>(12),

                AssinaturaExiste = leitor.GetBoolean(13),

                AcessoLiberado = leitor.GetBoolean(14),

                AssinaturaPermanente = leitor.GetBoolean(15)
            };
        }



        public async Task<IAsyncDisposable> AdquirirBloqueioPixAsync(
            Guid usuarioId,
            CancellationToken cancellationToken = default)
        {
            var conexao = new NpgsqlConnection(_connectionString);

            try
            {
                await conexao.OpenAsync(cancellationToken);

                const string sql = @"
            SELECT pg_advisory_lock(
                hashtextextended(@chave, 0)
            );
        ";

                await using var comando =
                    new NpgsqlCommand(sql, conexao);

                comando.Parameters.AddWithValue(
                    "chave",
                    NpgsqlDbType.Text,
                    "PIX:" + usuarioId.ToString("N"));

                await comando.ExecuteNonQueryAsync(cancellationToken);

                return new BloqueioPix(conexao, "PIX:" + usuarioId.ToString("N"));
            }
            catch
            {
                await conexao.DisposeAsync();
                throw;
            }
        }


        private sealed class BloqueioPix : IAsyncDisposable
        {
            private readonly NpgsqlConnection _conexao;
            private readonly string _chave;

            public BloqueioPix(
                NpgsqlConnection conexao,
                string chave)
            {
                _conexao = conexao;
                _chave = chave;
            }

            public async ValueTask DisposeAsync()
            {
                try
                {
                    if (_conexao.State == System.Data.ConnectionState.Open)
                    {
                        await using var comando =
                            new NpgsqlCommand(
                                "SELECT pg_advisory_unlock(hashtextextended(@chave, 0));",
                                _conexao);

                        comando.Parameters.AddWithValue(
                            "chave",
                            NpgsqlDbType.Text,
                            _chave);

                        await comando.ExecuteNonQueryAsync();
                    }
                }
                finally
                {
                    await _conexao.DisposeAsync();
                }
            }
        }


    }

    // =========================================================
    // MODELO DO CLIENTE
    // =========================================================

    public class ClientePagamento
    {
        public string? AsaasCustomerId { get; set; }

        public string Nome { get; set; } = "";

        public string Email { get; set; } = "";
    }

    // =========================================================
    // MODELO DA SITUAÇÃO DA ASSINATURA
    // =========================================================


    public class SituacaoAssinatura
    {
        public Guid AssinaturaId { get; set; }

        public string Plano { get; set; } = "";

        public string Status { get; set; } = "";

        public DateTimeOffset? DataInicio { get; set; }

        public DateTimeOffset? DataVencimento { get; set; }

        public DateTimeOffset? CarenciaAte { get; set; }

        // =========================================
        // PERÍODO DE TESTE
        // =========================================

        public bool TesteCadastrado { get; set; }

        public bool TesteAtivo { get; set; }

        public int DiasTeste { get; set; }

        public int DiasRestantes { get; set; }

        public DateTimeOffset? DataInicioTeste { get; set; }

        public DateTimeOffset? DataFimTeste { get; set; }

        // =========================================
        // CONTROLE DE ACESSO
        // =========================================

        public bool AssinaturaExiste { get; set; }

        public bool AcessoLiberado { get; set; }

        public bool AssinaturaPermanente { get; set; }
    }



    public class PagamentoPixPendente
    {
        public Guid PagamentoId { get; set; }

        public Guid AssinaturaId { get; set; }

        public string AsaasPaymentId { get; set; } = "";

        public decimal Valor { get; set; }

        public DateTimeOffset? DataExpiracaoPix { get; set; }

        public DateOnly DataVencimento { get; set; }
    }
}
