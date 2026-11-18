using Agropasto;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using transferencias;
using Agropasto.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

//Saber usuario logado
builder.Services.AddScoped<AuthState>();

//Conexão com o Supabase
builder.Services.AddScoped<SupabaseAuthService>();


//a sessão pode ser recuperada quando o usuário atualizar a página
builder.Services.AddScoped<AuthStorage>();

//Mantem o usuario enquanto o token nao expira
builder.Services.AddScoped<SessionService>();

//situação assinatura
builder.Services.AddScoped<SituacaoAssinaturaService>();


builder.Services.AddScoped<transferirCadastro>();


builder.Services.AddScoped<TestarSimplexAnualService>();

// Conexão com o Backend
builder.Services.AddScoped(sp => new HttpClient
{
    BaseAddress = new Uri("https://api.sistemaagropasto.com.br/")
});

// Serviço responsável por enviar os dados
builder.Services.AddScoped<transferir>();


await builder.Build().RunAsync();