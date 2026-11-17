using Npgsql;

namespace Agropasto.Caches
{
    public class CorrecaoSoloSupabase
    {
        private readonly string _connectionString;

        public CorrecaoSoloSupabase(IConfiguration configuration)
        {
            _connectionString =
                configuration.GetConnectionString("Supabase")
                ?? throw new Exception(
                    "Conexão com Supabase não encontrada.");
        }

        public async Task<CorrecaoSolo> SalvarCorrecao(
            CorrecaoSolo correcao)
        {
            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync();

            const string sql = @"
                INSERT INTO ""CorrecaoSolo""
                (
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
                    necessidade_calagem_total,
                    necessidade_gessagem_total,
                    data_criacao
                )
                VALUES
                (
                    @usuario_id,
                    @analise_id,
                    @cliente,
                    @grupo,
                    @forrageira,
                    @exigencia,
                    @saturacao_desejada,
                    @prnt,
                    @superficie_calagem,
                    @incorporacao_calagem,
                    @superficie_gessagem,
                    @incorporacao_gessagem,
                    @necessidade_calagem,
                    @necessidade_gessagem,
                    @necessidade_calagem_total,
                    @necessidade_gessagem_total,
                    @data_criacao
                )
                RETURNING
                    id,
                    data_criacao;
            ";

            await using var cmd =
                new NpgsqlCommand(sql, conexao);

            cmd.Parameters.AddWithValue(
                "@usuario_id",
                correcao.usuario_id);

            cmd.Parameters.AddWithValue(
                "@analise_id",
                correcao.analise_id);

            cmd.Parameters.AddWithValue(
                "@cliente",
                correcao.cliente ?? "");

            cmd.Parameters.AddWithValue(
                "@grupo",
                correcao.grupo ?? "");

            cmd.Parameters.AddWithValue(
                "@forrageira",
                correcao.forrageira ?? "");

            cmd.Parameters.AddWithValue(
                "@exigencia",
                correcao.exigencia ?? "");

            cmd.Parameters.AddWithValue(
                "@saturacao_desejada",
                correcao.saturacao_desejada);

            cmd.Parameters.AddWithValue(
                "@prnt",
                correcao.prnt);

            cmd.Parameters.AddWithValue(
                "@superficie_calagem",
                correcao.superficie_calagem);

            cmd.Parameters.AddWithValue(
                "@incorporacao_calagem",
                correcao.incorporacao_calagem);

            cmd.Parameters.AddWithValue(
                "@superficie_gessagem",
                correcao.superficie_gessagem);

            cmd.Parameters.AddWithValue(
                "@incorporacao_gessagem",
                correcao.incorporacao_gessagem);

            cmd.Parameters.AddWithValue(
                "@necessidade_calagem",
                correcao.necessidade_calagem);

            cmd.Parameters.AddWithValue(
                "@necessidade_gessagem",
                correcao.necessidade_gessagem);

            cmd.Parameters.AddWithValue(
              "@necessidade_calagem_total",
              correcao.necessidade_calagem_total);


            cmd.Parameters.AddWithValue(
                "@necessidade_gessagem_total",
                correcao.necessidade_gessagem_total);

            cmd.Parameters.AddWithValue(
                "@data_criacao",
                correcao.data_criacao);

            await using var reader =
                await cmd.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                correcao.id =
                    reader.GetInt32(
                        reader.GetOrdinal("id"));

                correcao.data_criacao =
                    reader.GetDateTime(
                        reader.GetOrdinal("data_criacao"));
            }

            return correcao;
        }


        public async Task ExcluirCorrecaoSolo(
     int analiseId,
     string usuarioId)
        {
            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync();

            const string sql = @"
        DELETE FROM ""CorrecaoSolo""
        WHERE ""analise_id"" = @analise_id
          AND ""usuario_id"" = @usuario_id;
    ";

            await using var cmd =
                new NpgsqlCommand(sql, conexao);

            cmd.Parameters.AddWithValue(
                "@analise_id",
                analiseId);

            cmd.Parameters.AddWithValue(
                "@usuario_id",
                usuarioId);

            await cmd.ExecuteNonQueryAsync();
        }






