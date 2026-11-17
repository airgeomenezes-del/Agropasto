
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Agropasto.Services
{
    public class SituacaoAssinaturaService
    {
        private readonly HttpClient _http;
        private readonly AuthState _authState;

        public SituacaoAssinaturaService(
            HttpClient http,
            AuthState authState)
        {
            _http = http;
            _authState = authState;
        }

        public async Task<ResultadoSituacaoAssinatura>
            ConsultarAsync()
        {
            var token = _authState.AccessToken;

            if (string.IsNullOrWhiteSpace(token))
            {
                return new ResultadoSituacaoAssinatura
                {
                    Sucesso = false,
                    Mensagem = "Sessão não encontrada."
                };
            }

            try
            {
                using var requisicao = new HttpRequestMessage(
                    HttpMethod.Get,
                    "api/pagamentos/situacao");

                requisicao.Headers.Authorization =
                    new AuthenticationHeaderValue("Bearer", token);

                using var resposta = await _http.SendAsync(requisicao);

                if (!resposta.IsSuccessStatusCode)
                {
                    return new ResultadoSituacaoAssinatura
                    {
                        Sucesso = false,
                        Mensagem = $"Erro ao consultar acesso: {(int)resposta.StatusCode}."
                    };
                }

                var situacao = await resposta.Content
                    .ReadFromJsonAsync<SituacaoAssinaturaDto>(
                        new JsonSerializerOptions
                        {
                            PropertyNameCaseInsensitive = true
                        });

                if (situacao == null)
                {
                    return new ResultadoSituacaoAssinatura
                    {
                        Sucesso = false,
                        Mensagem = "O backend não retornou a situação da assinatura."
                    };
                }

                return new ResultadoSituacaoAssinatura
                {
                    Sucesso = true,
                    Situacao = situacao
                };
            }
            catch (HttpRequestException)
            {
                return new ResultadoSituacaoAssinatura
                {
                    Sucesso = false,
                    Mensagem = "Não foi possível conectar ao servidor."
                };
            }
            catch (TaskCanceledException)
            {
                return new ResultadoSituacaoAssinatura
                {
                    Sucesso = false,
                    Mensagem = "A consulta ao servidor demorou demais."
                };
            }
            catch (Exception ex)
            {
                return new ResultadoSituacaoAssinatura
                {
                    Sucesso = false,
                    Mensagem = ex.Message
                };
            }
        }
    }

    public class ResultadoSituacaoAssinatura
    {
        public bool Sucesso { get; set; }
        public string Mensagem { get; set; } = "";
        public SituacaoAssinaturaDto? Situacao { get; set; }
    }

    public class SituacaoAssinaturaDto
    {
        public bool PossuiAssinatura { get; set; }
        public bool PossuiPeriodoTeste { get; set; }
        public bool AcessoLiberado { get; set; }

        public string Status { get; set; } = "";

        public bool TesteCadastrado { get; set; }
        public bool TesteAtivo { get; set; }

        public int DiasTeste { get; set; }
        public int DiasRestantes { get; set; }

        public DateTimeOffset? DataInicioTeste { get; set; }
        public DateTimeOffset? DataFimTeste { get; set; }

        public Guid? AssinaturaId { get; set; }
        public string? Plano { get; set; }

        public DateTimeOffset? DataInicio { get; set; }
        public DateTimeOffset? DataVencimento { get; set; }
        public DateTimeOffset? CarenciaAte { get; set; }
    }
}
