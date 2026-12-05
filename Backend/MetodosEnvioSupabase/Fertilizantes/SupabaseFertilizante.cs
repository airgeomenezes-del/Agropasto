
using Backend.Transferencias;
using Npgsql;

namespace Backend.Services
{
    public class TrazerFertilizantes
    {
        private readonly string _connectionString;

        public TrazerFertilizantes(IConfiguration configuration)
        {
            _connectionString =
                configuration.GetConnectionString("Supabase")
                ?? throw new Exception(
                    "ConnectionString 'Supabase' não encontrada.");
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
        // BUSCAR FERTILIZANTES DO SISTEMA
        // COM PREÇO PERSONALIZADO DO USUÁRIO
        // =========================================================

        public async Task<List<Fertilizante>>
            BuscarFertilizantesSistema(Guid usuarioId)
        {
            var lista = new List<Fertilizante>();

            await using var conn =
                new NpgsqlConnection(_connectionString);

            await conn.OpenAsync();

            var sql = @"
                SELECT
                    f.""id"",
                    f.""produto"",
                    COALESCE(p.""preco_kg"", f.""preco_kg"") AS ""preco_kg"",
                    f.""Nitrogenio"",
                    f.""Fósforo"",
                    f.""Potássio"",
                    f.""Enxofre"",
                    CASE
                        WHEN p.""preco_kg"" IS NOT NULL THEN TRUE
                        ELSE FALSE
                    END AS ""PrecoPersonalizado""
                FROM ""Fertilizantes"" f
                LEFT JOIN ""FertilizantesPrecosUsuario"" p
                    ON p.""fertilizante_id"" = f.""id""
                    AND p.""usuario_id"" = @usuarioId
                ORDER BY f.""produto"";
            ";

            await using var cmd =
                new NpgsqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@usuarioId", usuarioId);

            await using var reader =
                await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                lista.Add(new Fertilizante
                {
                    id = reader.GetInt32(
                        reader.GetOrdinal("id")),

                    produto = reader.GetString(
                        reader.GetOrdinal("produto")),

                    preco_kg = reader.GetDouble(
                        reader.GetOrdinal("preco_kg")),

                    Nitrogenio = reader.GetDouble(
                        reader.GetOrdinal("Nitrogenio")),

                    Fósforo = reader.GetDouble(
                        reader.GetOrdinal("Fósforo")),

                    Potássio = reader.GetDouble(
                        reader.GetOrdinal("Potássio")),

                    Exofre = reader.GetDouble(
                        reader.GetOrdinal("Enxofre")),

                    DoUsuario = false,

                    PrecoPersonalizado = reader.GetBoolean(
                        reader.GetOrdinal("PrecoPersonalizado"))
                });
            }

            return lista;
        }

        // =========================================================
        // BUSCAR FERTILIZANTES CADASTRADOS PELO USUÁRIO
        // =========================================================

        public async Task<List<Fertilizante>>
            BuscarFertilizantesUsuario(Guid usuarioId)
        {
            var lista = new List<Fertilizante>();

            await using var conn =
                new NpgsqlConnection(_connectionString);

            await conn.OpenAsync();

            var sql = @"
                SELECT
                    ""id"",
                    ""produto"",
                    ""preco_kg"",
                    ""Nitrogenio"",
                    ""Fósforo"",
                    ""Potássio"",
                    ""Enxofre""
                FROM ""FertilizantesUsuario""
                WHERE ""usuario_id"" = @usuarioId
                ORDER BY ""produto"";
            ";

            await using var cmd =
                new NpgsqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@usuarioId", usuarioId);

            await using var reader =
                await cmd.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                lista.Add(new Fertilizante
                {
                    id = reader.GetInt32(
                        reader.GetOrdinal("id")),

                    produto = reader.GetString(
                        reader.GetOrdinal("produto")),

                    preco_kg = reader.GetDouble(
                        reader.GetOrdinal("preco_kg")),

                    Nitrogenio = reader.GetDouble(
                        reader.GetOrdinal("Nitrogenio")),

                    Fósforo = reader.GetDouble(
                        reader.GetOrdinal("Fósforo")),

                    Potássio = reader.GetDouble(
                        reader.GetOrdinal("Potássio")),

                    Exofre = reader.GetDouble(
                        reader.GetOrdinal("Enxofre")),

                    DoUsuario = true,

                    PrecoPersonalizado = false
                });
            }

            return lista;
        }

        // =========================================================
        // BUSCAR SISTEMA + USUÁRIO
        // =========================================================

        public async Task<List<Fertilizante>>
            BuscarFertilizantes(Guid usuarioId)
        {
            var sistema =
                await BuscarFertilizantesSistema(usuarioId);

            var usuario =
                await BuscarFertilizantesUsuario(usuarioId);

            sistema.AddRange(usuario);

            return sistema
                .OrderBy(x => x.produto)
                .ToList();
        }

        // =========================================================
        // INSERIR FERTILIZANTE DO USUÁRIO
        // =========================================================

