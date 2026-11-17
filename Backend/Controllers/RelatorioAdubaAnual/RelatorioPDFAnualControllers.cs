
using Agropasto.Caches;
using Backend.Services;
using Backend.Transferencias;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Globalization;
using System.Security.Claims;
using Backend.Pagamentos.Filtros;

namespace Backend.Controllers
{
    [Authorize]
    [ExigirAssinatura]
    [ApiController]
    [Route("api/relatorios/adubacao-anual")]   
    public class RelatoriosAdubacaoAnualController : ControllerBase
    {
        private readonly SupabaseService _supabase;
        private readonly RelatorioAdubacaoAnualPdfService _relatorioPdf;
        private readonly LimpezaCorrecaoRecomendacao _limpeza;
        private readonly ILogger<RelatoriosAdubacaoAnualController> _logger;
        private readonly string _connectionString;

        public RelatoriosAdubacaoAnualController(
            SupabaseService supabase,
            RelatorioAdubacaoAnualPdfService relatorioPdf,
            LimpezaCorrecaoRecomendacao limpeza,
            ILogger<RelatoriosAdubacaoAnualController> logger,
            IConfiguration configuration)
        {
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
            [FromBody] RelatorioAdubacaoAnualPdfRequest request)
        {
            try
            {
                var usuarioId = ObterUsuarioId();

                if (string.IsNullOrWhiteSpace(usuarioId))
                    return Unauthorized("Usuário não identificado.");

                if (request == null)
                    return BadRequest(
                        "Dados do relatório não informados.");

                if (request.AnaliseId <= 0)
                    return BadRequest(
                        "Informe uma análise válida.");

                if (request.Fases == null ||
                    request.Fases.Count == 0)
                {
                    return BadRequest(
                        "Não há fases de adubação no relatório.");
                }

                if (request.Fases.Any(f =>
                    f == null || f.Fertilizantes == null))
                {
                    return BadRequest(
                        "Há uma fase com dados de fertilizantes inválidos.");
                }

                // BUSCAR ANÁLISE

                var analise = await _supabase.BuscarAnalise(
                    request.AnaliseId,
                    usuarioId);

                if (analise == null)
                    return NotFound(
                        "Análise não encontrada ou sem acesso.");

                // BUSCAR INTERPRETAÇÃO

                var interpretacao = await _supabase.InterpretarAnalise(
                    request.AnaliseId,
                    usuarioId);

                if (interpretacao == null)
                    return NotFound(
                        "Não foi possível obter a interpretação da análise de solo.");

                // BUSCAR CORREÇÃO DO SOLO

                var correcaoSolo = await BuscarCorrecaoSolo(
                    request.AnaliseId,
                    usuarioId);

                if (correcaoSolo == null)
                    return NotFound(
                        "Não foi encontrada a correção do solo para esta análise.");

                // GERAR PDF

                var pdf = _relatorioPdf.GerarPdf(
                    analise,
                    interpretacao,
                    request,
                    correcaoSolo);

                if (pdf == null || pdf.Length == 0)
                    return StatusCode(
                        500,
                        "Não foi possível gerar o PDF.");

                _logger.LogInformation(
                    "Relatório anual PDF gerado. " +
                    "Usuário: {UsuarioId}; " +
                    "Análise: {AnaliseId}; " +
                    "PDF: {Tamanho} bytes.",
                    usuarioId,
                    request.AnaliseId,
                    pdf.Length);

                return File(
                    pdf,
                    "application/pdf",
                    $"Relatorio_AgroPasto_Anual_{request.AnaliseId}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Erro ao gerar relatório anual da análise {AnaliseId}.",
                    request?.AnaliseId);

                return StatusCode(
                    500,
                    "Ocorreu um erro ao gerar o relatório de adubação anual.");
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
                WHERE ""analise_id"" = @analiseId
                  AND ""usuario_id"" = @usuarioId
                ORDER BY data_criacao DESC
                LIMIT 1;
            ";

            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync();

            await using var comando =
                new NpgsqlCommand(sql, conexao);

            comando.Parameters.AddWithValue(
                "analiseId", analiseId);

            comando.Parameters.AddWithValue(
                "usuarioId", usuarioId);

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

                prnt =
                    LerDouble(reader, "prnt"),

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
        // CONVERSÕES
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
                $"Não foi possível converter '{coluna}' para double. " +
                $"Valor: '{texto}'.");
        }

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
                $"Não foi possível converter '{coluna}' para int. " +
                $"Valor: '{texto}'.");
        }

        private static string LerString(
            NpgsqlDataReader reader,
            string coluna)
        {
            int ordinal = reader.GetOrdinal(coluna);

            if (reader.IsDBNull(ordinal))
                return "";

            return reader.GetValue(ordinal)?.ToString() ?? "";
        }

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
                $"Não foi possível converter '{coluna}' para DateTime. " +
                $"Valor: '{texto}'.");
        }

        // =========================================================
        // LIMPAR DADOS DO USUÁRIO AUTENTICADO
        // UTILIZA O SERVIÇO CENTRALIZADO
        // =========================================================

        [HttpDelete("limpar-dados")]
        public async Task<IActionResult> LimparDados()
        {
            var usuarioId = ObterUsuarioId();

            if (string.IsNullOrWhiteSpace(usuarioId))
            {
                return Unauthorized(new
                {
                    sucesso = false,
                    mensagem = "Usuário não identificado."
                });
            }

            try
            {
                var resultado =
                    await _limpeza.LimparTabelas(usuarioId);

                int totalExcluido =
                    resultado.Correcoes +
                    resultado.Recomendacoes;

                _logger.LogInformation(
                    "Limpeza de dados pelo relatório anual. " +
                    "Usuário: {UsuarioId}; " +
                    "Correções excluídas: {Correcoes}; " +
                    "Recomendações excluídas: {Recomendacoes}; " +
                    "Total: {Total}.",
                    usuarioId,
                    resultado.Correcoes,
                    resultado.Recomendacoes,
                    totalExcluido);

                return Ok(new
                {
                    sucesso = true,
                    mensagem = "Limpeza concluída com sucesso.",

                    correcoesExcluidas = resultado.Correcoes,

                    recomendacoesExcluidas =
                        resultado.Recomendacoes,

                    totalExcluido,

                    analisesPreservadas = true,
                    interpretacoesPreservadas = true
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Erro ao limpar dados do usuário {UsuarioId}.",
                    usuarioId);

                return StatusCode(500, new
                {
                    sucesso = false,
                    mensagem =
                        "Não foi possível excluir os dados do usuário."
                });
            }
        }
    }
}
