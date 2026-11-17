
using System.Text.Json;
using Agropasto.Models;
using Microsoft.JSInterop;

namespace Agropasto.Services
{
    public class AuthStorage
    {
        private readonly IJSRuntime _js;

        private const string ChaveSessao = "agropasto_sessao";

        public AuthStorage(IJSRuntime js)
        {
            _js = js;
        }

        public async Task Salvar(SupabaseSessao sessao)
        {
            if (sessao == null)
                throw new ArgumentNullException(nameof(sessao));

            var json = JsonSerializer.Serialize(sessao);

            await _js.InvokeVoidAsync(
                "localStorage.setItem",
                ChaveSessao,
                json);
        }

        public async Task<SupabaseSessao?> Recuperar()
        {
            var json = await _js.InvokeAsync<string?>(
                "localStorage.getItem",
                ChaveSessao);

            if (string.IsNullOrWhiteSpace(json))
                return null;

            try
            {
                return JsonSerializer.Deserialize<SupabaseSessao>(json);
            }
            catch (JsonException)
            {
                await Remover();
                return null;
            }
        }

        public async Task Remover()
        {
            await _js.InvokeVoidAsync(
                "localStorage.removeItem",
                ChaveSessao);
        }
    }
}
