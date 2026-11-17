
using Backend.Transferencias;
using Npgsql;

namespace Backend.Services
{
    public class TrazerFertilizantes
    {
        private readonly string _connectionString;


        public TrazerFertilizantes(
            IConfiguration configuration)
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
        // =========================================================

        public async Task<List<Fertilizante>>
            BuscarFertilizantesSistema()
        {
            var lista =
                new List<Fertilizante>();


            await using var conn =
                new NpgsqlConnection(
                    _connectionString);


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
                FROM ""Fertilizantes""
                ORDER BY ""produto"";
            ";


            await using var cmd =
                new NpgsqlCommand(sql, conn);


            await using var reader =
                await cmd.ExecuteReaderAsync();


            while (await reader.ReadAsync())
            {
                lista.Add(new Fertilizante
                {
                    id =
                        reader.GetInt32(
                            reader.GetOrdinal("id")),

                    produto =
                        reader.GetString(
                            reader.GetOrdinal("produto")),

                    preco_kg =
                        reader.GetDouble(
                            reader.GetOrdinal("preco_kg")),

                    Nitrogenio =
                        reader.GetDouble(
                            reader.GetOrdinal("Nitrogenio")),

                    Fósforo =
                        reader.GetDouble(
                            reader.GetOrdinal("Fósforo")),

                    Potássio =
                        reader.GetDouble(
                            reader.GetOrdinal("Potássio")),

                    Exofre =
                        reader.GetDouble(
                            reader.GetOrdinal("Enxofre")),

                    DoUsuario = false
                });
            }


            return lista;
        }


        // =========================================================
        // BUSCAR FERTILIZANTES DO USUÁRIO
        // =========================================================

        public async Task<List<Fertilizante>>
            BuscarFertilizantesUsuario(
                Guid usuarioId)
        {
            var lista =
                new List<Fertilizante>();


            await using var conn =
                new NpgsqlConnection(
                    _connectionString);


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


            cmd.Parameters.AddWithValue(
                "@usuarioId",
                usuarioId);


            await using var reader =
                await cmd.ExecuteReaderAsync();


            while (await reader.ReadAsync())
            {
                lista.Add(new Fertilizante
                {
                    id =
                        reader.GetInt32(
                            reader.GetOrdinal("id")),

                    produto =
                        reader.GetString(
                            reader.GetOrdinal("produto")),

                    preco_kg =
                        reader.GetDouble(
                            reader.GetOrdinal("preco_kg")),

                    Nitrogenio =
                        reader.GetDouble(
                            reader.GetOrdinal("Nitrogenio")),

                    Fósforo =
                        reader.GetDouble(
                            reader.GetOrdinal("Fósforo")),

                    Potássio =
                        reader.GetDouble(
                            reader.GetOrdinal("Potássio")),

                    Exofre =
                        reader.GetDouble(
                            reader.GetOrdinal("Enxofre")),

                    DoUsuario = true
                });
            }


            return lista;
        }


        // =========================================================
        // BUSCAR SISTEMA + USUÁRIO
        // =========================================================

        public async Task<List<Fertilizante>>
            BuscarFertilizantes(
                Guid usuarioId)
        {
            var sistema =
                await BuscarFertilizantesSistema();


            var usuario =
                await BuscarFertilizantesUsuario(
                    usuarioId);


            sistema.AddRange(usuario);


            return sistema
                .OrderBy(x => x.produto)
                .ToList();
        }


        // =========================================================
        // INSERIR FERTILIZANTE DO USUÁRIO
        // =========================================================

        public async Task<int>
            InserirFertilizante(
                Guid usuarioId,
                NovoFertilizante fertilizante)
        {
            await using var conn =
                new NpgsqlConnection(
                    _connectionString);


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
                "@usuarioId",
                usuarioId);


            cmd.Parameters.AddWithValue(
                "@produto",
                fertilizante.produto.Trim());


            cmd.Parameters.AddWithValue(
                "@preco",
                fertilizante.preco_kg);


            cmd.Parameters.AddWithValue(
                "@nitrogenio",
                fertilizante.Nitrogenio);


            cmd.Parameters.AddWithValue(
                "@fosforo",
                fertilizante.Fósforo);


            cmd.Parameters.AddWithValue(
                "@potassio",
                fertilizante.Potássio);


            cmd.Parameters.AddWithValue(
                "@enxofre",
                fertilizante.Exofre);


            var resultado =
                await cmd.ExecuteScalarAsync();


            return Convert.ToInt32(resultado);
        }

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
                "@id",
                fertilizanteId);

            cmd.Parameters.AddWithValue(
                "@usuarioId",
                usuarioId);

            var linhasAfetadas =
                await cmd.ExecuteNonQueryAsync();

            return linhasAfetadas > 0;
        }
    }

}