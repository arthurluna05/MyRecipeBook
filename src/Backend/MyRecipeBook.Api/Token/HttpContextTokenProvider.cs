using MyRecipeBook.Domain.Security.Tokens;
using System.Runtime.InteropServices;

namespace MyRecipeBook.Api.Token;

internal sealed class HttpContextTokenProvider : IAccessTokenProvider // classe que implementa a interface IAccessTokenProvider, que é usada para pegar o token de acesso do usuario logado
{
    private readonly IHttpContextAccessor _httpContextAcessor;

    public HttpContextTokenProvider(IHttpContextAccessor httpContextAcessor) // construtor que recebe o IHttpContextAccessor, que é usado para acessar o contexto da requisição HTTP
    {
        _httpContextAcessor = httpContextAcessor;
    }

    public string GetToken()
    {
        var accessToken = _httpContextAcessor.HttpContext!.Request.Headers.Authorization.ToString(); 

        return accessToken["Bearer ".Length..];
    }
}
