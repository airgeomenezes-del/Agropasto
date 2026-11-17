
using Agropasto.Caches;
using Backend.CalcInterpAnal;
using Backend.Transferencias;
using Npgsql;
using System;
using System.Runtime.Intrinsics.X86;
using static System.Net.Mime.MediaTypeNames;

namespace Backend.Services
{
    public class SupabaseService
    {
        private readonly string _connectionString;
        private readonly InterpretadorSolo _interpretador;

        public SupabaseService(
            IConfiguration configuration,
            InterpretadorSolo interpretador)
        {
            _connectionString =
                configuration.GetConnectionString("Supabase")
                ?? throw new Exception(
                    "ConnectionString 'Supabase' não encontrada.");

            _interpretador = interpretador;
        }


        // =========================================================
        // TESTAR CONEXÃO
        // =========================================================

        public async Task<bool> TestarConexao()
        {
            try
            {
                await using var conexao =
                    new NpgsqlConnection(_connectionString);

                await conexao.OpenAsync();

                return true;
            }
            catch
            {
                return false;
            }
        }


        // =========================================================
        // SALVAR ANÁLISE
        // =========================================================


        public async Task<int> SalvarAnalise(AnaliseQuimica analise)
        {

            // =========================================================
            // LIMITAR A QUANTIDADE DE ANÁLISE DE SOLO
            // =========================================================
            const int LIMITE_ANALISES = 250;

            if (string.IsNullOrWhiteSpace(analise.usuario_id))
            {
                throw new Exception("Usuário não identificado.");
            }

            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync();

            await using var transacao =
                await conexao.BeginTransactionAsync();

            // =====================================================
            // BLOQUEAR CADASTROS SIMULTÂNEOS DO MESMO USUÁRIO
            // =====================================================

            const string sqlBloqueio = @"
        SELECT pg_advisory_xact_lock(
            hashtextextended(@usuario_id, 0)
        );
    ";

            await using (var cmdBloqueio =
                new NpgsqlCommand(sqlBloqueio, conexao, transacao))
            {
                cmdBloqueio.Parameters.AddWithValue(
                    "@usuario_id", analise.usuario_id);

                await cmdBloqueio.ExecuteScalarAsync();
            }

            // =====================================================
            // VERIFICAR QUANTIDADE DE ANÁLISES
            // =====================================================

            const string sqlContagem = @"
        SELECT COUNT(*)
        FROM ""AnaliseSolo""
        WHERE ""usuario_id"" = @usuario_id;
    ";

            int quantidade;

            await using (var cmdContagem =
                new NpgsqlCommand(sqlContagem, conexao, transacao))
            {
                cmdContagem.Parameters.AddWithValue(
                    "@usuario_id", analise.usuario_id);

                quantidade = Convert.ToInt32(
                    await cmdContagem.ExecuteScalarAsync());
            }

            if (quantidade >= LIMITE_ANALISES)
            {
                throw new LimiteAnalisesException(
                    "Você atingiu o limite de 250 análises de solo. " +
                    "Exclua uma análise existente para cadastrar outra.");
            }

            // =====================================================
            // INSERIR NOVA ANÁLISE
            // =====================================================

            const string sql = @"
        INSERT INTO ""AnaliseSolo""
        (
            ""usuario_id"",
            ""cliente"",
            ""Propriedade"",
            ""area"",
            ""pHAgua"",
            ""pHCaCl2"",
            ""MO"",
            ""PMehlich"",
            ""PResina"",
            ""K"",
            ""S"",
            ""Ca"",
            ""Mg"",
            ""Na"",
            ""Al"",
            ""HAl"",
            ""SSO4"",
            ""B"",
            ""Cu"",
            ""Fe"",
            ""Mn"",
            ""Zn"",
            ""Areia"",
            ""Silte"",
            ""Argila""
        )
        VALUES
        (
            @usuario_id,
            @cliente,
            @propriedade,
            @area,
            @pHAgua,
            @pHCaCl2,
            @MO,
            @PMehlich,
            @PResina,
            @K,
            @S,
            @Ca,
            @Mg,
            @Na,
            @Al,
            @HAl,
            @SSO4,
            @B,
            @Cu,
            @Fe,
            @Mn,
            @Zn,
            @Areia,
            @Silte,
            @Argila
        )
        RETURNING ""id"";
    ";

            await using var cmd =
                new NpgsqlCommand(sql, conexao, transacao);

            cmd.Parameters.AddWithValue("@usuario_id", analise.usuario_id);
            cmd.Parameters.AddWithValue("@cliente", (object?)analise.cliente ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@propriedade", (object?)analise.Propriedade ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@area", (object?)analise.area ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@pHAgua", (object?)analise.pHAgua ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@pHCaCl2", (object?)analise.pHCaCl2 ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@MO", (object?)analise.MO ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@PMehlich", (object?)analise.PMehlich ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@PResina", (object?)analise.PResina ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@K", (object?)analise.K ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@S", (object?)analise.S ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Ca", (object?)analise.Ca ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Mg", (object?)analise.Mg ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Na", (object?)analise.Na ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Al", (object?)analise.Al ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@HAl", (object?)analise.HAl ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@SSO4", (object?)analise.SSO4 ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@B", (object?)analise.B ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Cu", (object?)analise.Cu ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Fe", (object?)analise.Fe ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Mn", (object?)analise.Mn ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Zn", (object?)analise.Zn ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Areia", (object?)analise.Areia ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Silte", (object?)analise.Silte ?? DBNull.Value);
            cmd.Parameters.AddWithValue("@Argila", (object?)analise.Argila ?? DBNull.Value);

            var resultado = await cmd.ExecuteScalarAsync();

            if (resultado == null)
            {
                throw new Exception(
                    "A análise foi salva, mas o ID não foi retornado.");
            }

            await transacao.CommitAsync();

            return Convert.ToInt32(resultado);
        }



