using Agropasto.Caches;
using Npgsql;

namespace Backend.Transferencias
{
    public class ForrageirasSupabase
    {
        private readonly string _connectionString;

        public ForrageirasSupabase(IConfiguration configuration)
        {
            _connectionString =
                configuration.GetConnectionString("Supabase")
                ?? throw new Exception(
                    "Conexão com Supabase não encontrada.");
        }


        // ============================================================
        // BUSCAR TODAS AS FORRAGEIRAS
        // ============================================================

        public async Task<List<Forrageira>> BuscarForrageiras()
        {
            var lista = new List<Forrageira>();

            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync();

            const string sql = @"
                SELECT
                    id,
                    grupo,
                    forrageira,
                    exigencia
                FROM ""Forrageiras""
                ORDER BY grupo, forrageira;
            ";

            await using var cmd =
                new NpgsqlCommand(sql, conexao);

            await using var reader =
                await cmd.ExecuteReaderAsync();

            int idOrdinal =
                reader.GetOrdinal("id");

            int grupoOrdinal =
                reader.GetOrdinal("grupo");

            int forrageiraOrdinal =
                reader.GetOrdinal("forrageira");

            int exigenciaOrdinal =
                reader.GetOrdinal("exigencia");

            while (await reader.ReadAsync())
            {
                lista.Add(new Forrageira
                {
                    id = reader.GetInt32(idOrdinal),

                    grupo = reader.IsDBNull(grupoOrdinal)
                        ? ""
                        : reader.GetString(grupoOrdinal),

                    forrageira = reader.IsDBNull(forrageiraOrdinal)
                        ? ""
                        : reader.GetString(forrageiraOrdinal),

                    exigencia = reader.IsDBNull(exigenciaOrdinal)
                        ? ""
                        : reader.GetString(exigenciaOrdinal)
                });
            }

            return lista;
        }


        // ============================================================
        // BUSCAR UMA FORRAGEIRA PELO ID
        // ============================================================

        public async Task<Forrageira?> BuscarForrageira(int id)
        {
            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync();

            const string sql = @"
                SELECT
                    id,
                    grupo,
                    forrageira,
                    exigencia
                FROM ""Forrageiras""
                WHERE id = @id
                LIMIT 1;
            ";

            await using var cmd =
                new NpgsqlCommand(sql, conexao);

            cmd.Parameters.AddWithValue("@id", id);

            await using var reader =
                await cmd.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
                return null;

            int idOrdinal =
                reader.GetOrdinal("id");

            int grupoOrdinal =
                reader.GetOrdinal("grupo");

            int forrageiraOrdinal =
                reader.GetOrdinal("forrageira");

            int exigenciaOrdinal =
                reader.GetOrdinal("exigencia");

            return new Forrageira
            {
                id = reader.GetInt32(idOrdinal),

                grupo = reader.IsDBNull(grupoOrdinal)
                    ? ""
                    : reader.GetString(grupoOrdinal),

                forrageira = reader.IsDBNull(forrageiraOrdinal)
                    ? ""
                    : reader.GetString(forrageiraOrdinal),

                exigencia = reader.IsDBNull(exigenciaOrdinal)
                    ? ""
                    : reader.GetString(exigenciaOrdinal)
            };
        }


        // ============================================================
        // BUSCAR A INTERPRETAÇÃO DA ANÁLISE
        // ============================================================

