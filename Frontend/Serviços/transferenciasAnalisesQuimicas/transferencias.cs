
using Agropasto.Caches;
using Agropasto.Services;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace transferencias
{
    // Transfere a análise de solo para a API
    public class transferir
    {
        private readonly HttpClient _http;
        private readonly AuthState _authState;

        // Mensagem retornada pelo backend
        public string? MensagemErro { get; private set; }

        public transferir(
            HttpClient http,
            AuthState authState)
        {
            _http = http;
            _authState = authState;
        }

        public async Task<int?> Salvar(AnaliseQuimica b)
        {
            MensagemErro = null;

            // Verifica autenticação
            if (string.IsNullOrWhiteSpace(_authState.AccessToken))
            {
                MensagemErro = "Usuário não autenticado.";
                return null;
            }

            try
            {
                // Cria a requisição
                var request = new HttpRequestMessage(
                    HttpMethod.Post,
                    "api/receberAnalise");

                // Envia o JWT
                request.Headers.Authorization =
                    new AuthenticationHeaderValue(
                        "Bearer",
                        _authState.AccessToken);

                // Envia a análise
                request.Content = JsonContent.Create(b);

                // Envia para a API
                var resposta = await _http.SendAsync(request);

                // Lê a resposta da API, inclusive em caso de erro
                var resultado =
                    await resposta.Content.ReadFromJsonAsync<SalvarAnaliseResposta>();

                // Verifica se houve erro
                if (!resposta.IsSuccessStatusCode)
                {
                    MensagemErro =
                        resultado?.mensagem ??
                        resultado?.erro ??
                        "Não foi possível salvar a análise.";

                    return null;
                }

                if (resultado == null)
                {
                    MensagemErro = "Resposta inválida do servidor.";
                    return null;
                }

                if (!resultado.sucesso)
                {
                    MensagemErro =
                        resultado.mensagem ??
                        "Não foi possível salvar a análise.";

                    return null;
                }

                return resultado.id;
            }
            catch (Exception ex)
            {
                MensagemErro =
                    "Erro ao comunicar com o servidor: " + ex.Message;

                return null;
            }
        }
    }

    // Resposta da API ao salvar a análise
    public class SalvarAnaliseResposta
    {
        public bool sucesso { get; set; }

        public int id { get; set; }

        public string? mensagem { get; set; }

        public string? erro { get; set; }

        public string? inner { get; set; }
    }

    // Cadastro
    public class transferirCadastro
    {
        private readonly HttpClient _http2;

        public transferirCadastro(HttpClient http)
        {
            _http2 = http;
        }
    }
}