        // =========================================================
        // BUSCAR ANÁLISES DO USUÁRIO
        // =========================================================

        public async Task<List<AnaliseQuimica>> BuscarAnalises(
            string usuarioId)
        {
            var analises =
                new List<AnaliseQuimica>();

            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync();

            const string sql = @"
                SELECT
                    ""id"",
                    ""usuario_id"",
                    ""cliente"",
                    ""Propriedade"",
                    ""area"",
                    ""pHAgua"",
                    ""pHCaCl2"",
                    ""MO"",
                    ""PMehlich"",
                    ""PResina"",
                    ""K"",
                    ""S"",
                    ""Ca"",
                    ""Mg"",
                    ""Na"",
                    ""Al"",
                    ""HAl"",
                    ""SSO4"",
                    ""B"",
                    ""Cu"",
                    ""Fe"",
                    ""Mn"",
                    ""Zn"",
                    ""Areia"",
                    ""Silte"",
                    ""Argila""
                FROM ""AnaliseSolo""
                WHERE ""usuario_id"" = @usuario_id
                ORDER BY ""id"" DESC;
            ";

            await using var cmd =
                new NpgsqlCommand(sql, conexao);

            cmd.Parameters.AddWithValue(
                "@usuario_id",
                usuarioId);

            await using var reader =
                await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                analises.Add(
                    LerAnalise(reader));
            }

            return analises;
        }


        // =========================================================
        // BUSCAR ANÁLISE POR ID + USUÁRIO
        // =========================================================

        public async Task<AnaliseQuimica?> BuscarAnalise(
            int id,
            string usuarioId)
        {
            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync();

            const string sql = @"
                SELECT
                    ""id"",
                    ""usuario_id"",
                    ""cliente"",
                    ""Propriedade"",
                    ""area"",
                    ""pHAgua"",
                    ""pHCaCl2"",
                    ""MO"",
                    ""PMehlich"",
                    ""PResina"",
                    ""K"",
                    ""S"",
                    ""Ca"",
                    ""Mg"",
                    ""Na"",
                    ""Al"",
                    ""HAl"",
                    ""SSO4"",
                    ""B"",
                    ""Cu"",
                    ""Fe"",
                    ""Mn"",
                    ""Zn"",
                    ""Areia"",
                    ""Silte"",
                    ""Argila""
                FROM ""AnaliseSolo""
                WHERE
                    ""id"" = @id
                    AND ""usuario_id"" = @usuario_id
                LIMIT 1;
            ";

            await using var cmd =
                new NpgsqlCommand(sql, conexao);

            cmd.Parameters.AddWithValue(
                "@id",
                id);

            cmd.Parameters.AddWithValue(
                "@usuario_id",
                usuarioId);

            await using var reader =
                await cmd.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
            {
                return null;
            }

            return LerAnalise(reader);
        }


