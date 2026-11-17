using System.Text.Json.Serialization;

namespace Agropasto.Models
{
    public class SupabaseSessao
    {
        [JsonPropertyName("access_token")]
        public string AccessToken { get; set; } = "";

        [JsonPropertyName("refresh_token")]
        public string RefreshToken { get; set; } = "";

        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; set; }

        [JsonPropertyName("token_type")]
        public string TokenType { get; set; } = "";

        [JsonPropertyName("user")]
        public SupabaseUsuario? User { get; set; }

        // Controle local da validade
        public DateTime ExpiraEm { get; set; }
    }

    public class SupabaseUsuario
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = "";

        [JsonPropertyName("email")]
        public string Email { get; set; } = "";
    }
}