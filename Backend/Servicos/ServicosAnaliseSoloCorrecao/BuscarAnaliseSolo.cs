using Agropasto.Caches;
using Backend.Services;
using Backend.Transferencias;
using System.Security.Claims;


namespace Backend.Controllers
{
    public class BuscarAnaliseSolo
    {
        private readonly SupabaseService _supabase;

        public BuscarAnaliseSolo(SupabaseService supabase)
        {
            _supabase = supabase;
        }

        public async Task<List<AnaliseQuimica>> BuscarAsync(ClaimsPrincipal user)
        {
            var usuarioId =
                user.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrWhiteSpace(usuarioId))
            {
                throw new UnauthorizedAccessException(
                    "Usuário não autenticado.");
            }

            return await _supabase.BuscarAnalises(usuarioId);
        }
    }
}