        // =========================================================
        // EDITAR ANÁLISE  E O CLIENTE DA INTERPRETAÇÃO, SE EXISTIR
        // =========================================================

        public async Task EditarAnalise(
            int id,
            string usuarioId,
            AnaliseQuimica analise)
        {
            await using var conexao =
            new NpgsqlConnection(_connectionString);                      

            await conexao.OpenAsync();

            await using var transacao =
            await conexao.BeginTransactionAsync();

            const string sql = @"
                UPDATE ""AnaliseSolo""
                SET
                    ""cliente"" = @cliente,
                    ""Propriedade"" = @propriedade,
                    ""area"" = @area,
                    ""pHAgua"" = @pHAgua,
                    ""pHCaCl2"" = @pHCaCl2,
                    ""MO"" = @MO,
                    ""PMehlich"" = @PMehlich,
                    ""PResina"" = @PResina,
                    ""K"" = @K,
                    ""S"" = @S,
                    ""Ca"" = @Ca,
                    ""Mg"" = @Mg,
                    ""Na"" = @Na,
                    ""Al"" = @Al,
                    ""HAl"" = @HAl,
                    ""SSO4"" = @SSO4,
                    ""B"" = @B,
                    ""Cu"" = @Cu,
                    ""Fe"" = @Fe,
                    ""Mn"" = @Mn,
                    ""Zn"" = @Zn,
                    ""Areia"" = @Areia,
                    ""Silte"" = @Silte,
                    ""Argila"" = @Argila
                WHERE
                    ""id"" = @id
                    AND ""usuario_id"" = @usuario_id;
            ";


            await using var cmd =
            new NpgsqlCommand(sql, conexao, transacao);

            cmd.Parameters.AddWithValue(
                "@id",
                id);

            cmd.Parameters.AddWithValue(
                "@usuario_id",
                usuarioId);

            cmd.Parameters.AddWithValue(
                "@cliente",
                (object?)analise.cliente ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@propriedade",
                (object?)analise.Propriedade ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@area",
                (object?)analise.area ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@pHAgua",
                (object?)analise.pHAgua ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@pHCaCl2",
                (object?)analise.pHCaCl2 ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@MO",
                (object?)analise.MO ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@PMehlich",
                (object?)analise.PMehlich ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@PResina",
                (object?)analise.PResina ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@K",
                (object?)analise.K ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@S",
                (object?)analise.S ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@Ca",
                (object?)analise.Ca ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@Mg",
                (object?)analise.Mg ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@Na",
                (object?)analise.Na ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@Al",
                (object?)analise.Al ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@HAl",
                (object?)analise.HAl ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@SSO4",
                (object?)analise.SSO4 ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@B",
                (object?)analise.B ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@Cu",
                (object?)analise.Cu ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@Fe",
                (object?)analise.Fe ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@Mn",
                (object?)analise.Mn ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@Zn",
                (object?)analise.Zn ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@Areia",
                (object?)analise.Areia ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@Silte",
                (object?)analise.Silte ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@Argila",
                (object?)analise.Argila ?? DBNull.Value);

            var linhasAfetadas =
            await cmd.ExecuteNonQueryAsync();

            if (linhasAfetadas == 0)
            {
                throw new Exception(
                    "Análise não encontrada ou não pertence ao usuário.");
            }

            // =====================================================
            // ATUALIZAR NOME DO CLIENTE NA INTERPRETAÇÃO
            // =====================================================

                const string sqlInterpretacao = @"
                    UPDATE ""Interpretacao""
                    SET ""cliente"" = @cliente
                    WHERE
                    ""analise_id"" = @id
                    AND ""usuario_id"" = @usuario_id;
                ";

            await using var cmdInterpretacao =
                new NpgsqlCommand(
                    sqlInterpretacao,
                    conexao,
                    transacao);

            cmdInterpretacao.Parameters.AddWithValue(
                "@cliente",
                (object?)analise.cliente ?? DBNull.Value);

            cmdInterpretacao.Parameters.AddWithValue(
                "@id",
                id);

            cmdInterpretacao.Parameters.AddWithValue(
                "@usuario_id",
                usuarioId);

            await cmdInterpretacao.ExecuteNonQueryAsync();

            // =====================================================
            // CONFIRMAR AS DUAS ALTERAÇÕES
            // =====================================================

            await transacao.CommitAsync();
        }


        // =========================================================
        // EXCLUIR ANÁLISE
        // =========================================================


