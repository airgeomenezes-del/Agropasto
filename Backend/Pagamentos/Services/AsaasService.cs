
using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Backend.Pagamentos.Models;
using Microsoft.Extensions.Configuration;

namespace Backend.Pagamentos.Services
{
    public class AsaasService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        private static readonly JsonSerializerOptions JsonOptions =
            new(JsonSerializerDefaults.Web);

        public AsaasService(
            HttpClient httpClient,
            IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;

            string baseUrl =
                _configuration["Asaas:BaseUrl"]
                ?? "https://api-sandbox.asaas.com/v3";

            _httpClient.BaseAddress = new Uri(
                baseUrl.TrimEnd('/') + "/");
        }

        // =====================================================
        // CRIAR REQUISIÇÃO AUTENTICADA
        // =====================================================

        private HttpRequestMessage CriarRequest(
            HttpMethod metodo,
            string endpoint,
            object? corpo = null)
        {
            string? chave =
                _configuration["Asaas:ApiKey"];

            if (string.IsNullOrWhiteSpace(chave))
            {
                throw new InvalidOperationException(
                    "Chave da API do Asaas não configurada.");
            }

            var request = new HttpRequestMessage(
                metodo,
                endpoint);

            request.Headers.Add("access_token", chave);

            request.Headers.UserAgent.ParseAdd(
                "Agropasto/1.0");

            request.Headers.Accept.Add(
                new MediaTypeWithQualityHeaderValue(
                    "application/json"));

            if (corpo != null)
            {
                request.Content = JsonContent.Create(corpo);
            }

            return request;
        }

        // =====================================================
        // ENVIAR REQUISIÇÃO
        // =====================================================

        private async Task<T> EnviarAsync<T>(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            using var response = await _httpClient.SendAsync(
                request,
                cancellationToken);

            string conteudo =
                await response.Content.ReadAsStringAsync(
                    cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                throw new AsaasApiException(
                    (int)response.StatusCode,
                    conteudo);
            }

            var resultado =
                JsonSerializer.Deserialize<T>(
                    conteudo,
                    JsonOptions);

            if (resultado == null)
            {
                throw new InvalidOperationException(
                    "O Asaas retornou uma resposta inválida.");
            }

            return resultado;
        }

        // =====================================================
        // TESTAR CONEXÃO
        // =====================================================

        public async Task<(bool Sucesso, int StatusCode)>
            TestarConexaoAsync(
                CancellationToken cancellationToken = default)
        {
            using var request = CriarRequest(
                HttpMethod.Get,
                "customers?limit=1");

            using var response = await _httpClient.SendAsync(
                request,
                cancellationToken);

            return (
                response.IsSuccessStatusCode,
                (int)response.StatusCode
            );
        }

        // =====================================================
        // CRIAR CLIENTE NO ASAAS
        // =====================================================

        public async Task<AsaasClienteResponse> CriarClienteAsync(
            Guid usuarioId,
            string nome,
            string cpfCnpj,
            string email,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(nome))
            {
                throw new ArgumentException(
                    "Informe o nome do titular.");
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                throw new ArgumentException(
                    "E-mail não encontrado na conta.");
            }

            string documento = new string(
                cpfCnpj.Where(char.IsDigit).ToArray());

            if (documento.Length != 11 &&
                documento.Length != 14)
            {
                throw new ArgumentException(
                    "CPF ou CNPJ deve conter 11 ou 14 dígitos.");
            }

            var corpo = new
            {
                name = nome.Trim(),
                cpfCnpj = documento,
                email = email.Trim(),
                externalReference = usuarioId.ToString()
            };

            using var request = CriarRequest(
                HttpMethod.Post,
                "customers",
                corpo);

            return await EnviarAsync<AsaasClienteResponse>(
                request,
                cancellationToken);
        }

        // =====================================================
        // CRIAR COBRANÇA PIX DE R$ 25,00
        // =====================================================

        public async Task<AsaasPagamentoResponse> CriarCobrancaPixAsync(
            Guid usuarioId,
            string clienteAsaasId,
            DateOnly dataVencimento,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(clienteAsaasId))
            {
                throw new ArgumentException(
                    "Cliente do Asaas não informado.");
            }

            var corpo = new
            {
                customer = clienteAsaasId,
                billingType = "PIX",
                value = PlanoAgropasto.ValorMensal,
                dueDate = dataVencimento.ToString("yyyy-MM-dd"),
                description = "Assinatura mensal Agropasto",
                externalReference = usuarioId.ToString()
            };

            using var request = CriarRequest(
                HttpMethod.Post,
                "lean/payments",
                corpo);

            return await EnviarAsync<AsaasPagamentoResponse>(
                request,
                cancellationToken);
        }

        // =====================================================
        // OBTER QR CODE PIX
        // =====================================================

        public async Task<AsaasPixResponse> ObterQrCodePixAsync(
            string pagamentoAsaasId,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(pagamentoAsaasId))
            {
                throw new ArgumentException(
                    "Identificador do pagamento não informado.");
            }

            string id = Uri.EscapeDataString(
                pagamentoAsaasId);

            using var request = CriarRequest(
                HttpMethod.Get,
                $"payments/{id}/pixQrCode");

            return await EnviarAsync<AsaasPixResponse>(
                request,
                cancellationToken);
        }

        //temporario
        public async Task<AsaasPagamentoResponse> ConsultarCobrancaAsync(
    string pagamentoAsaasId,
    CancellationToken cancellationToken = default)
        {
            string id = Uri.EscapeDataString(pagamentoAsaasId);

            using var request = CriarRequest(
                HttpMethod.Get,
                $"payments/{id}");

            return await EnviarAsync<AsaasPagamentoResponse>(
                request,
                cancellationToken);
        }
    }

    // =========================================================
    // RESPOSTA DO CLIENTE
    // =========================================================

    public class AsaasClienteResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = "";

        [JsonPropertyName("name")]
        public string Nome { get; set; } = "";

        [JsonPropertyName("email")]
        public string? Email { get; set; }
    }

    // =========================================================
    // RESPOSTA DA COBRANÇA
    // =========================================================

    public class AsaasPagamentoResponse
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = "";

        [JsonPropertyName("customer")]
        public string Cliente { get; set; } = "";

        [JsonPropertyName("billingType")]
        public string FormaPagamento { get; set; } = "";

        [JsonPropertyName("value")]
        public decimal Valor { get; set; }

        [JsonPropertyName("status")]
        public string Status { get; set; } = "";

        [JsonPropertyName("dueDate")]
        public string? DataVencimento { get; set; }
    }

    // =========================================================
    // RESPOSTA DO QR CODE PIX
    // =========================================================

    public class AsaasPixResponse
    {
        [JsonPropertyName("encodedImage")]
        public string ImagemBase64 { get; set; } = "";

        [JsonPropertyName("payload")]
        public string CodigoCopiaECola { get; set; } = "";

        [JsonPropertyName("expirationDate")]
        public string? DataExpiracao { get; set; }
    }

    // =========================================================
    // EXCEÇÃO DA API
    // =========================================================

    public class AsaasApiException : Exception
    {
        public int StatusCode { get; }

        public string RespostaAsaas { get; }

        public AsaasApiException(
            int statusCode,
            string respostaAsaas)
            : base(
                $"Erro na comunicação com o Asaas. HTTP {statusCode}.")
        {
            StatusCode = statusCode;
            RespostaAsaas = respostaAsaas;
        }
    }


}