        public async Task<CorrecaoSolo?> BuscarCorrecaoSolo(
    int analiseId,
    string usuarioId)
        {
            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync();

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
            necessidade_calagem_total,
            necessidade_gessagem_total,
            data_criacao
        FROM ""CorrecaoSolo""
        WHERE ""analise_id"" = @analise_id
          AND ""usuario_id"" = @usuario_id
        ORDER BY ""id"" DESC
        LIMIT 1;
    ";

            await using var cmd =
                new NpgsqlCommand(sql, conexao);

            cmd.Parameters.AddWithValue(
                "@analise_id",
                analiseId);

            cmd.Parameters.AddWithValue(
                "@usuario_id",
                usuarioId);

            await using var reader =
                await cmd.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
                return null;

            var correcao = new CorrecaoSolo
            {
                id = Convert.ToInt32(
                    reader["id"]),

                usuario_id =
                    reader["usuario_id"]?.ToString(),

                analise_id = Convert.ToInt32(
                    reader["analise_id"]),

                cliente =
                    reader["cliente"]?.ToString(),

                grupo =
                    reader["grupo"]?.ToString(),

                forrageira =
                    reader["forrageira"]?.ToString(),

                exigencia =
                    reader["exigencia"]?.ToString(),

                saturacao_desejada =
                    Convert.ToDouble(
                        reader["saturacao_desejada"]),

                prnt =
                    Convert.ToDouble(
                        reader["prnt"]),

                superficie_calagem =
                    Convert.ToDouble(
                        reader["superficie_calagem"]),

                incorporacao_calagem =
                    Convert.ToDouble(
                        reader["incorporacao_calagem"]),

                superficie_gessagem =
                    Convert.ToDouble(
                        reader["superficie_gessagem"]),

                incorporacao_gessagem =
                    Convert.ToDouble(
                        reader["incorporacao_gessagem"]),

                necessidade_calagem =
                    Convert.ToDouble(
                        reader["necessidade_calagem"]),

                necessidade_gessagem =
                    Convert.ToDouble(
                        reader["necessidade_gessagem"]),

                necessidade_calagem_total =
                    Convert.ToDouble(
                        reader["necessidade_calagem_total"]),

                necessidade_gessagem_total =
                    Convert.ToDouble(
                        reader["necessidade_gessagem_total"]),

                data_criacao =
                    Convert.ToDateTime(
                        reader["data_criacao"])
            };

            return correcao;
        }
    }

    public class RecomendacaoAdubacaoSupabase
    {
        private readonly string _connectionString;

        public RecomendacaoAdubacaoSupabase(
            IConfiguration configuration)
        {
            _connectionString =
                configuration.GetConnectionString("Supabase")
                ?? throw new Exception(
                    "Conexão com Supabase não encontrada.");
        }


        public async Task<RecomendacaoAdubacaoPdf?>
    BuscarParaRelatorio(
        int analiseId,
        int forrageiraId,
        string usuarioId)
        {
            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync();

            const string sql = @"
        SELECT
            r.""analise_id"",
            r.""usuario_id"",
            r.""forrageira_id"",
            r.""cliente"",
            r.""grupo"",
            r.""forrageira"",
            r.""exigencia"",
            r.""sistema"",
            r.""area"",
            r.""necessidade_calagem"",
            r.""necessidade_gessagem"",
            r.""nitrogenio"",
            r.""fosforo"",
            r.""potassio"",
            r.""enxofre"",
            r.""prnt"",

            c.""saturacao_desejada"" AS ""saturacao_desejada""

                FROM ""RecomendacaoAdubacao"" r

                LEFT JOIN ""CorrecaoSolo"" c
                    ON c.""analise_id"" = r.""analise_id""
                    AND c.""usuario_id"" = r.""usuario_id""

                WHERE r.""analise_id"" = @analise_id
                  AND r.""forrageira_id"" = @forrageira_id
                  AND r.""usuario_id"" = @usuario_id

                ORDER BY r.""analise_id"" DESC,
                         c.""id"" DESC

                LIMIT 1;
            ";

            await using var cmd =
                new NpgsqlCommand(sql, conexao);

            cmd.Parameters.AddWithValue(
                "@analise_id",
                analiseId);

            cmd.Parameters.AddWithValue(
                "@forrageira_id",
                forrageiraId);

            cmd.Parameters.AddWithValue(
                "@usuario_id",
                usuarioId);

            await using var reader =
                await cmd.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
                return null;

            return new RecomendacaoAdubacaoPdf
            {
                analise_id =
                    Convert.ToInt32(
                        reader["analise_id"]),

                usuario_id =
                    reader["usuario_id"]?.ToString() ?? "",

                forrageira_id =
                    Convert.ToInt32(
                        reader["forrageira_id"]),

                cliente =
                    reader["cliente"]?.ToString() ?? "",

                grupo =
                    reader["grupo"]?.ToString() ?? "",

                forrageira =
                    reader["forrageira"]?.ToString() ?? "",

                exigencia =
                    reader["exigencia"]?.ToString() ?? "",

                sistema =
                    reader["sistema"]?.ToString() ?? "",

                area =
                    LerDoubleSeguro(
                        reader,
                        "area"),

                necessidade_calagem =
                    LerDoubleSeguro(
                        reader,
                        "necessidade_calagem"),

                necessidade_gessagem =
                    LerDoubleSeguro(
                        reader,
                        "necessidade_gessagem"),

                nitrogenio =
                    LerDoubleSeguro(
                        reader,
                        "nitrogenio"),

                fosforo =
                    LerDoubleSeguro(
                        reader,
                        "fosforo"),

                potassio =
                    LerDoubleSeguro(
                        reader,
                        "potassio"),

                enxofre =
                    LerDoubleSeguro(
                        reader,
                        "enxofre"),

                prnt =
                    LerDoubleSeguro(
                        reader,
                        "prnt"),

                saturacao_desejada =
                    LerDoubleSeguro(
                        reader,
                        "saturacao_desejada")
            };
        }

        private static double LerDoubleSeguro(
            NpgsqlDataReader reader,
            string coluna)
        {
            var indice =
                reader.GetOrdinal(coluna);

            if (reader.IsDBNull(indice))
                return 0;

            return Convert.ToDouble(
                reader.GetValue(indice));
        }




        public async Task<(int Correcoes, int Recomendacoes)>
    LimparTabelas(string usuarioId)
        {
            if (string.IsNullOrWhiteSpace(usuarioId))
                throw new ArgumentException("Usuário não identificado.");

            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync();

            await using var transacao =
                await conexao.BeginTransactionAsync();

            try
            {
                const string sqlCorrecao = @"
            DELETE FROM public.""CorrecaoSolo""
            WHERE ""usuario_id"" = @usuario_id;
        ";

                int correcoes;

                await using (var cmd = new NpgsqlCommand(
                    sqlCorrecao, conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("usuario_id", usuarioId);
                    correcoes = await cmd.ExecuteNonQueryAsync();
                }

                const string sqlRecomendacao = @"
                    DELETE FROM public.""RecomendacaoAdubacao""
                    WHERE ""usuario_id"" = @usuario_id;
                ";

                int recomendacoes;

                await using (var cmd = new NpgsqlCommand(
                    sqlRecomendacao, conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("usuario_id", usuarioId);
                    recomendacoes = await cmd.ExecuteNonQueryAsync();
                }

                await transacao.CommitAsync();

                return (correcoes, recomendacoes);
            }
            catch
            {
                await transacao.RollbackAsync();
                throw;
            }
        }
    }
}
