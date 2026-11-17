
using Agropasto.Caches;
using Backend.Services;
using Backend.Transferencias;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Npgsql;
using System;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using Backend.Pagamentos.Filtros;

namespace Backend.Controllers
{
    [Authorize]
    [ExigirAssinatura]
    [ApiController]
    [Route("api/relatorios")]    
    public class RelatoriosController : ControllerBase
    {
        private readonly RecomendacaoAdubacaoSupabase _recomendacaoAdubacao;
        private readonly SupabaseService _supabase;
        private readonly RelatorioPdfService _relatorioPdf;
        private readonly LimpezaCorrecaoRecomendacao _limpeza;
        private readonly string _connectionString;
        private readonly ILogger<RelatoriosController> _logger;

        public RelatoriosController(
            RecomendacaoAdubacaoSupabase recomendacaoAdubacao,
            SupabaseService supabase,
            RelatorioPdfService relatorioPdf,
            LimpezaCorrecaoRecomendacao limpeza,
            IConfiguration configuration,
            ILogger<RelatoriosController> logger)
        {
            _recomendacaoAdubacao = recomendacaoAdubacao;
            _supabase = supabase;
            _relatorioPdf = relatorioPdf;
            _limpeza = limpeza;
            _logger = logger;

            _connectionString =
                configuration.GetConnectionString("Supabase")
                ?? throw new InvalidOperationException(
                    "ConnectionStrings:Supabase não foi configurada.");
        }

        // =========================================================
        // IDENTIFICAR USUÁRIO AUTENTICADO
        // =========================================================

        private string? ObterUsuarioId()
        {
            return User.FindFirstValue("sub")
                ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        }

        // =========================================================
        // GERAR PDF
        // =========================================================

        [HttpPost("pdf")]
        public async Task<IActionResult> GerarPdf(
            [FromBody] RelatorioPdfRequest request)
        {
            try
            {
                var usuarioId = ObterUsuarioId();

                if (string.IsNullOrWhiteSpace(usuarioId))
                    return Unauthorized("Usuário não identificado.");

                if (request == null)
                    return BadRequest(
                        "A requisição do relatório não foi informada.");

                if (request.AnaliseId <= 0)
                    return BadRequest("A análise informada é inválida.");

                if (request.ForrageiraId <= 0)
                    return BadRequest("A forrageira informada é inválida.");

                if (request.Prnt <= 0 || request.Prnt > 100)
                    return BadRequest(
                        "O PRNT deve estar entre 0 e 100%.");

                if (request.SaturacaoDesejada <= 0 ||
                    request.SaturacaoDesejada > 100)
                    return BadRequest(
                        "A saturação por bases desejada deve estar entre 0 e 100%.");

                if (request.Fertilizantes == null ||
                    request.Fertilizantes.Count == 0)
                    return BadRequest(
                        "Nenhum fertilizante foi informado para o relatório.");

                // BUSCAR ANÁLISE

                var analise = await _supabase.BuscarAnalise(
                    request.AnaliseId,
                    usuarioId);

                if (analise == null)
                    return NotFound(
                        "A análise não foi encontrada ou não pertence ao usuário.");

                // BUSCAR INTERPRETAÇÃO

                var interpretacao = await _supabase.InterpretarAnalise(
                    request.AnaliseId,
                    usuarioId);

                if (interpretacao == null)
                    return NotFound(
                        "Não foi possível obter a interpretação da análise.");

                // BUSCAR CORREÇÃO DO SOLO

                var correcaoSolo = await BuscarCorrecaoSolo(
                    request.AnaliseId,
                    usuarioId);

                if (correcaoSolo == null)
                    return NotFound(
                        "Não foi encontrada a correção do solo para esta análise.");

                // BUSCAR RECOMENDAÇÃO DE ADUBAÇÃO

                var recomendacao = await _recomendacaoAdubacao
                    .BuscarParaRelatorio(
                        request.AnaliseId,
                        request.ForrageiraId,
                        usuarioId);

                if (recomendacao == null)
                    return NotFound(
                        "Não foi encontrada uma recomendação de adubação para esta análise e forrageira.");

                // DADOS INFORMADOS PELO USUÁRIO

                recomendacao.prnt = request.Prnt;
                recomendacao.saturacao_desejada =
                    request.SaturacaoDesejada;

                // VALIDAR FERTILIZANTES

                var fertilizantesValidos = request.Fertilizantes
                    .Where(x =>
                        x != null &&
                        !string.IsNullOrWhiteSpace(x.Nome) &&
                        x.Quantidade > 0)
                    .ToList();

                if (fertilizantesValidos.Count == 0)
                    return BadRequest(
                        "Nenhum fertilizante utilizado foi informado.");

                // GERAR PDF

                var pdf = _relatorioPdf.GerarPdf(
                    analise,
                    interpretacao,
                    recomendacao,
                    fertilizantesValidos,
                    correcaoSolo);

                if (pdf == null || pdf.Length == 0)
                    return StatusCode(
                        500,
                        "Não foi possível gerar o PDF.");

                // A RECOMENDAÇÃO NÃO É EXCLUÍDA AQUI.
                // A LIMPEZA É FEITA NO ENDPOINT limpar-dados.

                _logger.LogInformation(
                    "Relatório PDF gerado. Usuário: {UsuarioId}; " +
                    "Análise: {AnaliseId}; Forrageira: {ForrageiraId}; " +
                    "Fertilizantes: {QuantidadeFertilizantes}; " +
                    "Saturação: {Saturacao}; PRNT: {Prnt}; " +
                    "PDF: {Tamanho} bytes.",
                    usuarioId,
                    request.AnaliseId,
                    request.ForrageiraId,
                    fertilizantesValidos.Count,
                    correcaoSolo.saturacao_desejada,
                    correcaoSolo.prnt,
                    pdf.Length);

                return File(
                    pdf,
                    "application/pdf",
                    $"Relatorio_AgroPasto_{request.AnaliseId}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Erro ao gerar relatório PDF da análise {AnaliseId}.",
                    request?.AnaliseId);

                return StatusCode(
                    500,
                    $"Erro ao gerar relatório: {ex.Message}");
            }
        }