        public async Task<Interpretacao?> BuscarInterpretacao(
        int analiseId,
        string usuarioId)
        {
            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync();

            const string sql = @"
        SELECT
            ""id"",
            ""analise_id"",
            ""usuario_id"",
            ""cliente"",
            ""Textura"",
            ""K"",
            ""K_Interpretacao"",
            ""CTCTpH7"",
            ""CTCTpH7_Interpretacao"",
            ""Ca+Mg"",
            ""CaMg_Interpretacao"",
            ""v%"",
            ""V_Interpretacao"",
            ""m% 0-20cm"",
            ""m%_Interpretacao"",
            ""MO (0-20cm)"",
            ""MO_Interpretacao"",
            ""PH"",
            ""PH_Interpretacao"",
            ""P_irrigado"",
            ""P_Irrigado_Interpretacao"",
            ""P_Sequeiro"",
            ""P_Sequeiro_Interpretacao"",
            ""MetodoP"",
            ""S"",
            ""S_Interpretacao"",
            ""B"",
            ""B_Interpretacao"",
            ""Cu"",
            ""Cu_Interpretacao"",
            ""Mn"",
            ""Mn_Interpretacao"",
            ""Zn"",
            ""Zn_Interpretacao""
        FROM ""Interpretacao""
        WHERE ""analise_id"" = @analise_id
          AND ""usuario_id"" = @usuario_id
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

            int id =
                reader.GetOrdinal("id");

            int analiseIdCol =
                reader.GetOrdinal("analise_id");

            int usuarioIdCol =
                reader.GetOrdinal("usuario_id");

            int cliente =
                reader.GetOrdinal("cliente");

            int textura =
                reader.GetOrdinal("Textura");

            int k =
                reader.GetOrdinal("K");

            int kInterpretacao =
                reader.GetOrdinal("K_Interpretacao");

            int ctc =
                reader.GetOrdinal("CTCTpH7");

            int ctcInterpretacao =
                reader.GetOrdinal("CTCTpH7_Interpretacao");

            int caMg =
                reader.GetOrdinal("Ca+Mg");

            int caMgInterpretacao =
                reader.GetOrdinal("CaMg_Interpretacao");

            int v =
                reader.GetOrdinal("v%");

            int vInterpretacao =
                reader.GetOrdinal("V_Interpretacao");

            int m =
                reader.GetOrdinal("m% 0-20cm");

            int mInterpretacao =
                reader.GetOrdinal("m%_Interpretacao");

            int mo =
                reader.GetOrdinal("MO (0-20cm)");

            int moInterpretacao =
                reader.GetOrdinal("MO_Interpretacao");

            int ph =
                reader.GetOrdinal("PH");

            int phInterpretacao =
                reader.GetOrdinal("PH_Interpretacao");

            int pIrrigado =
                reader.GetOrdinal("P_irrigado");

            int pIrrigadoInterpretacao =
                reader.GetOrdinal("P_Irrigado_Interpretacao");

            int pSequeiro =
                reader.GetOrdinal("P_Sequeiro");

            int pSequeiroInterpretacao =
                reader.GetOrdinal("P_Sequeiro_Interpretacao");

            int metodoP =
                reader.GetOrdinal("MetodoP");

            int s =
                reader.GetOrdinal("S");

            int sInterpretacao =
                reader.GetOrdinal("S_Interpretacao");

            int b =
                reader.GetOrdinal("B");

            int bInterpretacao =
                reader.GetOrdinal("B_Interpretacao");

            int cu =
                reader.GetOrdinal("Cu");

            int cuInterpretacao =
                reader.GetOrdinal("Cu_Interpretacao");

            int mn =
                reader.GetOrdinal("Mn");

            int mnInterpretacao =
                reader.GetOrdinal("Mn_Interpretacao");

            int zn =
                reader.GetOrdinal("Zn");

            int znInterpretacao =
                reader.GetOrdinal("Zn_Interpretacao");

            return new Interpretacao
            {
                Id = reader.GetInt64(id),

                AnaliseId = reader.IsDBNull(analiseIdCol)
                    ? null
                    : reader.GetInt32(analiseIdCol),

                UsuarioId = reader.IsDBNull(usuarioIdCol)
                    ? null
                    : reader.GetString(usuarioIdCol),

                Cliente = reader.IsDBNull(cliente)
                    ? null
                    : reader.GetString(cliente),

                Textura = reader.IsDBNull(textura)
                    ? null
                    : reader.GetString(textura),

                K = reader.GetDouble(k),

                K_Interpretacao =
                    reader.IsDBNull(kInterpretacao)
                        ? null
                        : reader.GetString(kInterpretacao),

                CTCTpH7 =
                    reader.GetDouble(ctc),

                CTCTpH7_Interpretacao =
                    reader.IsDBNull(ctcInterpretacao)
                        ? null
                        : reader.GetString(ctcInterpretacao),

                CaMg =
                    reader.GetDouble(caMg),

                CaMg_Interpretacao =
                    reader.IsDBNull(caMgInterpretacao)
                        ? null
                        : reader.GetString(caMgInterpretacao),

                V =
                    reader.GetDouble(v),

                V_Interpretacao =
                    reader.IsDBNull(vInterpretacao)
                        ? null
                        : reader.GetString(vInterpretacao),

                M =
                    reader.GetDouble(m),

                M_Interpretacao =
                    reader.IsDBNull(mInterpretacao)
                        ? null
                        : reader.GetString(mInterpretacao),

                MO =
                    reader.GetDouble(mo),

                MO_Interpretacao =
                    reader.IsDBNull(moInterpretacao)
                        ? null
                        : reader.GetString(moInterpretacao),

                PH =
                    reader.GetDouble(ph),

                PH_Interpretacao =
                    reader.IsDBNull(phInterpretacao)
                        ? null
                        : reader.GetString(phInterpretacao),

                P_Irrigado =
                    reader.GetDouble(pIrrigado),

                P_Irrigado_Interpretacao =
                    reader.IsDBNull(pIrrigadoInterpretacao)
                        ? null
                        : reader.GetString(pIrrigadoInterpretacao),

                P_Sequeiro =
                    reader.GetDouble(pSequeiro),

                P_Sequeiro_Interpretacao =
                    reader.IsDBNull(pSequeiroInterpretacao)
                        ? null
                        : reader.GetString(pSequeiroInterpretacao),

                MetodoP =
                    reader.IsDBNull(metodoP)
                        ? null
                        : reader.GetString(metodoP),

                S =
                    reader.GetDouble(s),

                S_Interpretacao =
                    reader.IsDBNull(sInterpretacao)
                        ? null
                        : reader.GetString(sInterpretacao),

                B =
                    reader.GetDouble(b),

                B_Interpretacao =
                    reader.IsDBNull(bInterpretacao)
                        ? null
                        : reader.GetString(bInterpretacao),

                Cu =
                    reader.GetDouble(cu),

                Cu_Interpretacao =
                    reader.IsDBNull(cuInterpretacao)
                        ? null
                        : reader.GetString(cuInterpretacao),

                Mn =
                    reader.GetDouble(mn),

                Mn_Interpretacao =
                    reader.IsDBNull(mnInterpretacao)
                        ? null
                        : reader.GetString(mnInterpretacao),

                Zn =
                    reader.GetDouble(zn),

                Zn_Interpretacao =
                    reader.IsDBNull(znInterpretacao)
                        ? null
                        : reader.GetString(znInterpretacao)
            };
        }


