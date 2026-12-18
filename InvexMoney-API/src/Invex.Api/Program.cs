using Invex.Repository;
using Invex.Repository.Context;
using Invex.Repository.Interfaces;
using Microsoft.EntityFrameworkCore;
using Invex.Application;
using Invex.Application.Interfaces;
using Invex.Application.Seguranca;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Reflection;
using System.Net.Http.Headers;
using Invex.Services.Brapi;
using Invex.Services.Interfaces;
using Invex.Services.BancoCentral;



var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton(TimeProvider.System);

//add servico de banco de dados
builder.Services.AddDbContext<InvexContext>(options => options.UseSqlServer(builder.Configuration.GetConnectionString("InvexDb")));

// add servicos ao contêiner
builder.Services.AddScoped<ISenhaHash, BCryptSenhaHash>();
builder.Services.AddScoped<IUsuarioApplication, UsuarioApplication>();

// Add interfaces do banco
builder.Services.AddScoped<IUsuarioRepository, UsuarioRepository>();

// Add servico BrapiDev
builder.Services.AddHttpClient<IBrapiService, BrapiService>();

//Add servico Banco Central
builder.Services.AddHttpClient<IBancoCentralService, BancoCentralService>();

// Add servico de Mercado e cache em memoria
builder.Services.AddMemoryCache();
builder.Services.AddScoped<IMercadoApplication, MercadoApplication>();

//Add sevice IA
builder.Services.AddScoped<IAIService, AIService>();
builder.Services.AddScoped<IRelatorioApplication, RelatorioApplication>();
builder.Services.AddScoped<IRelatorioReposirory, RelatorioRepository>();

// Add servico de Portfólio
builder.Services.AddScoped<IPortifolioRepository, PortifolioRepository>();
builder.Services.AddScoped<IPortifolioApplication, PortifolioApplication>();

builder.Services.AddControllers();

//Add Jwt
var jwtSettings = builder.Configuration.GetSection(JwtSettings.Secao).Get<JwtSettings>() ?? throw new InvalidOperationException("Configuração JwtSettings não encontrada");

if (Encoding.UTF8.GetByteCount(jwtSettings.Chave) < 32)
    throw new InvalidOperationException("JwtSettings: Chave precisa ter pelo menos 32 caracteres");

builder.Services.AddSingleton(jwtSettings);
builder.Services.AddSingleton<ITokenService, TokenService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Emissor,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audiencia,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Chave)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();


const string PoliticaCors = "FrontEnd"; // Navegador  bloqueia as chamadas até a API liberar a origem do front

builder.Services.AddCors(options =>
{
    options.AddPolicy(PoliticaCors, policy =>
        policy.WithOrigins("http://localhost:5173")
            .AllowAnyHeader()
            .AllowAnyMethod());
});


var app = builder.Build();



// Configure o pipeline de solicitação HTTP
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors(PoliticaCors);
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();



