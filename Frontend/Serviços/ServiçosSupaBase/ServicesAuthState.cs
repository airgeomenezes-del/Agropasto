//Saber quem esta logado
using Agropasto.Models;

namespace Agropasto.Services
{
    public class AuthState
    {
        public SupabaseSessao? Sessao { get; private set; }

        public bool EstaLogado =>
        Sessao != null &&
        !string.IsNullOrWhiteSpace(Sessao.AccessToken) &&
        DateTime.UtcNow < Sessao.ExpiraEm;

        public string? UsuarioId =>
            Sessao?.User?.Id;

        public string? Email =>
            Sessao?.User?.Email;

        public string? AccessToken =>
            Sessao?.AccessToken;

        public void Entrar(SupabaseSessao sessao)
        {
            Sessao = sessao;
        }

        public void Sair()
        {
            Sessao = null;
        }
    }
}