        // ============================================================
        // SALVAR CORREÇÃO DO SOLO
        // ============================================================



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
            necessidade_gessagem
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
            @necessidade_gessagem
        );
    ";

            await using var cmd =
                new NpgsqlCommand(sql, conexao);


            // ============================================================
            // PARÂMETROS
            // ============================================================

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


            // ============================================================
            // EXECUTA O INSERT
            // ============================================================

            await cmd.ExecuteNonQueryAsync();


            // ============================================================
            // RETORNA O PRÓPRIO OBJETO
            // ============================================================

            return correcao;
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
            necessidade_gessagem
        FROM ""CorrecaoSolo""
        WHERE
            analise_id = @analise_id
            AND usuario_id = @usuario_id
        ORDER BY analise_id DESC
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

            return new CorrecaoSolo
            {
                usuario_id =
                    reader.IsDBNull(
                        reader.GetOrdinal("usuario_id"))
                        ? ""
                        : reader.GetString(
                            reader.GetOrdinal("usuario_id")),

                analise_id =
                    reader.GetInt32(
                        reader.GetOrdinal("analise_id")),

                cliente =
                    reader.IsDBNull(
                        reader.GetOrdinal("cliente"))
                        ? ""
                        : reader.GetString(
                            reader.GetOrdinal("cliente")),

                grupo =
                    reader.IsDBNull(
                        reader.GetOrdinal("grupo"))
                        ? ""
                        : reader.GetString(
                            reader.GetOrdinal("grupo")),

                forrageira =
                    reader.IsDBNull(
                        reader.GetOrdinal("forrageira"))
                        ? ""
                        : reader.GetString(
                            reader.GetOrdinal("forrageira")),

                exigencia =
                    reader.IsDBNull(
                        reader.GetOrdinal("exigencia"))
                        ? ""
                        : reader.GetString(
                            reader.GetOrdinal("exigencia")),

                saturacao_desejada =
                    reader.GetDouble(
                        reader.GetOrdinal("saturacao_desejada")),

                prnt =
                    reader.GetDouble(
                        reader.GetOrdinal("prnt")),

                superficie_calagem =
                    reader.GetDouble(
                        reader.GetOrdinal("superficie_calagem")),

                incorporacao_calagem =
                    reader.GetDouble(
                        reader.GetOrdinal("incorporacao_calagem")),

                superficie_gessagem =
                    reader.GetDouble(
                        reader.GetOrdinal("superficie_gessagem")),

                incorporacao_gessagem =
                    reader.GetDouble(
                        reader.GetOrdinal("incorporacao_gessagem")),

                necessidade_calagem =
                    reader.GetDouble(
                        reader.GetOrdinal("necessidade_calagem")),

                necessidade_gessagem =
                    reader.GetDouble(
                        reader.GetOrdinal("necessidade_gessagem"))
            };
        }
    }
}