        public async Task ExcluirAnalise(
            int id,
            string usuarioId)
        {
            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync();

            await using var transacao =
                await conexao.BeginTransactionAsync();

            try
            {
                // 1. Excluir a interpretação vinculada à análise
                const string sqlInterpretacao = @"
            DELETE FROM ""Interpretacao""
            WHERE
                ""analise_id"" = @id
                AND ""usuario_id"" = @usuario_id;
                ";

                await using var cmdInterpretacao =
                    new NpgsqlCommand(
                        sqlInterpretacao,
                        conexao,
                        transacao);

                cmdInterpretacao.Parameters.AddWithValue("@id", id);
                cmdInterpretacao.Parameters.AddWithValue("@usuario_id", usuarioId);

                await cmdInterpretacao.ExecuteNonQueryAsync();

                // 2. Excluir a análise
                const string sqlAnalise = @"
            DELETE FROM ""AnaliseSolo""
            WHERE
                ""id"" = @id
                AND ""usuario_id"" = @usuario_id;
                ";

                await using var cmdAnalise =
                    new NpgsqlCommand(
                        sqlAnalise,
                        conexao,
                        transacao);

                cmdAnalise.Parameters.AddWithValue("@id", id);
                cmdAnalise.Parameters.AddWithValue("@usuario_id", usuarioId);

                var linhasAfetadas =
                    await cmdAnalise.ExecuteNonQueryAsync();

                if (linhasAfetadas == 0)
                {
                    throw new Exception(
                        "Análise não encontrada ou não pertence ao usuário.");
                }

                // 3. Confirmar as duas exclusões
                await transacao.CommitAsync();
            }
            catch
            {
                await transacao.RollbackAsync();
                throw;
            }
        }



        // =========================================================
        // INTERPRETAR ANÁLISE
        // =========================================================
        //
        // FLUXO:
        //
        // 1. Procura interpretação já salva.
        // 2. Se existir, retorna.
        // 3. Se não existir, busca a análise.
        // 4. Calcula a interpretação.
        // 5. Salva.
        // 6. Retorna.
        //
        // =========================================================

        public async Task<Interpretacao?> InterpretarAnalise(
            int id,
            string usuarioId)
        {
            // -----------------------------------------------------
            // 1. PROCURAR INTERPRETAÇÃO EXISTENTE
            // -----------------------------------------------------

            var existente =
                await BuscarInterpretacao(
                    id,
                    usuarioId);

            if (existente != null)
            {
                return existente;
            }


            // -----------------------------------------------------
            // 2. BUSCAR A ANÁLISE
            // -----------------------------------------------------

            var analise =
                await BuscarAnalise(
                    id,
                    usuarioId);

            if (analise == null)
            {
                return null;
            }


            // -----------------------------------------------------
            // 3. CALCULAR INTERPRETAÇÃO
            // -----------------------------------------------------

            var resultado =
                _interpretador.Interpretar(
                    analise);


            // -----------------------------------------------------
            // 4. SALVAR INTERPRETAÇÃO
            // -----------------------------------------------------

            await SalvarInterpretacao(
                resultado,
                id,
                usuarioId);


            // -----------------------------------------------------
            // 5. RETORNAR RESULTADO
            // -----------------------------------------------------

            return resultado;
        }


        // =========================================================
        // BUSCAR INTERPRETAÇÃO EXISTENTE
        // =========================================================

        public async Task<Interpretacao?> BuscarInterpretacao(
            int analiseId,
            string usuarioId)
        {
            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync();

            const string sql = @"
                SELECT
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
                WHERE
                    ""analise_id"" = @analise_id
                    AND ""usuario_id"" = @usuario_id
                LIMIT 1;
            ";

            await using var cmd =
                new NpgsqlCommand(
                    sql,
                    conexao);

            cmd.Parameters.AddWithValue(
                "@analise_id",
                analiseId);

            cmd.Parameters.AddWithValue(
                "@usuario_id",
                usuarioId);

            await using var reader =
                await cmd.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
            {
                return null;
            }

            return LerInterpretacao(
                reader);
        }


        // =========================================================
        // SALVAR INTERPRETAÇÃO
        // =========================================================