        public async Task<int> InserirFertilizante(
            Guid usuarioId,
            NovoFertilizante fertilizante)
        {
            await using var conn =
                new NpgsqlConnection(_connectionString);

            await conn.OpenAsync();

            var sql = @"
                INSERT INTO ""FertilizantesUsuario""
                (
                    ""usuario_id"",
                    ""produto"",
                    ""preco_kg"",
                    ""Nitrogenio"",
                    ""Fósforo"",
                    ""Potássio"",
                    ""Enxofre""
                )
                VALUES
                (
                    @usuarioId,
                    @produto,
                    @preco,
                    @nitrogenio,
                    @fosforo,
                    @potassio,
                    @enxofre
                )
                RETURNING ""id"";
            ";

            await using var cmd =
                new NpgsqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@usuarioId", usuarioId);

            cmd.Parameters.AddWithValue(
                "@produto", fertilizante.produto.Trim());

            cmd.Parameters.AddWithValue(
                "@preco", fertilizante.preco_kg);

            cmd.Parameters.AddWithValue(
                "@nitrogenio", fertilizante.Nitrogenio);

            cmd.Parameters.AddWithValue(
                "@fosforo", fertilizante.Fósforo);

            cmd.Parameters.AddWithValue(
                "@potassio", fertilizante.Potássio);

            cmd.Parameters.AddWithValue(
                "@enxofre", fertilizante.Exofre);

            var resultado = await cmd.ExecuteScalarAsync();

            return Convert.ToInt32(resultado);
        }

        // =========================================================
        // ATUALIZAR FERTILIZANTE DO USUÁRIO
        // =========================================================

        public async Task<bool> AtualizarFertilizanteUsuario(
            Guid usuarioId,
            int fertilizanteId,
            NovoFertilizante fertilizante)
        {
            await using var conn =
                new NpgsqlConnection(_connectionString);

            await conn.OpenAsync();

            var sql = @"
                UPDATE ""FertilizantesUsuario""
                SET
                    ""produto"" = @produto,
                    ""preco_kg"" = @preco,
                    ""Nitrogenio"" = @nitrogenio,
                    ""Fósforo"" = @fosforo,
                    ""Potássio"" = @potassio,
                    ""Enxofre"" = @enxofre
                WHERE
                    ""id"" = @id
                    AND ""usuario_id"" = @usuarioId;
            ";

            await using var cmd =
                new NpgsqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@id", fertilizanteId);

            cmd.Parameters.AddWithValue(
                "@usuarioId", usuarioId);

            cmd.Parameters.AddWithValue(
                "@produto", fertilizante.produto.Trim());

            cmd.Parameters.AddWithValue(
                "@preco", fertilizante.preco_kg);

            cmd.Parameters.AddWithValue(
                "@nitrogenio", fertilizante.Nitrogenio);

            cmd.Parameters.AddWithValue(
                "@fosforo", fertilizante.Fósforo);

            cmd.Parameters.AddWithValue(
                "@potassio", fertilizante.Potássio);

            cmd.Parameters.AddWithValue(
                "@enxofre", fertilizante.Exofre);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        // =========================================================
        // EXCLUIR FERTILIZANTE DO USUÁRIO
        // =========================================================

        public async Task<bool> ExcluirFertilizante(
            Guid usuarioId,
            int fertilizanteId)
        {
            await using var conn =
                new NpgsqlConnection(_connectionString);

            await conn.OpenAsync();

            var sql = @"
                DELETE FROM ""FertilizantesUsuario""
                WHERE ""id"" = @id
                  AND ""usuario_id"" = @usuarioId;
            ";

            await using var cmd =
                new NpgsqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@id", fertilizanteId);

            cmd.Parameters.AddWithValue(
                "@usuarioId", usuarioId);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        // =========================================================
        // SALVAR PREÇO PERSONALIZADO
        // =========================================================

        public async Task SalvarPrecoPersonalizado(
            Guid usuarioId,
            int fertilizanteId,
            double precoKg)
        {
            await using var conn =
                new NpgsqlConnection(_connectionString);

            await conn.OpenAsync();

            var sql = @"
                INSERT INTO ""FertilizantesPrecosUsuario""
                (
                    ""usuario_id"",
                    ""fertilizante_id"",
                    ""preco_kg""
                )
                VALUES
                (
                    @usuarioId,
                    @fertilizanteId,
                    @preco
                )
                ON CONFLICT (""usuario_id"", ""fertilizante_id"")
                DO UPDATE SET
                    ""preco_kg"" = EXCLUDED.""preco_kg"";
            ";

            await using var cmd =
                new NpgsqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@usuarioId", usuarioId);

            cmd.Parameters.AddWithValue(
                "@fertilizanteId", fertilizanteId);

            cmd.Parameters.AddWithValue(
                "@preco", precoKg);

            await cmd.ExecuteNonQueryAsync();
        }

        // =========================================================
        // RESTAURAR PREÇO ORIGINAL DO SISTEMA
        // =========================================================

        public async Task<bool> RestaurarPrecoOriginal(
            Guid usuarioId,
            int fertilizanteId)
        {
            await using var conn =
                new NpgsqlConnection(_connectionString);

            await conn.OpenAsync();

            var sql = @"
                DELETE FROM ""FertilizantesPrecosUsuario""
                WHERE ""usuario_id"" = @usuarioId
                  AND ""fertilizante_id"" = @fertilizanteId;
            ";

            await using var cmd =
                new NpgsqlCommand(sql, conn);

            cmd.Parameters.AddWithValue(
                "@usuarioId", usuarioId);

            cmd.Parameters.AddWithValue(
                "@fertilizanteId", fertilizanteId);

            return await cmd.ExecuteNonQueryAsync() > 0;
        }

        // =========================================================
        // VERIFICAR SE FERTILIZANTE PERTENCE AO SISTEMA
        // =========================================================

        public async Task<bool> ExisteFertilizanteSistema(int id)
        {
            await using var conn =
                new NpgsqlConnection(_connectionString);

            await conn.OpenAsync();

            var sql = @"
                SELECT EXISTS (
                    SELECT 1
                    FROM ""Fertilizantes""
                    WHERE ""id"" = @id
                );
            ";

            await using var cmd =
                new NpgsqlCommand(sql, conn);

            cmd.Parameters.AddWithValue("@id", id);

            return (bool)(await cmd.ExecuteScalarAsync() ?? false);
        }
    }
}
