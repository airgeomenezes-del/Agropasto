
using Agropasto.Models;
using static Agropasto.Services.SupabaseAuthService;

namespace Agropasto.Services
{
    public class SessionService
    {
        private readonly SupabaseAuthService _auth;
        private readonly AuthState _authState;
        private readonly AuthStorage _storage;

        private readonly SemaphoreSlim _semaphore = new(1, 1);

        // Renovar um minuto antes do vencimento.
        private static readonly TimeSpan MargemExpiracao =
            TimeSpan.FromMinutes(1);

        public SessionService(
            SupabaseAuthService auth,
            AuthState authState,
            AuthStorage storage)
        {
            _auth = auth;
            _authState = authState;
            _storage = storage;
        }

        // Método compatível com as páginas existentes.
        public async Task<bool> VerificarSessao()
        {
            var resultado = await VerificarSessaoDetalhada();

            return resultado == ResultadoVerificacaoSessao.Valida;
        }

        // Verificação detalhada da sessão.
        public async Task<ResultadoVerificacaoSessao>
            VerificarSessaoDetalhada()
        {
            await _semaphore.WaitAsync();

            try
            {
                var sessao = _authState.Sessao;

                if (sessao == null)
                    return ResultadoVerificacaoSessao.Invalida;

                var agora = DateTime.UtcNow;

                // Sessão ainda válida.
                if (!string.IsNullOrWhiteSpace(sessao.AccessToken) &&
                    sessao.ExpiraEm > agora.Add(MargemExpiracao))
                {
                    return ResultadoVerificacaoSessao.Valida;
                }

                // Não existe refresh token.
                if (string.IsNullOrWhiteSpace(sessao.RefreshToken))
                {
                    await EncerrarSessao();

                    return ResultadoVerificacaoSessao.Invalida;
                }

                // Tenta renovar a sessão.
                var resultado = await _auth.RefreshTokenComResultado(
                    sessao.RefreshToken);

                // Refresh token comprovadamente inválido.
                if (resultado.Status == StatusRefreshToken.TokenInvalido)
                {
                    await EncerrarSessao();

                    return ResultadoVerificacaoSessao.Invalida;
                }

                // Supabase indisponível ou falha de comunicação.
                if (resultado.Status == StatusRefreshToken.Indisponivel ||
                    resultado.Sessao == null)
                {
                    return ResultadoVerificacaoSessao.Indisponivel;
                }

                var novaSessao = resultado.Sessao;

                // Verifica os dados recebidos.
                if (string.IsNullOrWhiteSpace(novaSessao.AccessToken) ||
                    novaSessao.ExpiresIn <= 0)
                {
                    return ResultadoVerificacaoSessao.Indisponivel;
                }

                // Se não vier um novo refresh token,
                // preserva o anterior.
                if (string.IsNullOrWhiteSpace(novaSessao.RefreshToken))
                {
                    novaSessao.RefreshToken = sessao.RefreshToken;
                }

                // Calcula a expiração da nova sessão.
                novaSessao.ExpiraEm = DateTime.UtcNow.AddSeconds(
                    novaSessao.ExpiresIn);

                // Atualiza a sessão em memória.
                _authState.Entrar(novaSessao);

                // Atualiza o armazenamento do navegador.
                try
                {
                    await _storage.Salvar(novaSessao);
                }
                catch
                {
                    // A sessão permanece válida em memória.
                    // O armazenamento poderá ser atualizado
                    // em uma próxima renovação.
                }

                return ResultadoVerificacaoSessao.Valida;
            }
            finally
            {
                _semaphore.Release();
            }
        }

        // Encerra a sessão.
        private async Task EncerrarSessao()
        {
            _authState.Sair();

            try
            {
                await _storage.Remover();
            }
            catch
            {
                // Evita que uma falha no armazenamento
                // impeça a limpeza do estado em memória.
            }
        }

        // Logout manual.

        // LOGOUT COMPLETO
        public async Task Sair()
        {
            await _semaphore.WaitAsync();

            try
            {
                var accessToken = _authState.AccessToken;

                // Tenta encerrar a sessão no Supabase.
                if (!string.IsNullOrWhiteSpace(accessToken))
                {
                    await _auth.Logout(accessToken);
                }

                // Independentemente do resultado remoto,
                // encerra a sessão no navegador.
                await EncerrarSessao();
            }
            finally
            {
                _semaphore.Release();
            }
        }

    }

    public enum ResultadoVerificacaoSessao
    {
        Valida,
        Invalida,
        Indisponivel
    }
}