        public async Task SalvarInterpretacao(
            Interpretacao interpretacao,
            int analiseId,
            string usuarioId)
        {
            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync();

            const string sql = @"
                INSERT INTO ""Interpretacao""
                (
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
                )
                VALUES
                (
                    @analise_id,
                    @usuario_id,
                    @cliente,
                    @Textura,
                    @K,
                    @K_Interpretacao,
                    @CTCTpH7,
                    @CTCTpH7_Interpretacao,
                    @CaMg,
                    @CaMg_Interpretacao,
                    @V,
                    @V_Interpretacao,
                    @M,
                    @M_Interpretacao,
                    @MO,
                    @MO_Interpretacao,
                    @PH,
                    @PH_Interpretacao,
                    @P_Irrigado,
                    @P_Irrigado_Interpretacao,
                    @P_Sequeiro,
                    @P_Sequeiro_Interpretacao,
                    @MetodoP,
                    @S,
                    @S_Interpretacao,
                    @B,
                    @B_Interpretacao,
                    @Cu,
                    @Cu_Interpretacao,
                    @Mn,
                    @Mn_Interpretacao,
                    @Zn,
                    @Zn_Interpretacao
                )
                ON CONFLICT (
                    ""analise_id"",
                    ""usuario_id""
                )
                DO NOTHING;
            ";

            await using var cmd =
                new NpgsqlCommand(
                    sql,
                    conexao);

            cmd.Parameters.AddWithValue(
                "@analise_id",
                analiseId);

            cmd.Parameters.AddWithValue(
                "@usuario_id",
                usuarioId);

            cmd.Parameters.AddWithValue(
                "@cliente",
                (object?)interpretacao.Cliente
                ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@Textura",
                (object?)interpretacao.Textura
                ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@K",
                interpretacao.K);

            cmd.Parameters.AddWithValue(
                "@K_Interpretacao",
                (object?)interpretacao.K_Interpretacao
                ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@CTCTpH7",
                interpretacao.CTCTpH7);

            cmd.Parameters.AddWithValue(
                "@CTCTpH7_Interpretacao",
                (object?)interpretacao.CTCTpH7_Interpretacao
                ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@CaMg",
                interpretacao.CaMg);

            cmd.Parameters.AddWithValue(
                "@CaMg_Interpretacao",
                (object?)interpretacao.CaMg_Interpretacao
                ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@V",
                interpretacao.V);

            cmd.Parameters.AddWithValue(
                "@V_Interpretacao",
                (object?)interpretacao.V_Interpretacao
                ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@M",
                interpretacao.M);

            cmd.Parameters.AddWithValue(
                "@M_Interpretacao",
                (object?)interpretacao.M_Interpretacao
                ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@MO",
                interpretacao.MO);

            cmd.Parameters.AddWithValue(
                "@MO_Interpretacao",
                (object?)interpretacao.MO_Interpretacao
                ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@PH",
                interpretacao.PH);

            cmd.Parameters.AddWithValue(
                "@PH_Interpretacao",
                (object?)interpretacao.PH_Interpretacao
                ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@P_Irrigado",
                interpretacao.P_Irrigado);

            cmd.Parameters.AddWithValue(
                "@P_Irrigado_Interpretacao",
                (object?)interpretacao.P_Irrigado_Interpretacao
                ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@P_Sequeiro",
                interpretacao.P_Sequeiro);

            cmd.Parameters.AddWithValue(
                "@P_Sequeiro_Interpretacao",
                (object?)interpretacao.P_Sequeiro_Interpretacao
                ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@MetodoP",
                (object?)interpretacao.MetodoP
                ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@S",
                interpretacao.S);

            cmd.Parameters.AddWithValue(
                "@S_Interpretacao",
                (object?)interpretacao.S_Interpretacao
                ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@B",
                interpretacao.B);

            cmd.Parameters.AddWithValue(
                "@B_Interpretacao",
                (object?)interpretacao.B_Interpretacao
                ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@Cu",
                interpretacao.Cu);

            cmd.Parameters.AddWithValue(
                "@Cu_Interpretacao",
                (object?)interpretacao.Cu_Interpretacao
                ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@Mn",
                interpretacao.Mn);

            cmd.Parameters.AddWithValue(
                "@Mn_Interpretacao",
                (object?)interpretacao.Mn_Interpretacao
                ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@Zn",
                interpretacao.Zn);

            cmd.Parameters.AddWithValue(
                "@Zn_Interpretacao",
                (object?)interpretacao.Zn_Interpretacao
                ?? DBNull.Value);

            await cmd.ExecuteNonQueryAsync();
        }


        // =========================================================
        // CONVERTER READER -> ANÁLISE
        // =========================================================

