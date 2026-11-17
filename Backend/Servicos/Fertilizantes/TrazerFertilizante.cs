using Backend.CalcInterpAnal;
using Npgsql;

namespace Backend.Services
{
    public class TrazerSupabaseFertilizantes
    {
        private readonly string _connectionString;
        private readonly InterpretadorSolo _interpretador;

        public TrazerSupabaseFertilizantes(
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
        // BUSCAR FERTILIZANTES
        // =========================================================

        public async Task<List<Fertilizante>> BuscarFertilizantes()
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
                    id = Convert.ToInt32(
                        reader["id"]),

                    produto = reader["produto"]?.ToString() ?? "",

                    preco_kg = Convert.ToDouble(
                        reader["preco_kg"]),

                    Nitrogenio = Convert.ToDouble(
                        reader["Nitrogenio"]),

                    Fósforo = Convert.ToDouble(
                        reader["Fósforo"]),

                    Potássio = Convert.ToDouble(
                        reader["Potássio"]),

                    Exofre = Convert.ToDouble(
                        reader["Enxofre"])
                });
            }

            return lista;
        }
    }
}