        // =========================================================
        // BUSCAR CORREÇÃO DO SOLO
        // =========================================================

        private async Task<CorrecaoSolo?> BuscarCorrecaoSolo(
            int analiseId,
            string usuarioId)
        {
            const string sql = @"
                SELECT
                    id,
                    usuario_id,
                    analise_id,
                    cliente,
                    grupo,
                    forrageira,
                    exigencia,
                    saturacao_desejada,
                    prnt,
                    superficie_calagem,
                    incorporacao_calagem,
                    superficie_gessagem,
                    incorporacao_gessagem,
                    necessidade_calagem,
                    necessidade_gessagem,
                    data_criacao,
                    necessidade_calagem_total,
                    necessidade_gessagem_total
                FROM public.""CorrecaoSolo""
                WHERE analise_id = @analiseId
                  AND usuario_id = @usuarioId
                ORDER BY data_criacao DESC
                LIMIT 1;
            ";

            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync();

            await using var comando =
                new NpgsqlCommand(sql, conexao);

            comando.Parameters.AddWithValue("analiseId", analiseId);
            comando.Parameters.AddWithValue("usuarioId", usuarioId);

            await using var reader =
                await comando.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
                return null;

            return new CorrecaoSolo
            {
                id = LerInt(reader, "id"),
                usuario_id = LerString(reader, "usuario_id"),
                analise_id = LerInt(reader, "analise_id"),
                cliente = LerString(reader, "cliente"),
                grupo = LerString(reader, "grupo"),
                forrageira = LerString(reader, "forrageira"),
                exigencia = LerString(reader, "exigencia"),

                saturacao_desejada =
                    LerDouble(reader, "saturacao_desejada"),

                prnt = LerDouble(reader, "prnt"),

                superficie_calagem =
                    LerDouble(reader, "superficie_calagem"),

                incorporacao_calagem =
                    LerDouble(reader, "incorporacao_calagem"),

                superficie_gessagem =
                    LerDouble(reader, "superficie_gessagem"),

                incorporacao_gessagem =
                    LerDouble(reader, "incorporacao_gessagem"),

                necessidade_calagem =
                    LerDouble(reader, "necessidade_calagem"),

                necessidade_gessagem =
                    LerDouble(reader, "necessidade_gessagem"),

                data_criacao =
                    LerDateTime(reader, "data_criacao"),

                necessidade_calagem_total =
                    LerDouble(reader, "necessidade_calagem_total"),

                necessidade_gessagem_total =
                    LerDouble(reader, "necessidade_gessagem_total")
            };
        }