        private AnaliseQuimica LerAnalise(
            NpgsqlDataReader reader)
        {
            return new AnaliseQuimica
            {
                id = reader.GetInt32(
                    reader.GetOrdinal("id")),

                usuario_id = LerString(
                    reader,
                    "usuario_id"),

                cliente = LerString(
                    reader,
                    "cliente"),

                Propriedade = LerString(
                    reader,
                    "Propriedade"),

                area = LerDouble(
                    reader,
                    "area"),

                pHAgua = LerDouble(
                    reader,
                    "pHAgua"),

                pHCaCl2 = LerDouble(
                    reader,
                    "pHCaCl2"),

                MO = LerDouble(
                    reader,
                    "MO"),

                PMehlich = LerDouble(
                    reader,
                    "PMehlich"),

                PResina = LerDouble(
                    reader,
                    "PResina"),

                K = LerDouble(
                    reader,
                    "K"),

                S = LerDouble(
                    reader,
                    "S"),

                Ca = LerDouble(
                    reader,
                    "Ca"),

                Mg = LerDouble(
                    reader,
                    "Mg"),

                Na = LerDouble(
                    reader,
                    "Na"),

                Al = LerDouble(
                    reader,
                    "Al"),

                HAl = LerDouble(
                    reader,
                    "HAl"),

                SSO4 = LerDouble(
                    reader,
                    "SSO4"),

                B = LerDouble(
                    reader,
                    "B"),

                Cu = LerDouble(
                    reader,
                    "Cu"),

                Fe = LerDouble(
                    reader,
                    "Fe"),

                Mn = LerDouble(
                    reader,
                    "Mn"),

                Zn = LerDouble(
                    reader,
                    "Zn"),

                Areia = LerDouble(
                    reader,
                    "Areia"),

                Silte = LerDouble(
                    reader,
                    "Silte"),

                Argila = LerDouble(
                    reader,
                    "Argila")
            };
        }


        // =========================================================
        // CONVERTER READER -> INTERPRETAÇÃO
        // =========================================================

        private Interpretacao LerInterpretacao(
            NpgsqlDataReader reader)
        {
            return new Interpretacao
            {
                Cliente = LerString(
                    reader,
                    "cliente"),

                Textura = LerString(
                    reader,
                    "Textura"),

                K = LerDouble(
                    reader,
                    "K"),

                K_Interpretacao = LerString(
                    reader,
                    "K_Interpretacao"),

                CTCTpH7 = LerDouble(
                    reader,
                    "CTCTpH7"),

                CTCTpH7_Interpretacao = LerString(
                    reader,
                    "CTCTpH7_Interpretacao"),

                CaMg = LerDouble(
                    reader,
                    "Ca+Mg"),

                CaMg_Interpretacao = LerString(
                    reader,
                    "CaMg_Interpretacao"),

                V = LerDouble(
                    reader,
                    "v%"),

                V_Interpretacao = LerString(
                    reader,
                    "V_Interpretacao"),

                M = LerDouble(
                    reader,
                    "m% 0-20cm"),

                M_Interpretacao = LerString(
                    reader,
                    "m%_Interpretacao"),

                MO = LerDouble(
                    reader,
                    "MO (0-20cm)"),

                MO_Interpretacao = LerString(
                    reader,
                    "MO_Interpretacao"),

                PH = LerDouble(
                    reader,
                    "PH"),

                PH_Interpretacao = LerString(
                    reader,
                    "PH_Interpretacao"),

                P_Irrigado = LerDouble(
                    reader,
                    "P_irrigado"),

                P_Irrigado_Interpretacao = LerString(
                    reader,
                    "P_Irrigado_Interpretacao"),

                P_Sequeiro = LerDouble(
                    reader,
                    "P_Sequeiro"),

                P_Sequeiro_Interpretacao = LerString(
                    reader,
                    "P_Sequeiro_Interpretacao"),

                MetodoP = LerString(
                    reader,
                    "MetodoP"),

                S = LerDouble(
                    reader,
                    "S"),

                S_Interpretacao = LerString(
                    reader,
                    "S_Interpretacao"),

                B = LerDouble(
                    reader,
                    "B"),

                B_Interpretacao = LerString(
                    reader,
                    "B_Interpretacao"),

                Cu = LerDouble(
                    reader,
                    "Cu"),

                Cu_Interpretacao = LerString(
                    reader,
                    "Cu_Interpretacao"),

                Mn = LerDouble(
                    reader,
                    "Mn"),

                Mn_Interpretacao = LerString(
                    reader,
                    "Mn_Interpretacao"),

                Zn = LerDouble(
                    reader,
                    "Zn"),

                Zn_Interpretacao = LerString(
                    reader,
                    "Zn_Interpretacao")
            };
        }


