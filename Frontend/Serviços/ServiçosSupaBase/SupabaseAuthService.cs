
using Agropasto.Models;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Agropasto.Services
{
    public class SupabaseAuthService
    {
        private readonly HttpClient _http;

        private const string SupabaseUrl =
            "https://mwwzgtudwjqbjefcmqzj.supabase.co";

        private const string SupabaseKey =
            "sb_publishable_kZ3jFmfHLj2YurLd9ItLEg_pzdzr1fC";

        public SupabaseAuthService(HttpClient http)
        {
            _http = http;
        }

        // CONFIGURA REQUISIÇÃO AO SUPABASE
        private HttpRequestMessage CriarRequest(
            HttpMethod metodo,
            string url)
        {
            var request = new HttpRequestMessage(
                metodo,
                url);

            request.Headers.Add(
                "apikey",
                SupabaseKey);

            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    SupabaseKey);

            return request;
        }

        // CRIAR CONTA
        public async Task<bool> CriarConta(
            string email,
            string senha,
            string nome)
        {
            var url = $"{SupabaseUrl}/auth/v1/signup";

            using var request = CriarRequest(
                HttpMethod.Post,
                url);

            request.Content = JsonContent.Create(new
            {
                email = email,
                password = senha,
                data = new
                {
                    nome = nome
                }
            });

            using var response = await _http.SendAsync(request);

            return response.IsSuccessStatusCode;
        }

        // LOGIN
        public async Task<SupabaseSessao?> Login(
            string email,
            string senha)
        {
            var url =
                $"{SupabaseUrl}/auth/v1/token?grant_type=password";

            using var request = CriarRequest(
                HttpMethod.Post,
                url);

            request.Content = JsonContent.Create(new
            {
                email = email,
                password = senha
            });

            using var response = await _http.SendAsync(request);

            if (!response.IsSuccessStatusCode)
                return null;

            return await response.Content
                .ReadFromJsonAsync<SupabaseSessao>();
        }

        // RECUPERAR SENHA
        public async Task EnviarLinkRecuperacao(
            string email,
            string urlRetorno)
        {
            var url =
                $"{SupabaseUrl}/auth/v1/recover?redirect_to={Uri.EscapeDataString(urlRetorno)}";

            using var request = CriarRequest(
                HttpMethod.Post,
                url);

            request.Content = JsonContent.Create(new
            {
                email = email
            });

            using var response = await _http.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                var erro = await response.Content.ReadAsStringAsync();

                throw new Exception(
                    $"Erro do Supabase ao enviar recuperação: {erro}");
            }
        }

        // ATUALIZAR SENHA
        public async Task<bool> AtualizarSenha(
            string novaSenha,
            string accessToken)
        {
            var url = $"{SupabaseUrl}/auth/v1/user";

            using var request = CriarRequest(
                HttpMethod.Put,
                url);

            // Token da sessão de recuperação
            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    accessToken);

            request.Content = JsonContent.Create(new
            {
                password = novaSenha
            });

            using var response = await _http.SendAsync(request);

            return response.IsSuccessStatusCode;
        }



        public enum StatusRefreshToken
        {
            Sucesso,
            TokenInvalido,
            Indisponivel
        }

        public class ResultadoRefreshToken
        {
            public StatusRefreshToken Status { get; set; }

            public SupabaseSessao? Sessao { get; set; }
        }

        // RENOVAR TOKEN

        // RENOVAR TOKEN COM TRATAMENTO DETALHADO
        public async Task<ResultadoRefreshToken> RefreshTokenComResultado(
            string refreshToken)
        {
            var url =
                $"{SupabaseUrl}/auth/v1/token?grant_type=refresh_token";

            try
            {
                using var request = CriarRequest(
                    HttpMethod.Post,
                    url);

                request.Content = JsonContent.Create(new
                {
                    refresh_token = refreshToken
                });

                using var response = await _http.SendAsync(request);

                if (response.IsSuccessStatusCode)
                {
                    var novaSessao = await response.Content
                        .ReadFromJsonAsync<SupabaseSessao>();

                    if (novaSessao == null ||
                        string.IsNullOrWhiteSpace(novaSessao.AccessToken))
                    {
                        return new ResultadoRefreshToken
                        {
                            Status = StatusRefreshToken.Indisponivel
                        };
                    }

                    return new ResultadoRefreshToken
                    {
                        Status = StatusRefreshToken.Sucesso,
                        Sessao = novaSessao
                    };
                }

                var erro = await response.Content.ReadAsStringAsync();

                // Só considera inválido quando a resposta identifica
                // claramente um refresh token rejeitado.
                if ((int)response.StatusCode == 400 ||
                    response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
                {
                    var mensagem = erro.ToLowerInvariant();

                    bool tokenRejeitado =
                        mensagem.Contains("refresh_token_not_found") ||
                        mensagem.Contains("invalid_grant") ||
                        mensagem.Contains("invalid refresh token") ||
                        mensagem.Contains("refresh token not found") ||
                        mensagem.Contains("refresh token is invalid") ||
                        mensagem.Contains("refresh_token_already_used");

                    if (tokenRejeitado)
                    {
                        return new ResultadoRefreshToken
                        {
                            Status = StatusRefreshToken.TokenInvalido
                        };
                    }
                }

                // Erros 500, 429 e respostas não identificadas
                // não devem apagar a sessão automaticamente.
                return new ResultadoRefreshToken
                {
                    Status = StatusRefreshToken.Indisponivel
                };
            }
            catch (HttpRequestException)
            {
                return new ResultadoRefreshToken
                {
                    Status = StatusRefreshToken.Indisponivel
                };
            }
            catch (OperationCanceledException)
            {
                return new ResultadoRefreshToken
                {
                    Status = StatusRefreshToken.Indisponivel
                };
            }
            catch (System.Text.Json.JsonException)
            {
                return new ResultadoRefreshToken
                {
                    Status = StatusRefreshToken.Indisponivel
                };
            }
        }

        // MÉTODO ANTIGO — MANTÉM COMPATIBILIDADE
        public async Task<SupabaseSessao?> RefreshToken(
            string refreshToken)
        {
            var resultado = await RefreshTokenComResultado(refreshToken);

            if (resultado.Status == StatusRefreshToken.Sucesso)
                return resultado.Sessao;

            return null;
        }


        // ENCERRAR SESSÃO NO SUPABASE
        public async Task<bool> Logout(string accessToken)
        {
            if (string.IsNullOrWhiteSpace(accessToken))
                return false;

            var url = $"{SupabaseUrl}/auth/v1/logout?scope=local";

            try
            {
                using var request = CriarRequest(
                    HttpMethod.Post,
                    url);

                // Substitui a chave pública pelo token do usuário.
                request.Headers.Authorization =
                    new AuthenticationHeaderValue(
                        "Bearer",
                        accessToken);

                using var response = await _http.SendAsync(request);

                // 204: logout realizado.
                // 401/403/404: sessão já não é reconhecida.
                return response.IsSuccessStatusCode ||
                       response.StatusCode == System.Net.HttpStatusCode.Unauthorized ||
                       response.StatusCode == System.Net.HttpStatusCode.Forbidden ||
                       response.StatusCode == System.Net.HttpStatusCode.NotFound;
            }
            catch (HttpRequestException)
            {
                return false;
            }
            catch (OperationCanceledException)
            {
                return false;
            }
        }


    }
}
