using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Localization;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using MyRecipeBook.Api.Converters;
using MyRecipeBook.Api.Filters;
using MyRecipeBook.Api.Token;
using MyRecipeBook.Application;
using MyRecipeBook.Communication.Responses;
using MyRecipeBook.Domain.Extensions;
using MyRecipeBook.Domain.Repositories.User;
using MyRecipeBook.Domain.Security.Tokens;
using MyRecipeBook.Exception;
using MyRecipeBook.Infrastructure;
using MyRecipeBook.Infrastructure.Migrations;
using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers().AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new StringConverter()));
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen(options => // adicionando o SwaggerGen para gerar a documentação do Swagger
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Enter only your acces token. Swagger will add 'Bearer' automatically. ",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT"
    });

    options.AddSecurityRequirement(openApiDocument =>
    {
        return new OpenApiSecurityRequirement
        {
            {
                new OpenApiSecuritySchemeReference("Bearer", openApiDocument), []
            }
        };
    });
}); 

builder.Services.AddInfrastructure(builder.Configuration); // adicionando os servicos de infraestrutura na injecao de dependencia
builder.Services.AddApplication(); // adicionando os servicos de aplicacao na injecao de dependencia

builder.Services.AddScoped<IAccessTokenProvider, HttpContextTokenProvider>();

builder.Services.AddHttpContextAccessor();

builder.Services.Configure<RequestLocalizationOptions>(options => // configurando as opções de localização para a aplicação por uma funcao lambda, onde options é o objeto de configuração que vamos configurar para definir as culturas suportadas pela aplicação e a cultura padrão. RequestLocalizationOptions é uma classe do ASP.NET Core que contém as opções de localização para a aplicação.
{
    var supportedCultures = new List<CultureInfo> { new CultureInfo("en"), new CultureInfo("pt-BR"), new CultureInfo("es") }; // definindo as culturas suportadas pela aplicação

    options.DefaultRequestCulture = new RequestCulture("en"); // definindo ingles como a padrao

    options.SupportedCultures = supportedCultures; // definindo as culturas suportadas para formatação de dados, como datas e números
    options.SupportedUICultures = supportedCultures; // definindo as culturas suportadas para localização de recursos, como mensagens de erro e textos da interface do usuário

    options.RequestCultureProviders = [new AcceptLanguageHeaderRequestCultureProvider()]; // definindo o provedor de cultura a partir do cabeçalho Accept-Language
});

builder.Services.AddMvc(option => option.Filters.Add<ExceptionFilter>());

builder.Services.AddRouting(options => options.LowercaseUrls = true);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(jwtoptions => {
        var signingKey = builder.Configuration.GetValue<string>("Jwt:SigningKey")!;

        jwtoptions.TokenValidationParameters = new()
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
            ValidateAudience = false,
            ValidateIssuer = false,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };

        jwtoptions.Events = new JwtBearerEvents
        { 
            OnTokenValidated = async context => // após o token ser validado, verifica se o user Id existe no BD 
            {
                var subject = context.Principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
                ?? context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

                

                if (Guid.TryParse(subject, out var userId) == false ) // se for vazio dá erro no processamento. verificando se nao está vazio
                {
                    context.Fail("Invalid token subject.");

                    return;
                }

                var userRepository = context.HttpContext.RequestServices.GetRequiredService<IUserReadOnlyRepository>(); // chamando o repositório para acessar o banco

                var userExists = await userRepository.ExistActiveUserWithId(userId); // verificando se existe
                if (userExists == false)
                {
                    context.Fail("User not found or inactive"); // se não existir ninguem dá erro no processamento
                }
            },
            OnChallenge = async context =>
            {
                context.HandleResponse();

                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";

                var response = context.AuthenticateFailure switch 
                {
                    null => new ResponseErrorJson(ResourceMessageException.VALIDATION_ACCESS_TOKEN_REQUIRED),
                    SecurityTokenExpiredException => new ResponseErrorJson("Token Expired", accessTokenExpired: true),
                    _ => new ResponseErrorJson(ResourceMessageException.VALIDATION_RESOURCE_ACCESS_DENIED)
                };

                await context.Response.WriteAsJsonAsync(response);
            }
        };
    });

var app = builder.Build();

app.UseRequestLocalization();
 
// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger(); // adicionando o middleware do Swagger para servir a documentação gerada
    app.UseSwaggerUI(); // adicionando o middleware do Swagger UI para fornecer uma interface de usuário para a documentação do Swagger
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

await ExecuteMigrations(); // executando as migrations do banco de dados antes de iniciar a aplicação

app.Run();

async Task ExecuteMigrations() 
{
    await using var scope = app.Services.CreateAsyncScope();

    DatabaseMigration.ExecuteMigrations(scope.ServiceProvider);
}

public partial class Program { }