        // =========================================================
        // LER STRING
        // =========================================================

        private string? LerString(
            NpgsqlDataReader reader,
            string coluna)
        {
            var indice =
                reader.GetOrdinal(coluna);

            if (reader.IsDBNull(indice))
            {
                return null;
            }

            return reader.GetString(indice);
        }


        // =========================================================
        // LER DOUBLE
        // =========================================================

        private double LerDouble(
            NpgsqlDataReader reader,
            string coluna)
        {
            var indice =
                reader.GetOrdinal(coluna);

            if (reader.IsDBNull(indice))
            {
                return 0;
            }

            return Convert.ToDouble(
                reader.GetValue(indice));
        }




        public async Task SalvarRecomendacaoAdubacao(
        RecomendacaoAdubacaoResultado resultado, AnaliseQuimica analise, CorrecaoSolo correcao,
        string usuarioId)
        {
            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync();

            const string sql = @"
        INSERT INTO ""RecomendacaoAdubacao""
        (
            ""analise_id"",
            ""usuario_id"",
            ""forrageira_id"",
            ""cliente"",
            ""grupo"",
            ""forrageira"",
            ""exigencia"",
            ""sistema"",
            ""area"",
            ""necessidade_calagem"",
            ""necessidade_gessagem"",
            ""nitrogenio"",
            ""fosforo"",
            ""potassio"",
            ""enxofre"",
            ""prnt""
        )
        VALUES
        (
            @analise_id,
            @usuario_id,
            @forrageira_id,
            @cliente,
            @grupo,
            @forrageira,
            @exigencia,
            @sistema,
            @area,
            @necessidade_calagem,
            @necessidade_gessagem,
            @nitrogenio,
            @fosforo,
            @potassio,
            @enxofre,
            @prnt
        );
    ";

            await using var cmd =
                new NpgsqlCommand(sql, conexao);

            cmd.Parameters.AddWithValue(
                "@analise_id",
                resultado.AnaliseId);

            cmd.Parameters.AddWithValue(
                "@usuario_id",
                usuarioId);

            cmd.Parameters.AddWithValue(
                "@forrageira_id",
                resultado.ForrageiraId);

            cmd.Parameters.AddWithValue(
                "@cliente",
                (object?)resultado.Cliente ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@grupo",
                (object?)resultado.Grupo ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@forrageira",
                (object?)resultado.Forrageira ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@exigencia",
                (object?)resultado.Exigencia ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@sistema",
                (object?)resultado.Sistema ?? DBNull.Value);

            cmd.Parameters.AddWithValue(
                "@area",
                analise.area);

            cmd.Parameters.AddWithValue(
                "@necessidade_calagem",
                correcao.necessidade_calagem_total);

            cmd.Parameters.AddWithValue(
                "@necessidade_gessagem",
                correcao.necessidade_gessagem_total);

            cmd.Parameters.AddWithValue(
                "@nitrogenio",
                resultado.Nitrogenio);

            cmd.Parameters.AddWithValue(
                "@fosforo",
                resultado.Fosforo);

            cmd.Parameters.AddWithValue(
                "@potassio",
                resultado.Potassio);

            cmd.Parameters.AddWithValue(
                "@enxofre",
                resultado.Enxofre);
            cmd.Parameters.AddWithValue(
                "@prnt",
                resultado.Prnt);

            await cmd.ExecuteNonQueryAsync();
        }



    public async Task ExcluirRecomendacaoAdubacao(
    int analiseId,
    string usuarioId)
        {
            await using var conexao =
                new NpgsqlConnection(_connectionString);

            await conexao.OpenAsync();

            const string sql = @"
        DELETE FROM ""RecomendacaoAdubacao""
        WHERE
            ""analise_id"" = @analise_id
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

        internal async Task<Interpretacao> InterpretarAnalise(AnaliseQuimica analise)
        {
            throw new NotImplementedException();
        }



        public class LimiteAnalisesException : Exception
        {
            public LimiteAnalisesException(string mensagem)
                : base(mensagem)
            {
            }
        }
    }
}