        // =========================================================
        // CONVERSÃO PARA DOUBLE
        // =========================================================

        private static double LerDouble(
            NpgsqlDataReader reader,
            string coluna)
        {
            int ordinal = reader.GetOrdinal(coluna);

            if (reader.IsDBNull(ordinal))
                return 0;

            object valor = reader.GetValue(ordinal);

            if (valor is double d) return d;
            if (valor is decimal dec) return (double)dec;
            if (valor is float f) return f;
            if (valor is int i) return i;
            if (valor is long l) return l;

            string texto = valor.ToString()?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(texto))
                return 0;

            if (double.TryParse(
                texto,
                NumberStyles.Any,
                CultureInfo.InvariantCulture,
                out double resultado))
                return resultado;

            if (double.TryParse(
                texto,
                NumberStyles.Any,
                new CultureInfo("pt-BR"),
                out resultado))
                return resultado;

            throw new InvalidOperationException(
                $"Não foi possível converter a coluna '{coluna}' " +
                $"para double. Valor encontrado: '{texto}'.");
        }

        // =========================================================
        // CONVERSÃO PARA INT
        // =========================================================

        private static int LerInt(
            NpgsqlDataReader reader,
            string coluna)
        {
            int ordinal = reader.GetOrdinal(coluna);

            if (reader.IsDBNull(ordinal))
                return 0;

            object valor = reader.GetValue(ordinal);

            if (valor is int i) return i;
            if (valor is long l) return checked((int)l);

            string texto = valor.ToString()?.Trim() ?? "";

            if (int.TryParse(
                texto,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out int resultado))
                return resultado;

            throw new InvalidOperationException(
                $"Não foi possível converter a coluna '{coluna}' " +
                $"para int. Valor encontrado: '{texto}'.");
        }

        // =========================================================
        // CONVERSÃO PARA STRING
        // =========================================================

        private static string LerString(
            NpgsqlDataReader reader,
            string coluna)
        {
            int ordinal = reader.GetOrdinal(coluna);

            if (reader.IsDBNull(ordinal))
                return "";

            return reader.GetValue(ordinal)?.ToString() ?? "";
        }

        // =========================================================
        // CONVERSÃO PARA DATETIME
        // =========================================================

        private static DateTime LerDateTime(
            NpgsqlDataReader reader,
            string coluna)
        {
            int ordinal = reader.GetOrdinal(coluna);

            if (reader.IsDBNull(ordinal))
                return DateTime.MinValue;

            object valor = reader.GetValue(ordinal);

            if (valor is DateTime data)
                return data;

            string texto = valor.ToString()?.Trim() ?? "";

            if (DateTime.TryParse(
                texto,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime resultado))
                return resultado;

            throw new InvalidOperationException(
                $"Não foi possível converter a coluna '{coluna}' " +
                $"para DateTime. Valor encontrado: '{texto}'.");
        }

        // =========================================================
        // LIMPAR DADOS DO USUÁRIO AUTENTICADO
        // =========================================================

        [HttpDelete("limpar-dados")]
        public async Task<IActionResult> LimparDados()
        {
            var usuarioId =
                User.FindFirstValue("sub")
                ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrWhiteSpace(usuarioId))
                return Unauthorized(new
                {
                    sucesso = false,
                    mensagem = "Usuário não identificado."
                });

            try
            {
                var resultado =
                    await _limpeza.LimparTabelas(usuarioId);

                return Ok(new
                {
                    sucesso = true,
                    correcoesExcluidas = resultado.Correcoes,
                    recomendacoesExcluidas = resultado.Recomendacoes,
                    totalExcluido =
                        resultado.Correcoes + resultado.Recomendacoes,
                    analisesPreservadas = true,
                    interpretacoesPreservadas = true
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Erro ao limpar dados do usuário {UsuarioId}",
                    usuarioId);

                return StatusCode(500, new
                {
                    sucesso = false,
                    mensagem = "Erro ao excluir os dados."
                });
            }
        }
    }
}
