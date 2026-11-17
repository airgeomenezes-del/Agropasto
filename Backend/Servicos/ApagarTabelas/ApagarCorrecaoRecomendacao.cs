using Npgsql;

namespace Backend.Services
{
    public class LimpezaCorrecaoRecomendacao
    {
        private readonly string _connectionString;
        private readonly ILogger<LimpezaCorrecaoRecomendacao> _logger;

        public LimpezaCorrecaoRecomendacao(
            IConfiguration configuration,
            ILogger<LimpezaCorrecaoRecomendacao> logger)
        {
            _logger = logger;

            _connectionString =
                configuration.GetConnectionString("Supabase")
                ?? throw new Exception(
                    "Conexão com Supabase não encontrada.");
        }

        public async Task<(int Correcoes, int Recomendacoes)>
            LimparTabelas(string usuarioId)
        {
            if (string.IsNullOrWhiteSpace(usuarioId))
            {
                throw new ArgumentException(
                    "Usuário não identificado.");
            }

            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync();

            await using var transacao =
                await conexao.BeginTransactionAsync();

            try
            {
                _logger.LogInformation(
                    "Iniciando limpeza para usuário {UsuarioId}",
                    usuarioId);

                int correcoes;
                int recomendacoes;

                // ==========================================
                // APAGAR CORREÇÕES
                // ==========================================

                const string sqlCorrecao = @"
                    DELETE FROM public.""CorrecaoSolo""
                    WHERE usuario_id = @usuario_id;
                ";

                await using (var cmd =
                    new NpgsqlCommand(
                        sqlCorrecao,
                        conexao,
                        transacao))
                {
                    cmd.Parameters.AddWithValue(
                        "usuario_id",
                        usuarioId);

                    correcoes =
                        await cmd.ExecuteNonQueryAsync();
                }

                // ==========================================
                // APAGAR RECOMENDAÇÕES
                // ==========================================

                const string sqlRecomendacao = @"
                    DELETE FROM public.""RecomendacaoAdubacao""
                    WHERE usuario_id = @usuario_id;
                ";

                await using (var cmd =
                    new NpgsqlCommand(
                        sqlRecomendacao,
                        conexao,
                        transacao))
                {
                    cmd.Parameters.AddWithValue(
                        "usuario_id",
                        usuarioId);

                    recomendacoes =
                        await cmd.ExecuteNonQueryAsync();
                }

                await transacao.CommitAsync();

                _logger.LogInformation(
                    "Limpeza concluída. Usuário={UsuarioId}, Correções={Correcoes}, Recomendações={Recomendacoes}",
                    usuarioId,
                    correcoes,
                    recomendacoes);

                return (correcoes, recomendacoes);
            }
            catch (Exception ex)
            {
                await transacao.RollbackAsync();

                _logger.LogError(
                    ex,
                    "Erro ao limpar dados do usuário {UsuarioId}",
                    usuarioId);

                throw;
            }
        }
    }
}