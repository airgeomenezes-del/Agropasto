using Agropasto.Caches;
using Backend.CalcInterpAnal;
using Backend.ClassesDadosTemporarios.CulturaAnual;
using Backend.Controller;
using Backend.Controllers;
using Backend.Controllerss;
using Backend.Milho;
using Backend.Services;
using Backend.Transferencias;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using QuestPDF.Infrastructure;
using Backend.Feijao;
using Backend.Pagamentos.Services;

QuestPDF.Settings.License = LicenseType.Community;
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

var builder = WebApplication.CreateBuilder(args);





// ========================================
// CONTROLLERS
// ========================================

builder.Services.AddControllers();


// ========================================
// AUTENTICAÇÃO JWT - SUPABASE
// ========================================

const string supabaseUrl =
    "https://mwwzgtudwjqbjefcmqzj.supabase.co";

builder.Services
    .AddAuthentication()
    .AddJwtBearer(options =>
    {
        options.Authority =
            $"{supabaseUrl}/auth/v1";

        options.Audience = "authenticated";

        options.RequireHttpsMetadata = true;
    });

builder.Services.AddAuthorization();


// ========================================
// SERVIÇOS
// ========================================

builder.Services.AddScoped<SupabaseService>();
builder.Services.AddScoped<CalculoCorrecaoSolo>();
builder.Services.AddScoped<CorrecaoSoloService>();
builder.Services.AddScoped<ForrageirasSupabase>();
builder.Services.AddScoped<InterpretadorSolo>();

builder.Services.AddScoped<BuscarAnaliseSolo>();
builder.Services.AddScoped<BuscarAnaliseSoloID>();
builder.Services.AddScoped<SalvarAnaliseSolo>();
builder.Services.AddScoped<EditarAnaliseSolo>();
builder.Services.AddScoped<ExcluirAnaliseSolo>();
builder.Services.AddScoped<InterpretarAnaliseSolo>();
builder.Services.AddScoped<InterpretacaoAnaliseSoloGET>();
builder.Services.AddScoped<BuscarForrageira>();
builder.Services.AddScoped<CalcularCorrecao>();
builder.Services.AddScoped<FormulacaoService>();
builder.Services.AddScoped<RecomendacaoAdubacaoService>();
builder.Services.AddScoped<RecomendacaoAdubacaoCalculo>();
//builder.Services.AddScoped<TrazerSupabaseFertilizantes>();
builder.Services.AddScoped<TrazerFertilizantes>();
builder.Services.AddScoped<CorrecaoSoloSupabase>();
builder.Services.AddScoped<RecomendacaoAdubacaoSupabase>();
builder.Services.AddScoped<RelatorioPdfService>();
builder.Services.AddScoped<RelatorioAdubacaoAnualPdfService>();
builder.Services.AddSingleton<CulturasAnuaisService>();
builder.Services.AddScoped<AdubacaoAnualService>();
builder.Services.AddScoped<FormulacaoMilhoService>();
builder.Services.AddScoped<AdubacaoFeijaoService>();
builder.Services.AddScoped<FeijaoS>();
builder.Services.AddScoped<FormulacaoFeijaoService>();
builder.Services.AddScoped<FormulacaoCulturaAnualService>();
builder.Services.AddScoped<RelatorioSimplexGeralPdfService>();
builder.Services.AddScoped<LimpezaCorrecaoRecomendacao>();
builder.Services.AddScoped<AdubacaoMelanciaFundacao>();

// ========================================
// PAGAMENTOS - ASAAS
// ========================================

builder.Services.AddHttpClient<AsaasService>();
builder.Services.AddScoped<PagamentosSupabaseService>();
// ========================================
// CORS
// ========================================

builder.Services.AddCors(options =>
{
    options.AddPolicy("Liberada", policy =>
    {
        policy
            .AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});


// ========================================
// CONSTRÓI A APLICAÇÃO
// ========================================

var app = builder.Build();


// ========================================
// MIDDLEWARE
// ========================================

app.UseCors("Liberada");

app.UseAuthentication();

app.UseAuthorization();


// ========================================
// CONTROLLERS
// ========================================

app.MapControllers();


// ========================================
// INICIA O BACKEND
// ========================================

app.Run();